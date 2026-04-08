using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom editor for WeatherSystem with enhanced UI and preview tools
/// </summary>
[CustomEditor(typeof(WeatherSystem))]
public class WeatherSystemEditor : Editor
{
    private WeatherSystem weatherSystem;
    
    private SerializedProperty currentWeather;
    private SerializedProperty transitionProgress;
    private SerializedProperty transitionDuration;
    private SerializedProperty autoWeatherChanges;
    private SerializedProperty minWeatherDuration;
    private SerializedProperty maxWeatherDuration;
    private SerializedProperty weatherPresets;
    private SerializedProperty weatherVolume;
    private SerializedProperty sourceWeatherProfile;
    private SerializedProperty sunLight;
    private SerializedProperty rainParticles;
    private SerializedProperty snowParticles;
    private SerializedProperty weatherAudioSource;
    private SerializedProperty showDebugInfo;
    
    void OnEnable()
    {
        weatherSystem = (WeatherSystem)target;
        
        currentWeather = serializedObject.FindProperty("currentWeather");
        transitionProgress = serializedObject.FindProperty("transitionProgress");
        transitionDuration = serializedObject.FindProperty("transitionDuration");
        autoWeatherChanges = serializedObject.FindProperty("autoWeatherChanges");
        minWeatherDuration = serializedObject.FindProperty("minWeatherDuration");
        maxWeatherDuration = serializedObject.FindProperty("maxWeatherDuration");
        weatherPresets = serializedObject.FindProperty("weatherPresets");
        weatherVolume = serializedObject.FindProperty("weatherVolume");
        sourceWeatherProfile = serializedObject.FindProperty("sourceWeatherProfile");
        sunLight = serializedObject.FindProperty("sunLight");
        rainParticles = serializedObject.FindProperty("rainParticles");
        snowParticles = serializedObject.FindProperty("snowParticles");
        weatherAudioSource = serializedObject.FindProperty("weatherAudioSource");
        showDebugInfo = serializedObject.FindProperty("showDebugInfo");
    }
    
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Weather System Controller", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        // Quick Weather Selection
        DrawQuickWeatherSelection();
        
        EditorGUILayout.Space();
        
        // Current Weather Status
        DrawCurrentWeatherStatus();
        
        EditorGUILayout.Space();
        
        // Current Weather
        EditorGUILayout.LabelField("Current Weather", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(currentWeather);
        
        if (weatherSystem.IsTransitioning())
        {
            EditorGUILayout.PropertyField(transitionProgress);
            EditorGUILayout.HelpBox("Weather is currently transitioning...", MessageType.Info);
        }
        
        EditorGUILayout.Space();
        
        // Transition Settings
        EditorGUILayout.LabelField("Transition Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(transitionDuration);
        EditorGUILayout.PropertyField(autoWeatherChanges);
        
        if (autoWeatherChanges.boolValue)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(minWeatherDuration);
            EditorGUILayout.PropertyField(maxWeatherDuration);
            EditorGUI.indentLevel--;
            
            EditorGUILayout.HelpBox("Weather will automatically change randomly between min and max duration.", MessageType.Info);
        }
        
        EditorGUILayout.Space();
        
        // References
        EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(weatherVolume);
        EditorGUILayout.PropertyField(sourceWeatherProfile);
        EditorGUILayout.PropertyField(sunLight);
        EditorGUILayout.PropertyField(rainParticles);
        EditorGUILayout.PropertyField(snowParticles);
        EditorGUILayout.PropertyField(weatherAudioSource);

        EditorGUILayout.HelpBox("Weather now uses one runtime profile derived from Source Weather Profile. Per-weather profile swapping is legacy only.", MessageType.Info);
        
        // Validation warnings
        DrawValidationWarnings();
        
        EditorGUILayout.Space();
        
        // Weather Presets
        EditorGUILayout.LabelField("Weather Presets", EditorStyles.boldLabel);
        
        if (weatherPresets.arraySize == 0)
        {
            EditorGUILayout.HelpBox("No weather presets found. They will be created automatically at runtime.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.PropertyField(weatherPresets, true);
        }
        
        EditorGUILayout.Space();
        
        // Debug
        EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(showDebugInfo);
        
        EditorGUILayout.Space();
        
        // Setup Helpers
        DrawSetupHelpers();
        
        serializedObject.ApplyModifiedProperties();
        
        // Force update if in edit mode
        if (!Application.isPlaying && GUI.changed)
        {
            EditorApplication.QueuePlayerLoopUpdate();
        }
    }
    
    void DrawQuickWeatherSelection()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Quick Weather Selection", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("☀️ Clear"))
        {
            SetWeather(WeatherSystem.WeatherType.Clear);
        }
        
        if (GUILayout.Button("🌤️ Partly Cloudy"))
        {
            SetWeather(WeatherSystem.WeatherType.PartlyCloudy);
        }
        
        if (GUILayout.Button("☁️ Overcast"))
        {
            SetWeather(WeatherSystem.WeatherType.Overcast);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("🌧️ Rain"))
        {
            SetWeather(WeatherSystem.WeatherType.Rain);
        }
        
        if (GUILayout.Button("⛈️ Storm"))
        {
            SetWeather(WeatherSystem.WeatherType.Thunderstorm);
        }
        
        if (GUILayout.Button("❄️ Snow"))
        {
            SetWeather(WeatherSystem.WeatherType.Snow);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("🌫️ Fog"))
        {
            SetWeather(WeatherSystem.WeatherType.Fog);
        }
        
        if (GUILayout.Button("🌁 Mist"))
        {
            SetWeather(WeatherSystem.WeatherType.Mist);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }
    
    void DrawCurrentWeatherStatus()
    {
        string statusIcon = GetWeatherIcon(weatherSystem.GetCurrentWeather());
        string statusText = $"{statusIcon} Current Weather: {weatherSystem.GetCurrentWeather()}";
        
        MessageType messageType = MessageType.Info;
        
        switch (weatherSystem.GetCurrentWeather())
        {
            case WeatherSystem.WeatherType.Thunderstorm:
            case WeatherSystem.WeatherType.HeavyRain:
            case WeatherSystem.WeatherType.HeavySnow:
                messageType = MessageType.Warning;
                break;
        }
        
        EditorGUILayout.HelpBox(statusText, messageType);
    }
    
    string GetWeatherIcon(WeatherSystem.WeatherType weather)
    {
        switch (weather)
        {
            case WeatherSystem.WeatherType.Clear: return "☀️";
            case WeatherSystem.WeatherType.SlightlyCloudy: return "🌤️";
            case WeatherSystem.WeatherType.PartlyCloudy: return "⛅";
            case WeatherSystem.WeatherType.Overcast: return "☁️";
            case WeatherSystem.WeatherType.LightRain: return "🌦️";
            case WeatherSystem.WeatherType.Rain: return "🌧️";
            case WeatherSystem.WeatherType.HeavyRain: return "🌧️";
            case WeatherSystem.WeatherType.Thunderstorm: return "⛈️";
            case WeatherSystem.WeatherType.LightSnow: return "🌨️";
            case WeatherSystem.WeatherType.Snow: return "❄️";
            case WeatherSystem.WeatherType.HeavySnow: return "❄️";
            case WeatherSystem.WeatherType.Fog: return "🌫️";
            case WeatherSystem.WeatherType.Mist: return "🌁";
            default: return "🌍";
        }
    }
    
    void DrawValidationWarnings()
    {
        bool hasWarnings = false;
        
        if (rainParticles.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("⚠️ No Rain Particle System assigned. Rain weather will not work.", MessageType.Warning);
            hasWarnings = true;
        }
        
        if (snowParticles.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("⚠️ No Snow Particle System assigned. Snow weather will not work.", MessageType.Warning);
            hasWarnings = true;
        }
        
        if (sunLight.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("⚠️ No Sun Light assigned. Weather lighting changes will not work.", MessageType.Warning);
            hasWarnings = true;
        }

        if (weatherVolume.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("⚠️ No Weather Volume assigned. Unified HDRP weather profile blending will not run.", MessageType.Warning);
            hasWarnings = true;
        }
        
        if (!hasWarnings)
        {
            EditorGUILayout.HelpBox("✅ All references are properly configured!", MessageType.Info);
        }
    }
    
    void DrawSetupHelpers()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Setup Helpers", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Create Rain Particles"))
        {
            CreateRainParticles();
        }
        
        if (GUILayout.Button("Create Snow Particles"))
        {
            CreateSnowParticles();
        }
        
        EditorGUILayout.EndHorizontal();
        
        if (GUILayout.Button("Create Audio Source"))
        {
            CreateAudioSource();
        }
        
        if (GUILayout.Button("📖 Open Setup Guide"))
        {
            Application.OpenURL("file://" + Application.dataPath + "/../WEATHER_SETUP.md");
        }
        
        EditorGUILayout.EndVertical();
    }
    
    void SetWeather(WeatherSystem.WeatherType weather)
    {
        if (Application.isPlaying)
        {
            weatherSystem.SetWeather(weather);
        }
        else
        {
            currentWeather.enumValueIndex = (int)weather;
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(weatherSystem);
        }
    }
    
    void CreateRainParticles()
    {
        GameObject rainObj = new GameObject("Rain");
        rainObj.transform.position = new Vector3(0, 20, 0);
        
        ParticleSystem ps = rainObj.AddComponent<ParticleSystem>();
        
        var main = ps.main;
        main.duration = 5f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(20f, 30f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        main.startColor = new Color(1f, 1f, 1f, 0.4f);
        main.gravityModifier = 2f;
        main.maxParticles = 5000;
        
        var emission = ps.emission;
        emission.rateOverTime = 0;
        
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(50, 1, 50);
        
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.1f;
        renderer.lengthScale = 2f;
        
        rainParticles.objectReferenceValue = ps;
        serializedObject.ApplyModifiedProperties();
        
        Selection.activeGameObject = rainObj;
        EditorUtility.SetDirty(weatherSystem);
    }
    
    void CreateSnowParticles()
    {
        GameObject snowObj = new GameObject("Snow");
        snowObj.transform.position = new Vector3(0, 20, 0);
        
        ParticleSystem ps = snowObj.AddComponent<ParticleSystem>();
        
        var main = ps.main;
        main.duration = 5f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        main.startColor = Color.white;
        main.gravityModifier = 0.1f;
        main.maxParticles = 3000;
        
        var emission = ps.emission;
        emission.rateOverTime = 0;
        
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(50, 1, 50);
        
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
        
        var rotationOverLifetime = ps.rotationOverLifetime;
        rotationOverLifetime.enabled = true;
        rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-45f, 45f);
        
        snowParticles.objectReferenceValue = ps;
        serializedObject.ApplyModifiedProperties();
        
        Selection.activeGameObject = snowObj;
        EditorUtility.SetDirty(weatherSystem);
    }
    
    void CreateAudioSource()
    {
        AudioSource audioSource = weatherSystem.GetComponent<AudioSource>();
        
        if (audioSource == null)
        {
            audioSource = weatherSystem.gameObject.AddComponent<AudioSource>();
        }
        
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.5f;
        
        weatherAudioSource.objectReferenceValue = audioSource;
        serializedObject.ApplyModifiedProperties();
        
        EditorUtility.SetDirty(weatherSystem);
    }
}
