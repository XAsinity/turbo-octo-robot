using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

/// <summary>
/// Custom editor for DayNightCycleController with enhanced UI and quick setup tools
/// </summary>
[CustomEditor(typeof(DayNightCycleController))]
public class DayNightCycleControllerEditor : Editor
{
    private DayNightCycleController controller;

    private SerializedProperty currentTime;
    private SerializedProperty timeSpeed;
    private SerializedProperty dayLengthInMinutes;
    private SerializedProperty autoProgressTime;
    private SerializedProperty skyVolume;
    private SerializedProperty sunLight;
    private SerializedProperty moonLight;
    private SerializedProperty celestialRotationSpeed;
    private SerializedProperty sunLightColor;
    private SerializedProperty sunLightIntensity;
    private SerializedProperty moonLightColor;
    private SerializedProperty moonLightIntensity;
    private SerializedProperty ambientColor;
    private SerializedProperty ambientIntensity;
    private SerializedProperty showDebugInfo;
    private SerializedProperty enableExtendedDebug;

    void OnEnable()
    {
        if (target == null) return; // Safety check

        controller = (DayNightCycleController)target;

        currentTime = serializedObject.FindProperty("currentTime");
        timeSpeed = serializedObject.FindProperty("timeSpeed");
        dayLengthInMinutes = serializedObject.FindProperty("dayLengthInMinutes");
        autoProgressTime = serializedObject.FindProperty("autoProgressTime");
        skyVolume = serializedObject.FindProperty("skyVolume");
        sunLight = serializedObject.FindProperty("sunLight");
        moonLight = serializedObject.FindProperty("moonLight");
        celestialRotationSpeed = serializedObject.FindProperty("celestialRotationSpeed");
        sunLightColor = serializedObject.FindProperty("sunLightColor");
        sunLightIntensity = serializedObject.FindProperty("sunLightIntensity");
        moonLightColor = serializedObject.FindProperty("moonLightColor");
        moonLightIntensity = serializedObject.FindProperty("moonLightIntensity");
        ambientColor = serializedObject.FindProperty("ambientColor");
        ambientIntensity = serializedObject.FindProperty("ambientIntensity");
        showDebugInfo = serializedObject.FindProperty("showDebugInfo");
        enableExtendedDebug = serializedObject.FindProperty("enableExtendedDebug");
    }
    
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Day/Night Cycle Controller", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        // Quick Time Presets
        DrawQuickTimePresets();
        
        EditorGUILayout.Space();
        
        // Time Settings
        EditorGUILayout.LabelField("Time Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(currentTime);
        EditorGUILayout.PropertyField(timeSpeed);
        EditorGUILayout.PropertyField(dayLengthInMinutes);
        EditorGUILayout.PropertyField(autoProgressTime);
        
        EditorGUILayout.Space();
        
        // Time of Day Display
        int hours = Mathf.FloorToInt(controller.GetCurrentTime());
        int minutes = Mathf.FloorToInt((controller.GetCurrentTime() - hours) * 60);
        string period = hours >= 12 ? "PM" : "AM";
        int displayHours = hours > 12 ? hours - 12 : (hours == 0 ? 12 : hours);
        EditorGUILayout.HelpBox($"Current Time: {displayHours:D2}:{minutes:D2} {period}", MessageType.Info);
        
        EditorGUILayout.Space();

        // HDRP Sky Volume (NEW - Required for HDRP Custom Sky)
        EditorGUILayout.LabelField("HDRP Sky Volume (Required)", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(skyVolume, new GUIContent("Sky Volume", "The Volume GameObject containing Procedural Day Night Sky settings"));

        if (skyVolume.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("⚠️ CRITICAL: No Sky Volume assigned! The sky will NOT render.\n\n" +
                "This HDRP system requires a Volume with 'Procedural Day Night Sky' override.\n" +
                "See HDRP_CUSTOM_SKY_SETUP.md for complete setup instructions.", MessageType.Error);

            if (GUILayout.Button("📖 Open Setup Guide", GUILayout.Height(30)))
            {
                string guidePath = System.IO.Path.Combine(Application.dataPath, "..", "HDRP_CUSTOM_SKY_SETUP.md");
                if (System.IO.File.Exists(guidePath))
                {
                    System.Diagnostics.Process.Start(guidePath);
                }
                else
                {
                    EditorUtility.DisplayDialog("Setup Guide", 
                        "HDRP_CUSTOM_SKY_SETUP.md not found!\n\n" +
                        "Quick setup:\n" +
                        "1. Create Volume Profile\n" +
                        "2. Add Override → Sky → Procedural Day Night Sky\n" +
                        "3. Create Global Volume in scene\n" +
                        "4. Assign profile to Volume\n" +
                        "5. Assign Volume here", "OK");
                }
            }
        }
        else
        {
            Volume vol = skyVolume.objectReferenceValue as Volume;
            VolumeProfile profile = vol != null ? vol.sharedProfile : null;
            if (vol != null && profile != null)
            {
                EditorGUILayout.HelpBox($"✅ Volume assigned: {vol.name}\nProfile: {profile.name}", MessageType.Info);
            }
            else if (vol != null && profile == null)
            {
                EditorGUILayout.HelpBox("Volume has no profile assigned! Assign a Volume Profile with 'Procedural Day Night Sky' override.", MessageType.Warning);
            }
        }

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox("Sky rendering is fully driven by HDRP Volume overrides. No skybox material assignment is required.", MessageType.Info);
        EditorGUILayout.Space();
        
        // Sun and Moon Settings
        EditorGUILayout.LabelField("Sun and Moon Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(sunLight);
        EditorGUILayout.PropertyField(moonLight);
        EditorGUILayout.PropertyField(celestialRotationSpeed);
        
        if (sunLight.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("No Sun Light assigned. Create a Directional Light and assign it here.", MessageType.Warning);
            if (GUILayout.Button("Create Sun Light"))
            {
                CreateSunLight();
            }
        }
        
        if (moonLight.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("No Moon Light assigned. This is optional, but recommended for night lighting.", MessageType.Info);
            if (GUILayout.Button("Create Moon Light"))
            {
                CreateMoonLight();
            }
        }
        
        EditorGUILayout.Space();
        
        // Sun Light Settings
        EditorGUILayout.LabelField("Sun Light Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(sunLightColor);
        EditorGUILayout.PropertyField(sunLightIntensity);
        
        EditorGUILayout.Space();
        
        // Moon Light Settings
        EditorGUILayout.LabelField("Moon Light Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(moonLightColor);
        EditorGUILayout.PropertyField(moonLightIntensity);
        
        EditorGUILayout.Space();
        
        // Ambient Lighting
        EditorGUILayout.LabelField("Ambient Lighting", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(ambientColor);
        EditorGUILayout.PropertyField(ambientIntensity);
        
        EditorGUILayout.Space();
        
        // Debug
        EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(showDebugInfo);
        EditorGUILayout.PropertyField(enableExtendedDebug);

        if (enableExtendedDebug.boolValue)
        {
            EditorGUILayout.HelpBox("Extended Debug Mode: Logs material properties and update info every 2 seconds. Check Console for detailed output.", MessageType.Info);
        }
        
        EditorGUILayout.Space();
        
        // Quick Actions
        DrawQuickActions();
        
        serializedObject.ApplyModifiedProperties();
        
        // Force update if in edit mode
        if (!Application.isPlaying && GUI.changed)
        {
            EditorApplication.QueuePlayerLoopUpdate();
        }
    }
    
    void DrawQuickTimePresets()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Quick Time Presets", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Midnight\n00:00"))
        {
            controller.SetTime(0f);
            EditorUtility.SetDirty(controller);
        }
        
        if (GUILayout.Button("Sunrise\n06:00"))
        {
            controller.SetTime(6f);
            EditorUtility.SetDirty(controller);
        }
        
        if (GUILayout.Button("Noon\n12:00"))
        {
            controller.SetTime(12f);
            EditorUtility.SetDirty(controller);
        }
        
        if (GUILayout.Button("Sunset\n18:00"))
        {
            controller.SetTime(18f);
            EditorUtility.SetDirty(controller);
        }
        
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }
    
    void DrawQuickActions()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Slow (10x)"))
        {
            controller.SetTimeSpeed(10f);
            EditorUtility.SetDirty(controller);
        }
        
        if (GUILayout.Button("Medium (50x)"))
        {
            controller.SetTimeSpeed(50f);
            EditorUtility.SetDirty(controller);
        }
        
        if (GUILayout.Button("Fast (100x)"))
        {
            controller.SetTimeSpeed(100f);
            EditorUtility.SetDirty(controller);
        }
        
        if (GUILayout.Button("Very Fast (500x)"))
        {
            controller.SetTimeSpeed(500f);
            EditorUtility.SetDirty(controller);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (Application.isPlaying)
        {
            if (controller.autoProgressTime)
            {
                if (GUILayout.Button("⏸ Pause Time"))
                {
                    controller.PauseTime();
                }
            }
            else
            {
                if (GUILayout.Button("▶ Resume Time"))
                {
                    controller.ResumeTime();
                }
            }
        }
        
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }
    
    void CreateSunLight()
    {
        GameObject sunObj = new GameObject("Sun");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.956f, 0.839f);
        sun.intensity = 1.5f;
        sun.shadows = LightShadows.Soft;
        
        sunObj.transform.position = new Vector3(0, 10, 0);
        sunObj.transform.rotation = Quaternion.Euler(50, 0, 0);
        
        controller.sunLight = sun;
        EditorUtility.SetDirty(controller);
        
        Selection.activeGameObject = sunObj;
    }
    
    void CreateMoonLight()
    {
        GameObject moonObj = new GameObject("Moon");
        Light moon = moonObj.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.6f, 0.7f, 1f);
        moon.intensity = 0.3f;
        moon.shadows = LightShadows.None; // Moon doesn't cast shadows to avoid HDRP shadow atlas conflict

        moonObj.transform.position = new Vector3(0, 10, 0);
        moonObj.transform.rotation = Quaternion.Euler(230, 0, 0);

        controller.moonLight = moon;
        EditorUtility.SetDirty(controller);

        Selection.activeGameObject = moonObj;
    }
}
