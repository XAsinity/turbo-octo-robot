using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Weather system that integrates with the day/night cycle.
/// Supports multiple weather types with smooth transitions using HDRP Volume Profiles.
/// </summary>
[RequireComponent(typeof(DayNightCycleController))]
public class WeatherSystem : MonoBehaviour
{
    [System.Serializable]
    public enum WeatherType
    {
        Clear,
        SlightlyCloudy,
        PartlyCloudy,
        Overcast,
        LightRain,
        Rain,
        HeavyRain,
        Thunderstorm,
        LightSnow,
        Snow,
        HeavySnow,
        Fog,
        Mist
    }

    [System.Serializable]
    public class WeatherPreset
    {
        public WeatherType weatherType;

        [Header("Legacy Profile Reference")]
        [Tooltip("Legacy per-weather profile reference (not required in unified single-profile mode)")]
        public VolumeProfile volumeProfile;

        [Header("Sky Modifications (Legacy - used if no Volume Profile)")]
        [Range(0, 1)] public float cloudCoverage = 0f;
        public Color skyTint = Color.white;
        [Range(0, 2)] public float skyBrightness = 1f;

        [Header("Lighting (Legacy - used if no Volume Profile)")]
        [Range(0, 1)] public float sunIntensityMultiplier = 1f;
        public Color sunColorTint = Color.white;
        [Range(0, 1)] public float ambientLightReduction = 0f;

        [Header("Fog (Legacy - used if no Volume Profile)")]
        public bool enableFog = false;
        [Range(0, 1)] public float fogDensity = 0f;
        public Color fogColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        public float fogStartDistance = 0f;
        public float fogEndDistance = 300f;

        [Header("Precipitation")]
        public bool hasRain = false;
        public bool hasSnow = false;
        [Range(0, 1)] public float precipitationIntensity = 0f;

        [Header("Wind")]
        [Range(0, 1)] public float windStrength = 0f;
        public Vector3 windDirection = Vector3.forward;
        
        [Header("Thunder")]
        public bool hasThunder = false;
        [Range(0, 1)] public float thunderFrequency = 0f;
        
        [Header("Audio")]
        public AudioClip ambientSound;
        [Range(0, 1)] public float ambientVolume = 0.5f;
    }
    
    [Header("Current Weather")]
    public WeatherType currentWeather = WeatherType.Clear;
    [Range(0, 1)] public float transitionProgress = 1f;
    
    [Header("Transition Settings")]
    [Tooltip("Duration of weather transitions in seconds")]
    public float transitionDuration = 5f;
    
    [Tooltip("Enable automatic random weather changes")]
    public bool autoWeatherChanges = false;
    
    [Tooltip("Minimum time before weather changes (in minutes)")]
    public float minWeatherDuration = 10f;
    
    [Tooltip("Maximum time before weather changes (in minutes)")]
    public float maxWeatherDuration = 30f;
    
    [Header("Weather Presets")]
    public List<WeatherPreset> weatherPresets = new List<WeatherPreset>();
    
    [Header("References")]
    public Light sunLight;
    public ParticleSystem rainParticles;
    public ParticleSystem snowParticles;
    public AudioSource weatherAudioSource;

    [Header("HDRP Volume")]
    [Tooltip("The Volume component used for weather effects")]
    public Volume weatherVolume;

    [Tooltip("Base profile used to create a runtime weather profile. If null, uses Weather Volume's current profile.")]
    public VolumeProfile sourceWeatherProfile;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private DayNightCycleController dayNightController;
    private WeatherPreset currentPreset;
    private WeatherPreset targetPreset;
    private bool isTransitioning = false;
    private float nextWeatherChangeTime;

    // Runtime unified profile and cached overrides
    private VolumeProfile runtimeWeatherProfile;
    private Fog runtimeFog;
    private Exposure runtimeExposure;
    private ColorAdjustments runtimeColorAdjustments;

    void Start()
    {
        dayNightController = GetComponent<DayNightCycleController>();

        // Setup weather volume if not assigned
        if (weatherVolume == null)
        {
            weatherVolume = GetComponentInChildren<Volume>();
        }

        // Create one runtime weather profile (single-profile workflow)
        if (weatherVolume != null)
        {
            if (sourceWeatherProfile == null)
            {
                sourceWeatherProfile = weatherVolume.sharedProfile;
            }

            if (sourceWeatherProfile != null)
            {
                runtimeWeatherProfile = Instantiate(sourceWeatherProfile);
                runtimeWeatherProfile.name = sourceWeatherProfile.name + "_RuntimeWeather";
                weatherVolume.profile = runtimeWeatherProfile;
                weatherVolume.weight = 1f;
                CacheRuntimeVolumeComponents();
            }
            else
            {
                Debug.LogWarning("[WeatherSystem] No source weather profile assigned/found. Falling back to legacy fog only.");
            }
        }
        
        InitializeWeatherPresets();
        
        // Set initial weather
        SetWeather(currentWeather, true);
        
        if (autoWeatherChanges)
        {
            ScheduleNextWeatherChange();
        }
        
    }

    void OnDisable()
    {
        if (weatherVolume != null)
        {
            try
            {
                if (weatherVolume.profile == runtimeWeatherProfile)
                {
                    weatherVolume.profile = null;
                }
            }
            catch
            {
                // Ignore editor shutdown/domain reload issues
            }
        }

        if (runtimeWeatherProfile != null)
        {
            if (Application.isPlaying)
                Destroy(runtimeWeatherProfile);
            else
                DestroyImmediate(runtimeWeatherProfile);

            runtimeWeatherProfile = null;
            runtimeFog = null;
            runtimeExposure = null;
            runtimeColorAdjustments = null;
        }
    }

    void CacheRuntimeVolumeComponents()
    {
        if (runtimeWeatherProfile == null) return;

        if (!runtimeWeatherProfile.TryGet(out runtimeFog))
            runtimeFog = runtimeWeatherProfile.Add<Fog>();

        if (!runtimeWeatherProfile.TryGet(out runtimeExposure))
            runtimeExposure = runtimeWeatherProfile.Add<Exposure>();

        if (!runtimeWeatherProfile.TryGet(out runtimeColorAdjustments))
            runtimeColorAdjustments = runtimeWeatherProfile.Add<ColorAdjustments>();

        runtimeFog.enabled.overrideState = true;
        runtimeFog.albedo.overrideState = true;
        runtimeFog.meanFreePath.overrideState = true;
        runtimeFog.baseHeight.overrideState = true;

        runtimeExposure.mode.overrideState = true;
        runtimeExposure.fixedExposure.overrideState = true;

        runtimeColorAdjustments.colorFilter.overrideState = true;
        runtimeColorAdjustments.postExposure.overrideState = true;
        runtimeColorAdjustments.saturation.overrideState = true;
    }

    float FogDensityToMeanFreePath(float density)
    {
        if (density <= 0.0001f) return 10000f;
        return Mathf.Clamp(2f / density, 30f, 10000f);
    }

    void ApplyWeatherToRuntimeProfile(WeatherPreset preset)
    {
        if (runtimeWeatherProfile == null || runtimeFog == null || runtimeExposure == null || runtimeColorAdjustments == null)
            return;

        runtimeFog.enabled.value = preset.enableFog;
        runtimeFog.albedo.value = preset.fogColor;
        runtimeFog.meanFreePath.value = FogDensityToMeanFreePath(preset.fogDensity);
        runtimeFog.baseHeight.value = -10f;

        runtimeExposure.mode.value = ExposureMode.Fixed;
        runtimeExposure.fixedExposure.value = Mathf.Lerp(-1.3f, 0.2f, Mathf.Clamp01(preset.skyBrightness / 1.2f));

        runtimeColorAdjustments.colorFilter.value = preset.skyTint;
        runtimeColorAdjustments.postExposure.value = Mathf.Clamp((preset.skyBrightness - 1f) * 1.5f, -1.5f, 1f);
        runtimeColorAdjustments.saturation.value = Mathf.Lerp(0f, -25f, Mathf.Clamp01(preset.cloudCoverage));
    }

    void ApplyWeatherToRuntimeProfileLerp(WeatherPreset from, WeatherPreset to, float t)
    {
        if (runtimeWeatherProfile == null || runtimeFog == null || runtimeExposure == null || runtimeColorAdjustments == null)
            return;

        float fogDensity = Mathf.Lerp(from.fogDensity, to.fogDensity, t);
        Color fogColor = Color.Lerp(from.fogColor, to.fogColor, t);
        float skyBrightness = Mathf.Lerp(from.skyBrightness, to.skyBrightness, t);
        Color skyTint = Color.Lerp(from.skyTint, to.skyTint, t);
        float cloudCoverage = Mathf.Lerp(from.cloudCoverage, to.cloudCoverage, t);

        runtimeFog.enabled.value = from.enableFog || to.enableFog;
        runtimeFog.albedo.value = fogColor;
        runtimeFog.meanFreePath.value = FogDensityToMeanFreePath(fogDensity);
        runtimeFog.baseHeight.value = -10f;

        runtimeExposure.mode.value = ExposureMode.Fixed;
        runtimeExposure.fixedExposure.value = Mathf.Lerp(-1.3f, 0.2f, Mathf.Clamp01(skyBrightness / 1.2f));

        runtimeColorAdjustments.colorFilter.value = skyTint;
        runtimeColorAdjustments.postExposure.value = Mathf.Clamp((skyBrightness - 1f) * 1.5f, -1.5f, 1f);
        runtimeColorAdjustments.saturation.value = Mathf.Lerp(0f, -25f, Mathf.Clamp01(cloudCoverage));
    }
    
    void Update()
    {
        if (autoWeatherChanges && Time.time >= nextWeatherChangeTime)
        {
            ChangeToRandomWeather();
            ScheduleNextWeatherChange();
        }
        
        if (showDebugInfo)
        {
            DisplayDebugInfo();
        }
    }
    
    void InitializeWeatherPresets()
    {
        if (weatherPresets.Count > 0) return;
        
        // Clear Weather
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Clear,
            cloudCoverage = 0f,
            skyTint = Color.white,
            skyBrightness = 1f,
            sunIntensityMultiplier = 1f,
            sunColorTint = Color.white,
            ambientLightReduction = 0f,
            enableFog = false
        });
        
        // Slightly Cloudy
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.SlightlyCloudy,
            cloudCoverage = 0.2f,
            skyTint = new Color(0.95f, 0.95f, 1f),
            skyBrightness = 0.95f,
            sunIntensityMultiplier = 0.95f,
            sunColorTint = new Color(1f, 0.98f, 0.95f),
            ambientLightReduction = 0.05f,
            enableFog = false
        });
        
        // Partly Cloudy
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.PartlyCloudy,
            cloudCoverage = 0.5f,
            skyTint = new Color(0.9f, 0.9f, 0.95f),
            skyBrightness = 0.85f,
            sunIntensityMultiplier = 0.85f,
            sunColorTint = new Color(0.95f, 0.95f, 0.95f),
            ambientLightReduction = 0.15f,
            enableFog = false
        });
        
        // Overcast
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Overcast,
            cloudCoverage = 0.9f,
            skyTint = new Color(0.7f, 0.7f, 0.75f),
            skyBrightness = 0.6f,
            sunIntensityMultiplier = 0.5f,
            sunColorTint = new Color(0.9f, 0.9f, 0.9f),
            ambientLightReduction = 0.4f,
            enableFog = false
        });
        
        // Light Rain
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.LightRain,
            cloudCoverage = 0.8f,
            skyTint = new Color(0.6f, 0.65f, 0.7f),
            skyBrightness = 0.7f,
            sunIntensityMultiplier = 0.6f,
            sunColorTint = new Color(0.85f, 0.85f, 0.9f),
            ambientLightReduction = 0.3f,
            enableFog = false,
            hasRain = true,
            precipitationIntensity = 0.3f,
            windStrength = 0.2f
        });
        
        // Rain
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Rain,
            cloudCoverage = 1f,
            skyTint = new Color(0.5f, 0.55f, 0.6f),
            skyBrightness = 0.5f,
            sunIntensityMultiplier = 0.4f,
            sunColorTint = new Color(0.8f, 0.8f, 0.85f),
            ambientLightReduction = 0.5f,
            enableFog = true,
            fogDensity = 0.02f,
            fogColor = new Color(0.6f, 0.65f, 0.7f),
            hasRain = true,
            precipitationIntensity = 0.6f,
            windStrength = 0.4f
        });
        
        // Heavy Rain
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.HeavyRain,
            cloudCoverage = 1f,
            skyTint = new Color(0.4f, 0.45f, 0.5f),
            skyBrightness = 0.4f,
            sunIntensityMultiplier = 0.3f,
            sunColorTint = new Color(0.7f, 0.75f, 0.8f),
            ambientLightReduction = 0.6f,
            enableFog = true,
            fogDensity = 0.04f,
            fogColor = new Color(0.5f, 0.55f, 0.6f),
            hasRain = true,
            precipitationIntensity = 1f,
            windStrength = 0.7f
        });
        
        // Thunderstorm
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Thunderstorm,
            cloudCoverage = 1f,
            skyTint = new Color(0.3f, 0.35f, 0.4f),
            skyBrightness = 0.35f,
            sunIntensityMultiplier = 0.25f,
            sunColorTint = new Color(0.6f, 0.65f, 0.7f),
            ambientLightReduction = 0.7f,
            enableFog = true,
            fogDensity = 0.03f,
            fogColor = new Color(0.4f, 0.45f, 0.5f),
            hasRain = true,
            precipitationIntensity = 0.9f,
            hasThunder = true,
            thunderFrequency = 0.5f,
            windStrength = 0.9f
        });
        
        // Light Snow
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.LightSnow,
            cloudCoverage = 0.7f,
            skyTint = new Color(0.9f, 0.92f, 0.95f),
            skyBrightness = 0.8f,
            sunIntensityMultiplier = 0.7f,
            sunColorTint = new Color(0.95f, 0.95f, 1f),
            ambientLightReduction = 0.2f,
            enableFog = false,
            hasSnow = true,
            precipitationIntensity = 0.3f,
            windStrength = 0.1f
        });
        
        // Snow
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Snow,
            cloudCoverage = 0.9f,
            skyTint = new Color(0.85f, 0.87f, 0.9f),
            skyBrightness = 0.7f,
            sunIntensityMultiplier = 0.6f,
            sunColorTint = new Color(0.9f, 0.92f, 0.95f),
            ambientLightReduction = 0.3f,
            enableFog = true,
            fogDensity = 0.02f,
            fogColor = new Color(0.85f, 0.87f, 0.9f),
            hasSnow = true,
            precipitationIntensity = 0.6f,
            windStrength = 0.3f
        });
        
        // Heavy Snow
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.HeavySnow,
            cloudCoverage = 1f,
            skyTint = new Color(0.8f, 0.82f, 0.85f),
            skyBrightness = 0.6f,
            sunIntensityMultiplier = 0.5f,
            sunColorTint = new Color(0.85f, 0.87f, 0.9f),
            ambientLightReduction = 0.4f,
            enableFog = true,
            fogDensity = 0.05f,
            fogColor = new Color(0.8f, 0.82f, 0.85f),
            hasSnow = true,
            precipitationIntensity = 1f,
            windStrength = 0.6f
        });
        
        // Fog
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Fog,
            cloudCoverage = 0.6f,
            skyTint = new Color(0.75f, 0.77f, 0.8f),
            skyBrightness = 0.65f,
            sunIntensityMultiplier = 0.5f,
            sunColorTint = new Color(0.9f, 0.9f, 0.92f),
            ambientLightReduction = 0.35f,
            enableFog = true,
            fogDensity = 0.08f,
            fogColor = new Color(0.7f, 0.72f, 0.75f),
            fogStartDistance = 0f,
            fogEndDistance = 150f
        });
        
        // Mist
        weatherPresets.Add(new WeatherPreset
        {
            weatherType = WeatherType.Mist,
            cloudCoverage = 0.4f,
            skyTint = new Color(0.85f, 0.87f, 0.9f),
            skyBrightness = 0.8f,
            sunIntensityMultiplier = 0.75f,
            sunColorTint = new Color(0.95f, 0.95f, 0.97f),
            ambientLightReduction = 0.2f,
            enableFog = true,
            fogDensity = 0.03f,
            fogColor = new Color(0.8f, 0.82f, 0.85f),
            fogStartDistance = 50f,
            fogEndDistance = 250f
        });
    }
    
    WeatherPreset GetPreset(WeatherType type)
    {
        foreach (var preset in weatherPresets)
        {
            if (preset.weatherType == type)
                return preset;
        }
        return weatherPresets[0]; // Return clear weather as default
    }
    
    public void SetWeather(WeatherType newWeather, bool immediate = false)
    {
        if (isTransitioning && !immediate)
            return;
        
        targetPreset = GetPreset(newWeather);
        currentWeather = newWeather;
        
        if (immediate)
        {
            currentPreset = targetPreset;
            ApplyWeatherImmediate(currentPreset);
            transitionProgress = 1f;
        }
        else
        {
            StartCoroutine(TransitionWeather());
        }
    }
    
    IEnumerator TransitionWeather()
    {
        isTransitioning = true;
        transitionProgress = 0f;
        
        WeatherPreset startPreset = currentPreset ?? targetPreset;
        
        float elapsed = 0f;
        
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            transitionProgress = Mathf.Clamp01(elapsed / transitionDuration);
            
            ApplyWeatherTransition(startPreset, targetPreset, transitionProgress);
            
            yield return null;
        }
        
        currentPreset = targetPreset;
        transitionProgress = 1f;
        isTransitioning = false;
    }
    
    void ApplyWeatherImmediate(WeatherPreset preset)
    {
        // Apply weather to unified runtime profile
        if (runtimeWeatherProfile != null)
        {
            ApplyWeatherToRuntimeProfile(preset);
        }
        else
        {
            // Fall back to legacy fog system
            ApplyLegacyFog(preset);
        }

        // Apply lighting modifications
        if (sunLight != null)
        {
            // Note: Actual intensity is controlled by DayNightCycleController
            // We just modify it relatively
            sunLight.color = preset.sunColorTint;
        }

        // Apply precipitation
        if (rainParticles != null)
        {
            if (preset.hasRain)
            {
                var emission = rainParticles.emission;
                emission.rateOverTime = preset.precipitationIntensity * 1000f;
                if (!rainParticles.isPlaying) rainParticles.Play();
            }
            else
            {
                rainParticles.Stop();
            }
        }

        if (snowParticles != null)
        {
            if (preset.hasSnow)
            {
                var emission = snowParticles.emission;
                emission.rateOverTime = preset.precipitationIntensity * 500f;
                if (!snowParticles.isPlaying) snowParticles.Play();
            }
            else
            {
                snowParticles.Stop();
            }
        }

        // Apply audio
        if (weatherAudioSource != null && preset.ambientSound != null)
        {
            weatherAudioSource.clip = preset.ambientSound;
            weatherAudioSource.volume = preset.ambientVolume;
            weatherAudioSource.loop = true;
            if (!weatherAudioSource.isPlaying)
                weatherAudioSource.Play();
        }
    }

    void ApplyLegacyFog(WeatherPreset preset)
    {
        // Apply fog using legacy settings (for backwards compatibility)
        RenderSettings.fog = preset.enableFog;
        if (preset.enableFog)
        {
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = preset.fogDensity;
            RenderSettings.fogColor = preset.fogColor;
        }
    }

    void ApplyWeatherTransition(WeatherPreset from, WeatherPreset to, float t)
    {
        // Smooth transition curve
        t = Mathf.SmoothStep(0f, 1f, t);

        // Unified single-profile weather blending
        if (runtimeWeatherProfile != null)
        {
            ApplyWeatherToRuntimeProfileLerp(from, to, t);
        }
        else
        {
            // Fall back to legacy fog transition
            RenderSettings.fog = from.enableFog || to.enableFog;
            if (RenderSettings.fog)
            {
                RenderSettings.fogDensity = Mathf.Lerp(from.fogDensity, to.fogDensity, t);
                RenderSettings.fogColor = Color.Lerp(from.fogColor, to.fogColor, t);
            }
        }
        
        // Lighting transition
        if (sunLight != null)
        {
            sunLight.color = Color.Lerp(from.sunColorTint, to.sunColorTint, t);
        }
        
        // Precipitation transition
        if (rainParticles != null)
        {
            if (from.hasRain || to.hasRain)
            {
                float rate = Mathf.Lerp(
                    from.hasRain ? from.precipitationIntensity * 1000f : 0f,
                    to.hasRain ? to.precipitationIntensity * 1000f : 0f,
                    t
                );
                var emission = rainParticles.emission;
                emission.rateOverTime = rate;
                
                if (rate > 0 && !rainParticles.isPlaying)
                    rainParticles.Play();
                else if (rate <= 0 && rainParticles.isPlaying)
                    rainParticles.Stop();
            }
        }
        
        if (snowParticles != null)
        {
            if (from.hasSnow || to.hasSnow)
            {
                float rate = Mathf.Lerp(
                    from.hasSnow ? from.precipitationIntensity * 500f : 0f,
                    to.hasSnow ? to.precipitationIntensity * 500f : 0f,
                    t
                );
                var emission = snowParticles.emission;
                emission.rateOverTime = rate;
                
                if (rate > 0 && !snowParticles.isPlaying)
                    snowParticles.Play();
                else if (rate <= 0 && snowParticles.isPlaying)
                    snowParticles.Stop();
            }
        }
        
        // Audio transition
        if (weatherAudioSource != null)
        {
            if (to.ambientSound != null)
            {
                if (weatherAudioSource.clip != to.ambientSound && t > 0.5f)
                {
                    weatherAudioSource.clip = to.ambientSound;
                    weatherAudioSource.Play();
                }
                weatherAudioSource.volume = Mathf.Lerp(from.ambientVolume, to.ambientVolume, t);
            }
        }
    }
    
    void ScheduleNextWeatherChange()
    {
        float duration = Random.Range(minWeatherDuration, maxWeatherDuration);
        nextWeatherChangeTime = Time.time + (duration * 60f);
    }
    
    void ChangeToRandomWeather()
    {
        WeatherType[] allWeathers = (WeatherType[])System.Enum.GetValues(typeof(WeatherType));
        WeatherType newWeather;
        
        do
        {
            newWeather = allWeathers[Random.Range(0, allWeathers.Length)];
        }
        while (newWeather == currentWeather);
        
        SetWeather(newWeather);
    }
    
    void DisplayDebugInfo()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 16;
        style.normal.textColor = Color.white;
        
        GUI.Label(new Rect(10, 110, 300, 30), $"Weather: {currentWeather}", style);
        GUI.Label(new Rect(10, 135, 300, 30), $"Transition: {transitionProgress * 100:F0}%", style);
        
        if (autoWeatherChanges)
        {
            float timeUntilChange = nextWeatherChangeTime - Time.time;
            GUI.Label(new Rect(10, 160, 300, 30), $"Next change in: {timeUntilChange:F0}s", style);
        }
    }
    
    // Public methods for external control
    
    public void SetWeatherImmediate(WeatherType weather)
    {
        SetWeather(weather, true);
    }
    
    public WeatherType GetCurrentWeather()
    {
        return currentWeather;
    }
    
    public bool IsTransitioning()
    {
        return isTransitioning;
    }
    
    public void EnableAutoWeather(bool enable)
    {
        autoWeatherChanges = enable;
        if (enable)
        {
            ScheduleNextWeatherChange();
        }
    }
}
