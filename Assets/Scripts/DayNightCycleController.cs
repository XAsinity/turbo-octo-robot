using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Controls the day/night cycle and manages the procedural skybox via HDRP Volume system.
/// Attach this to a GameObject in your scene (e.g., "DayNightController").
/// Works with HDRP's Volume Profile system - no longer uses RenderSettings.skybox.
/// </summary>
[ExecuteInEditMode]
public class DayNightCycleController : MonoBehaviour
{
    [Header("Time Settings")]
    [Tooltip("Current time in hours (0-24)")]
    [Range(0, 24)]
    public float currentTime = 12f;

    [Tooltip("How fast time progresses. 1 = real-time, 60 = 1 minute per second")]
    public float timeSpeed = 1f;

    [Tooltip("Length of a full day in real-world minutes")]
    public float dayLengthInMinutes = 20f;

    [Tooltip("Enable automatic time progression")]
    public bool autoProgressTime = true;

    [Header("Celestial Body Visibility")]
    [Tooltip("When false, sun and moon follow time. When true, you can control them independently")]
    public bool independentSunMoonControl = false;

    [Tooltip("Force sun to be visible (only when independent control is enabled)")]
    public bool forceShowSun = true;

    [Tooltip("Force moon to be visible (only when independent control is enabled)")]
    public bool forceShowMoon = false;

    [Tooltip("Sun height override (-1 to 1, only when independent control is enabled)")]
    [Range(-1, 1)]
    public float sunHeightOverride = 0.5f;

    [Tooltip("Moon height override (-1 to 1, only when independent control is enabled)")]
    [Range(-1, 1)]
    public float moonHeightOverride = -0.5f;

    [Header("HDRP Sky Volume")]
    [Tooltip("The Volume GameObject that contains your Procedural Day Night Sky settings")]
    public Volume skyVolume;

    [Header("Sun and Moon Settings")]
    [Tooltip("The main directional light (Sun)")]
    public Light sunLight;
    
    [Tooltip("Optional moon light")]
    public Light moonLight;
    
    [Tooltip("Rotation speed of celestial bodies")]
    public float celestialRotationSpeed = 15f;
    
    [Header("Sun Light Settings")]
    public Gradient sunLightColor;
    public AnimationCurve sunLightIntensity;
    
    [Header("Moon Light Settings")]
    public Gradient moonLightColor;
    public AnimationCurve moonLightIntensity;
    
    [Header("Ambient Lighting")]
    public Gradient ambientColor;
    public AnimationCurve ambientIntensity;
    
    [Header("Debug")]
    public bool showDebugInfo = false;
    public bool enableExtendedDebug = false;

    private float timeMultiplier;
    private float lastDebugTime = 0f;
    private const float debugInterval = 2f; // Log every 2 seconds
    private ProceduralDayNightSkySettings cachedSkySettings; // Cached reference to sky settings in Volume

    bool TryGetSkyProfile(out VolumeProfile profile)
    {
        profile = null;
        if (skyVolume == null) return false;

        // Prefer sharedProfile in editor/inspection to avoid cloned-profile null-reference issues
        profile = skyVolume.sharedProfile;
        if (profile != null) return true;

        try
        {
            profile = skyVolume.profile;
        }
        catch
        {
            profile = null;
        }

        return profile != null;
    }

    void EnsureSkyOverrides(VolumeProfile profile)
    {
        if (profile == null) return;

        if (!profile.TryGet(out VisualEnvironment visualEnvironment))
        {
            visualEnvironment = profile.Add<VisualEnvironment>();
        }

        visualEnvironment.skyType.overrideState = true;
        visualEnvironment.skyType.value = ProceduralDayNightSkySettings.SkyUniqueId;

        if (!profile.TryGet(out ProceduralDayNightSkySettings skySettings))
        {
            skySettings = profile.Add<ProceduralDayNightSkySettings>();
        }

        cachedSkySettings = skySettings;
    }

    void Start()
    {
        if (enableExtendedDebug) Debug.Log("=== [DEBUG] DayNightController.Start() called ===");

        InitializeDefaults();

        // Auto-find Volume if not assigned
        if (skyVolume == null)
        {
            skyVolume = GetComponent<Volume>();
            if (skyVolume == null)
            {
                skyVolume = FindFirstObjectByType<Volume>();
            }

            if (enableExtendedDebug)
            {
                if (skyVolume != null)
                    Debug.Log($"[DEBUG] Auto-found Volume: {skyVolume.name}");
                else
                    Debug.LogWarning("[DEBUG] No Volume found in scene! Please create one with 'Procedural Day Night Sky' override.");
            }
        }

        // Cache reference to sky settings in Volume
        if (skyVolume != null && TryGetSkyProfile(out VolumeProfile skyProfile))
        {
            EnsureSkyOverrides(skyProfile);

            if (cachedSkySettings != null)
            {
                if (enableExtendedDebug)
                {
                    Debug.Log($"[DEBUG] Found Procedural Day Night Sky settings in Volume Profile");
                }
            }
            else
            {
                Debug.LogError("[DayNightController] Volume Profile does not have 'Procedural Day Night Sky' override! Add it via Add Override > Sky > Procedural Day Night Sky");
            }
        }
        else
        {
            Debug.LogWarning("[DayNightController] No Volume assigned! Sky won't render. Please assign a Volume with 'Procedural Day Night Sky' override.");
        }

        UpdateSkybox();

        if (enableExtendedDebug)
        {
            Debug.Log("=== [DEBUG] DayNightController.Start() completed ===");
        }
    }

    void Update()
    {
        if (autoProgressTime)
        {
            // Calculate time multiplier based on day length
            timeMultiplier = (24f / (dayLengthInMinutes * 60f)) * timeSpeed;

            // Progress time
            currentTime += Time.deltaTime * timeMultiplier;

            // Wrap around 24 hours
            if (currentTime >= 24f)
                currentTime -= 24f;
        }

        UpdateSkybox();
        UpdateLighting();

        // Extended debug logging (timed to avoid spam)
        if (enableExtendedDebug && Time.time - lastDebugTime > debugInterval)
        {
            lastDebugTime = Time.time;
            LogUpdateInfo();
        }
    }

    void LogUpdateInfo()
    {
        Debug.Log($"--- [DEBUG UPDATE] Time: {currentTime:F2} ---");
        if (cachedSkySettings != null)
        {
            Vector3 sunDir = cachedSkySettings.sunDirection.value;
            Vector3 moonDir = cachedSkySettings.moonDirection.value;
            Debug.Log($"[DEBUG] Sun Direction: ({sunDir.x:F2}, {sunDir.y:F2}, {sunDir.z:F2})");
            Debug.Log($"[DEBUG] Moon Direction: ({moonDir.x:F2}, {moonDir.y:F2}, {moonDir.z:F2})");
            Debug.Log($"[DEBUG] Sun Height (Y): {sunDir.y:F2} (positive=day, negative=night)");
        }
        else
        {
            Debug.LogWarning("[DEBUG] ProceduralDayNightSkySettings not cached.");
        }

        Debug.Log($"[DEBUG] Auto Progress Time: {autoProgressTime}");
    }

    void OnGUI()
    {
        if (showDebugInfo)
        {
            DisplayDebugInfo();
        }
    }
    
    void InitializeDefaults()
    {
        // Initialize sun light color gradient if empty
        if (sunLightColor == null || sunLightColor.colorKeys.Length == 0)
        {
            GradientColorKey[] colorKeys = new GradientColorKey[5];
            GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
            
            // Midnight
            colorKeys[0] = new GradientColorKey(new Color(0.2f, 0.2f, 0.3f), 0f);
            // Sunrise
            colorKeys[1] = new GradientColorKey(new Color(1f, 0.6f, 0.3f), 0.25f);
            // Noon
            colorKeys[2] = new GradientColorKey(new Color(1f, 0.95f, 0.9f), 0.5f);
            // Sunset
            colorKeys[3] = new GradientColorKey(new Color(1f, 0.5f, 0.2f), 0.75f);
            // Midnight
            colorKeys[4] = new GradientColorKey(new Color(0.2f, 0.2f, 0.3f), 1f);
            
            alphaKeys[0] = new GradientAlphaKey(1f, 0f);
            alphaKeys[1] = new GradientAlphaKey(1f, 1f);
            
            sunLightColor = new Gradient();
            sunLightColor.SetKeys(colorKeys, alphaKeys);
        }
        
        // Initialize sun light intensity curve if empty
        if (sunLightIntensity == null || sunLightIntensity.length == 0)
        {
            sunLightIntensity = new AnimationCurve();
            sunLightIntensity.AddKey(0f, 0f);      // Midnight
            sunLightIntensity.AddKey(0.25f, 0.8f); // Sunrise
            sunLightIntensity.AddKey(0.5f, 1.5f);  // Noon
            sunLightIntensity.AddKey(0.75f, 0.8f); // Sunset
            sunLightIntensity.AddKey(1f, 0f);      // Midnight
        }
        
        // Initialize moon light color gradient
        if (moonLightColor == null || moonLightColor.colorKeys.Length == 0)
        {
            GradientColorKey[] colorKeys = new GradientColorKey[2];
            GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
            
            colorKeys[0] = new GradientColorKey(new Color(0.6f, 0.7f, 1f), 0f);
            colorKeys[1] = new GradientColorKey(new Color(0.6f, 0.7f, 1f), 1f);
            
            alphaKeys[0] = new GradientAlphaKey(1f, 0f);
            alphaKeys[1] = new GradientAlphaKey(1f, 1f);
            
            moonLightColor = new Gradient();
            moonLightColor.SetKeys(colorKeys, alphaKeys);
        }
        
        // Initialize moon light intensity curve
        if (moonLightIntensity == null || moonLightIntensity.length == 0)
        {
            moonLightIntensity = new AnimationCurve();
            moonLightIntensity.AddKey(0f, 0.3f);   // Midnight
            moonLightIntensity.AddKey(0.25f, 0.1f); // Sunrise
            moonLightIntensity.AddKey(0.5f, 0f);    // Noon
            moonLightIntensity.AddKey(0.75f, 0.1f); // Sunset
            moonLightIntensity.AddKey(1f, 0.3f);    // Midnight
        }
        
        // Initialize ambient color gradient
        if (ambientColor == null || ambientColor.colorKeys.Length == 0)
        {
            GradientColorKey[] colorKeys = new GradientColorKey[3];
            GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
            
            colorKeys[0] = new GradientColorKey(new Color(0.1f, 0.1f, 0.2f), 0f);   // Night
            colorKeys[1] = new GradientColorKey(new Color(0.5f, 0.6f, 0.7f), 0.5f);  // Day
            colorKeys[2] = new GradientColorKey(new Color(0.1f, 0.1f, 0.2f), 1f);   // Night
            
            alphaKeys[0] = new GradientAlphaKey(1f, 0f);
            alphaKeys[1] = new GradientAlphaKey(1f, 1f);
            
            ambientColor = new Gradient();
            ambientColor.SetKeys(colorKeys, alphaKeys);
        }
        
        // Initialize ambient intensity curve
        if (ambientIntensity == null || ambientIntensity.length == 0)
        {
            ambientIntensity = new AnimationCurve();
            ambientIntensity.AddKey(0f, 0.2f);   // Midnight
            ambientIntensity.AddKey(0.5f, 1f);    // Noon
            ambientIntensity.AddKey(1f, 0.2f);   // Midnight
        }
    }
    
    void UpdateSkybox()
    {
        // Update via HDRP Volume system instead of material directly
        if (cachedSkySettings == null)
        {
            if (enableExtendedDebug && Time.frameCount % 300 == 0) // Log warning every 300 frames (5 seconds at 60fps)
            {
                Debug.LogWarning("[DayNightController] No sky settings found! Make sure Volume has 'Procedural Day Night Sky' override.");
            }
            return;
        }

        Vector3 sunDirection;
        Vector3 moonDirection;

        if (independentSunMoonControl)
        {
            // Independent control - use override values
            float sunAngle = Mathf.Asin(sunHeightOverride) * Mathf.Rad2Deg;
            float moonAngle = Mathf.Asin(moonHeightOverride) * Mathf.Rad2Deg;

            sunDirection = Quaternion.Euler(sunAngle, 0, 0) * Vector3.forward;
            moonDirection = Quaternion.Euler(moonAngle, 0, 0) * Vector3.forward;

            // Override visibility by setting direction below horizon if disabled
            if (!forceShowSun)
            {
                sunDirection = new Vector3(0, -1, 0); // Below horizon
            }
            if (!forceShowMoon)
            {
                moonDirection = new Vector3(0, -1, 0); // Below horizon
            }
        }
        else
        {
            // Time-based control (default behavior)
            float sunAngle = -(currentTime - 6f) * 15f; // Sunrise at 6 AM, noon overhead, midnight below horizon
            float moonAngle = sunAngle + 180f; // Moon opposite to sun

            sunDirection = Quaternion.Euler(sunAngle, 0, 0) * Vector3.forward;
            moonDirection = Quaternion.Euler(moonAngle, 0, 0) * Vector3.forward;
        }

        // Update Volume settings (HDRP will handle rendering via ProceduralDayNightSkyRenderer)
        cachedSkySettings.sunDirection.value = sunDirection;
        cachedSkySettings.moonDirection.value = moonDirection;

    }
    
    void UpdateLighting()
    {
        float normalizedTime = currentTime / 24f;
        
        // Update sun light
        if (sunLight != null)
        {
            // Rotate sun
            float sunAngle = -(currentTime - 6f) * 15f;
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 0, 0);
            
            // Update sun color and intensity
            sunLight.color = sunLightColor.Evaluate(normalizedTime);
            sunLight.intensity = sunLightIntensity.Evaluate(normalizedTime);
            
            // Disable sun at night
            sunLight.enabled = sunLight.intensity > 0.01f;
        }
        
        // Update moon light
        if (moonLight != null)
        {
            // Rotate moon
            float moonAngle = -(currentTime - 6f) * 15f + 180f;
            moonLight.transform.rotation = Quaternion.Euler(moonAngle, 0, 0);
            
            // Update moon color and intensity
            moonLight.color = moonLightColor.Evaluate(normalizedTime);
            moonLight.intensity = moonLightIntensity.Evaluate(normalizedTime);
            
            // Disable moon during day
            moonLight.enabled = moonLight.intensity > 0.01f;
        }
        
        // Update ambient lighting
        RenderSettings.ambientLight = ambientColor.Evaluate(normalizedTime);
        RenderSettings.ambientIntensity = ambientIntensity.Evaluate(normalizedTime);
    }
    
    void DisplayDebugInfo()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 16;
        style.normal.textColor = Color.white;

        GUI.Label(new Rect(10, 10, 400, 30), $"Time: {currentTime:F2} ({GetTimeOfDayString()})", style);
        GUI.Label(new Rect(10, 35, 400, 30), $"Time Speed: {timeSpeed}x", style);
        GUI.Label(new Rect(10, 60, 400, 30), $"Day Length: {dayLengthInMinutes} min", style);

        // Show sun direction for debugging
        if (cachedSkySettings != null)
        {
            Vector3 sunDir = cachedSkySettings.sunDirection.value;
            GUI.Label(new Rect(10, 85, 400, 30), $"Sun Dir: ({sunDir.x:F2}, {sunDir.y:F2}, {sunDir.z:F2})", style);
            GUI.Label(new Rect(10, 110, 400, 30), $"Sun Height (Y): {sunDir.y:F2}", style);
        }
        else
        {
            GUI.Label(new Rect(10, 85, 400, 30), "Volume not configured!", style);
        }
    }
    
    string GetTimeOfDayString()
    {
        int hours = Mathf.FloorToInt(currentTime);
        int minutes = Mathf.FloorToInt((currentTime - hours) * 60);
        string period = hours >= 12 ? "PM" : "AM";
        int displayHours = hours > 12 ? hours - 12 : (hours == 0 ? 12 : hours);
        return $"{displayHours:D2}:{minutes:D2} {period}";
    }
    
    // Public methods for external control
    
    /// <summary>
    /// Set the time to a specific hour (0-24)
    /// </summary>
    public void SetTime(float time)
    {
        currentTime = Mathf.Clamp(time, 0f, 24f);
        UpdateSkybox();
        UpdateLighting();
    }
    
    /// <summary>
    /// Set the time speed multiplier
    /// </summary>
    public void SetTimeSpeed(float speed)
    {
        timeSpeed = Mathf.Max(0, speed);
    }
    
    /// <summary>
    /// Pause time progression
    /// </summary>
    public void PauseTime()
    {
        autoProgressTime = false;
    }
    
    /// <summary>
    /// Resume time progression
    /// </summary>
    public void ResumeTime()
    {
        autoProgressTime = true;
    }
    
    /// <summary>
    /// Get current time in 24-hour format
    /// </summary>
    public float GetCurrentTime()
    {
        return currentTime;
    }
    
    /// <summary>
    /// Check if it's currently day time (6 AM - 6 PM)
    /// </summary>
    public bool IsDaytime()
    {
        return currentTime >= 6f && currentTime < 18f;
    }
    
    /// <summary>
    /// Check if it's currently night time
    /// </summary>
    public bool IsNighttime()
    {
        return !IsDaytime();
    }
    
    /// <summary>
    /// Get normalized time (0-1) where 0 = midnight, 0.5 = noon, 1 = midnight
    /// </summary>
    public float GetNormalizedTime()
    {
        return currentTime / 24f;
    }
}
