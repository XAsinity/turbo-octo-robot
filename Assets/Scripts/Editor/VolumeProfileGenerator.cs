using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.IO;

/// <summary>
/// Editor utility to generate HDRP Volume Profiles for each weather type
/// </summary>
public class VolumeProfileGenerator : EditorWindow
{
    private string outputFolder = "Assets/VolumeProfiles/Weather";
    private string unifiedProfilePath = "Assets/VolumeProfiles/Weather/Weather_Unified.asset";
    
    [MenuItem("Tools/Weather System/Generate Volume Profiles")]
    static void ShowWindow()
    {
        var window = GetWindow<VolumeProfileGenerator>("Volume Profile Generator");
        window.Show();
    }
    
    void OnGUI()
    {
        EditorGUILayout.LabelField("Weather Volume Profile Generator", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        EditorGUILayout.HelpBox("This will create HDRP Volume Profiles for each weather type with recommended settings.", MessageType.Info);
        
        EditorGUILayout.Space();
        
        outputFolder = EditorGUILayout.TextField("Output Folder:", outputFolder);
        unifiedProfilePath = EditorGUILayout.TextField("Unified Profile Path:", unifiedProfilePath);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Unified Workflow", EditorStyles.boldLabel);
        if (GUILayout.Button("Create/Update Unified Weather Profile", GUILayout.Height(30)))
        {
            GenerateUnifiedWeatherProfile();
        }
        if (GUILayout.Button("Delete Legacy Weather_* Profiles", GUILayout.Height(24)))
        {
            DeleteLegacyWeatherProfiles();
        }
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("Generate All Weather Volume Profiles", GUILayout.Height(40)))
        {
            GenerateAllProfiles();
        }

    void GenerateUnifiedWeatherProfile()
    {
        string directory = Path.GetDirectoryName(unifiedProfilePath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(unifiedProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, unifiedProfilePath);
        }

        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = 0f;
        }

        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = Color.white;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 0f;
        }

        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = false;
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.75f, 0.77f, 0.8f);
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 10000f;
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = -10f;
        }

        if (!profile.Has<VisualEnvironment>())
        {
            var visualEnvironment = profile.Add<VisualEnvironment>();
            visualEnvironment.skyType.overrideState = true;
            visualEnvironment.skyType.value = ProceduralDayNightSkySettings.SkyUniqueId;
        }

        if (!profile.Has<ProceduralDayNightSkySettings>())
        {
            profile.Add<ProceduralDayNightSkySettings>();
        }

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = profile;
        EditorGUIUtility.PingObject(profile);
        Debug.Log($"Created/Updated unified weather profile: {unifiedProfilePath}");
    }

    void DeleteLegacyWeatherProfiles()
    {
        if (!Directory.Exists(outputFolder))
        {
            Debug.Log("No weather profile folder found; nothing to delete.");
            return;
        }

        string unifiedFileName = Path.GetFileName(unifiedProfilePath);
        string[] files = Directory.GetFiles(outputFolder, "Weather_*.asset", SearchOption.TopDirectoryOnly);
        int deleted = 0;

        foreach (string absolutePath in files)
        {
            string fileName = Path.GetFileName(absolutePath);
            if (string.Equals(fileName, unifiedFileName, System.StringComparison.OrdinalIgnoreCase))
                continue;

            string relativePath = absolutePath.Replace("\\", "/");
            int assetsIndex = relativePath.IndexOf("Assets/");
            if (assetsIndex >= 0)
            {
                relativePath = relativePath.Substring(assetsIndex);
                if (AssetDatabase.DeleteAsset(relativePath))
                {
                    deleted++;
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Deleted {deleted} legacy weather profiles from {outputFolder}.");
    }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Individual Profiles:", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Clear Weather")) GenerateClearProfile();
        if (GUILayout.Button("Partly Cloudy")) GeneratePartlyCloudyProfile();
        if (GUILayout.Button("Overcast")) GenerateOvercastProfile();
        if (GUILayout.Button("Rain")) GenerateRainProfile();
        if (GUILayout.Button("Heavy Rain")) GenerateHeavyRainProfile();
        if (GUILayout.Button("Thunderstorm")) GenerateThunderstormProfile();
        if (GUILayout.Button("Snow")) GenerateSnowProfile();
        if (GUILayout.Button("Heavy Snow")) GenerateHeavySnowProfile();
        if (GUILayout.Button("Fog")) GenerateFogProfile();
        if (GUILayout.Button("Mist")) GenerateMistProfile();
    }
    
    void GenerateAllProfiles()
    {
        EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Creating weather profiles...", 0f);
        
        try
        {
            GenerateClearProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Clear", 0.1f);
            
            GeneratePartlyCloudyProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Partly Cloudy", 0.2f);
            
            GenerateOvercastProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Overcast", 0.3f);
            
            GenerateRainProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Rain", 0.4f);
            
            GenerateHeavyRainProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Heavy Rain", 0.5f);
            
            GenerateThunderstormProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Thunderstorm", 0.6f);
            
            GenerateSnowProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Snow", 0.7f);
            
            GenerateHeavySnowProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Heavy Snow", 0.8f);
            
            GenerateFogProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Fog", 0.9f);
            
            GenerateMistProfile();
            EditorUtility.DisplayProgressBar("Generating Volume Profiles", "Mist", 1f);
            
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog("Success", 
                "All weather Volume Profiles have been generated!\n\nLocation: " + outputFolder, 
                "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
    
    VolumeProfile CreateBaseProfile(string name)
    {
        // Ensure directory exists
        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
        }
        
        string path = $"{outputFolder}/{name}.asset";
        
        // Check if already exists
        VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("Overwrite?", 
                $"{name} already exists. Overwrite?", "Yes", "No"))
            {
                return existing;
            }
        }
        
        // Create new profile
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        
        return profile;
    }
    
    void GenerateClearProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Clear");
        
        // Add Fog (minimal)
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = false;
        }
        
        // Add Exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = 0f; // Normal exposure
        }
        
        // Add Color Adjustments
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = Color.white; // No tint
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Clear weather profile at {outputFolder}/Weather_Clear.asset");
    }
    
    void GeneratePartlyCloudyProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_PartlyCloudy");
        
        // Light fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = false; // Very light or no fog
        }
        
        // Slightly reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.2f;
        }
        
        // Slight cool tint
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.95f, 0.95f, 1f);
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.1f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Partly Cloudy weather profile");
    }
    
    void GenerateOvercastProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Overcast");
        
        // No fog yet
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = false;
        }
        
        // Reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.5f; // Darker
        }
        
        // Gray/cool tint
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.85f, 0.85f, 0.9f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -10f; // Slightly desaturated
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.3f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Overcast weather profile");
    }
    
    void GenerateRainProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Rain");
        
        // Medium fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.7f, 0.75f, 0.8f); // Cool fog
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 200f; // Medium density
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = -10f;
        }
        
        // Reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.7f;
        }
        
        // Cool, desaturated tint
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.75f, 0.8f, 0.85f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -15f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.4f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Rain weather profile");
    }
    
    void GenerateHeavyRainProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_HeavyRain");
        
        // Heavy fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.6f, 0.65f, 0.7f);
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 100f; // Dense fog
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = -5f;
        }
        
        // Very reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -1.0f; // Quite dark
        }
        
        // Strong cool tint, desaturated
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.65f, 0.7f, 0.75f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -20f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.6f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Heavy Rain weather profile");
    }
    
    void GenerateThunderstormProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Thunderstorm");
        
        // Very heavy fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.4f, 0.45f, 0.5f); // Dark fog
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 80f; // Very dense
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = 0f;
        }
        
        // Dark exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -1.3f; // Very dark
        }
        
        // Dark blue-gray tint, very desaturated
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.5f, 0.55f, 0.6f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -25f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.8f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 10f; // High contrast for drama
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Thunderstorm weather profile");
    }
    
    void GenerateSnowProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Snow");
        
        // Light fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.9f, 0.92f, 0.95f); // White fog
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 300f; // Light fog
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = -20f;
        }
        
        // Slightly reduced exposure (snow is bright)
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.3f;
        }
        
        // Cool white tint
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.9f, 0.92f, 1f); // Cool white
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -5f; // Slightly desaturated
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.1f; // Brighter
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Snow weather profile");
    }
    
    void GenerateHeavySnowProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_HeavySnow");
        
        // Medium-heavy white fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.85f, 0.87f, 0.9f);
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 150f; // Medium-heavy fog
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = -10f;
        }
        
        // Reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.6f;
        }
        
        // Cool tint, desaturated
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.85f, 0.87f, 0.95f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -15f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.2f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Heavy Snow weather profile");
    }
    
    void GenerateFogProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Fog");
        
        // Very heavy fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.75f, 0.77f, 0.8f); // Gray fog
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 50f; // Very dense
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = 0f;
            
            fog.maximumHeight.overrideState = true;
            fog.maximumHeight.value = 100f;
        }
        
        // Reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.8f;
        }
        
        // Gray tint, desaturated
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.8f, 0.82f, 0.85f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -20f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.5f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Fog weather profile");
    }
    
    void GenerateMistProfile()
    {
        VolumeProfile profile = CreateBaseProfile("Weather_Mist");
        
        // Light misty fog
        if (!profile.Has<Fog>())
        {
            var fog = profile.Add<Fog>();
            fog.enabled.overrideState = true;
            fog.enabled.value = true;
            
            fog.albedo.overrideState = true;
            fog.albedo.value = new Color(0.85f, 0.87f, 0.9f); // Light gray
            
            fog.meanFreePath.overrideState = true;
            fog.meanFreePath.value = 400f; // Light mist
            
            fog.baseHeight.overrideState = true;
            fog.baseHeight.value = -30f;
        }
        
        // Slightly reduced exposure
        if (!profile.Has<Exposure>())
        {
            var exposure = profile.Add<Exposure>();
            exposure.mode.overrideState = true;
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.overrideState = true;
            exposure.fixedExposure.value = -0.4f;
        }
        
        // Soft tint
        if (!profile.Has<ColorAdjustments>())
        {
            var colorAdj = profile.Add<ColorAdjustments>();
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = new Color(0.9f, 0.92f, 0.95f);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -8f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = -0.2f;
        }
        
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"Created Mist weather profile");
    }
}
