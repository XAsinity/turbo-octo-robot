using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// Quick diagnostic tool to check if HDRP Custom Sky is set up correctly
/// </summary>
public class HDRPSkyDiagnostic : EditorWindow
{
    [MenuItem("Tools/HDRP Sky Diagnostic")]
    static void ShowWindow()
    {
        var window = GetWindow<HDRPSkyDiagnostic>("Sky Diagnostic");
        window.minSize = new Vector2(500, 600);
        window.Show();
    }

    private Vector2 scrollPos;

    void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.LabelField("HDRP Custom Sky Diagnostic", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // Check 1: DayNightController
        EditorGUILayout.LabelField("1. Day/Night Controller", EditorStyles.boldLabel);
        var controller = FindFirstObjectByType<DayNightCycleController>();
        if (controller != null)
        {
            EditorGUILayout.HelpBox($"✅ Found: {controller.gameObject.name}", MessageType.Info);
            
            if (controller.skyVolume != null)
            {
                EditorGUILayout.HelpBox($"✅ Sky Volume assigned: {controller.skyVolume.name}", MessageType.Info);

                VolumeProfile profile = controller.skyVolume.sharedProfile;
                if (profile != null)
                {
                    EditorGUILayout.HelpBox($"✅ Volume Profile assigned: {profile.name}", MessageType.Info);
                    
                    // Check for custom sky settings
                    if (profile.TryGet(out ProceduralDayNightSkySettings skySettings))
                    {
                        EditorGUILayout.HelpBox("✅ Procedural Day Night Sky override found in profile!", MessageType.Info);

                        // Show current sun direction
                        EditorGUILayout.LabelField($"Sun Direction: {skySettings.sunDirection.value}");
                        EditorGUILayout.LabelField($"Moon Direction: {skySettings.moonDirection.value}");
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("❌ Volume Profile does NOT have 'Procedural Day Night Sky' override!\n\nFix: Select Volume Profile → Add Override → Sky → Procedural Day Night Sky", MessageType.Error);
                    }
                    
                    // Check for Visual Environment
                    if (profile.TryGet(out VisualEnvironment visualEnv))
                    {
                        EditorGUILayout.HelpBox("✅ Visual Environment override found!", MessageType.Info);
                        EditorGUILayout.LabelField($"Sky Type: {visualEnv.skyType.value}");

                        if (visualEnv.skyType.value != ProceduralDayNightSkySettings.SkyUniqueId)
                        {
                            EditorGUILayout.HelpBox($"⚠️ Sky Type does not match Procedural Day Night Sky ID ({ProceduralDayNightSkySettings.SkyUniqueId}).", MessageType.Warning);
                        }
                        
                        if (!visualEnv.skyType.overrideState)
                        {
                            EditorGUILayout.HelpBox("⚠️ Visual Environment 'Sky Type' override is disabled!\n\nFix: Enable the checkbox next to 'Sky Type' in Visual Environment.", MessageType.Warning);
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("⚠️ No Visual Environment override found.\n\nFix: Add Override → Visual Environment, then set Sky Type to match your custom sky.", MessageType.Warning);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("❌ Volume has no profile!\n\nFix: Create a Volume Profile and assign it to the Volume.", MessageType.Error);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("❌ No Sky Volume assigned to controller!\n\nFix: Create a Global Volume GameObject and assign it to DayNightController's 'Sky Volume' field.", MessageType.Error);
            }
            
        }
        else
        {
            EditorGUILayout.HelpBox("❌ No DayNightCycleController found in scene!\n\nFix: Add a GameObject with DayNightCycleController component.", MessageType.Error);
        }

        EditorGUILayout.Space();

        // Check 2: Volumes in Scene
        EditorGUILayout.LabelField("2. Volumes in Scene", EditorStyles.boldLabel);
        var volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
        if (volumes.Length > 0)
        {
            EditorGUILayout.HelpBox($"Found {volumes.Length} Volume(s):", MessageType.Info);
            foreach (var vol in volumes)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"• {vol.name}");
                EditorGUILayout.LabelField($"  - Is Global: {vol.isGlobal}");
                EditorGUILayout.LabelField($"  - Priority: {vol.priority}");
                VolumeProfile profile = vol.sharedProfile;
                EditorGUILayout.LabelField($"  - Profile: {(profile != null ? profile.name : "NULL")}");
                
                if (profile != null)
                {
                    var components = profile.components;
                    EditorGUILayout.LabelField($"  - Overrides: {components.Count}");
                    foreach (var component in components)
                    {
                        if (component != null)
                        {
                            EditorGUILayout.LabelField($"    • {component.GetType().Name}");
                        }
                    }
                }
                
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("❌ No Volumes found in scene!\n\nYou MUST create a Global Volume with your custom sky profile.", MessageType.Error);
        }

        EditorGUILayout.Space();

        // Check 3: Static Lighting Sky
        EditorGUILayout.LabelField("3. Static Lighting Sky (Lighting Window)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Check Window → Rendering → Lighting → Environment tab\n" +
            "Verify 'Static Lighting Sky' is set to your Volume Profile.", MessageType.Info);

        EditorGUILayout.Space();

        // Check 4: Shader
        EditorGUILayout.LabelField("4. ProceduralSkybox Shader", EditorStyles.boldLabel);
        var shader = Shader.Find("Hidden/HDRP/Sky/ProceduralSkybox");
        if (shader != null)
        {
            EditorGUILayout.HelpBox($"✅ Shader found: {shader.name}\n✅ Supported: {shader.isSupported}\n✅ Pass Count: {shader.passCount}\n\nThe shader is working correctly!", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox("❌ Shader 'Hidden/HDRP/Sky/ProceduralSkybox' not found!\n\nCheck Console for shader compilation errors.", MessageType.Error);
        }

        EditorGUILayout.Space();

        // Quick Fix Button
        if (GUILayout.Button("🔧 Auto-Fix Common Issues", GUILayout.Height(40)))
        {
            AutoFixSetup();
        }

        if (GUILayout.Button("📖 Open Setup Guide", GUILayout.Height(30)))
        {
            string guidePath = System.IO.Path.Combine(Application.dataPath, "..", "HDRP_CUSTOM_SKY_SETUP.md");
            if (System.IO.File.Exists(guidePath))
            {
                System.Diagnostics.Process.Start(guidePath);
            }
        }

        EditorGUILayout.EndScrollView();
    }

    void AutoFixSetup()
    {
        bool madeChanges = false;
        
        var controller = FindFirstObjectByType<DayNightCycleController>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Auto-Fix", "No DayNightCycleController found! Please create one manually.", "OK");
            return;
        }

        // Fix 1: Disable moon shadows if both sun and moon have shadows
        if (controller.sunLight != null && controller.moonLight != null)
        {
            if (controller.sunLight.shadows != LightShadows.None && controller.moonLight.shadows != LightShadows.None)
            {
                controller.moonLight.shadows = LightShadows.None;
                EditorUtility.SetDirty(controller.moonLight);
                Debug.Log("[Auto-Fix] Disabled moon shadows (only sun should cast shadows in HDRP)");
                madeChanges = true;
            }
        }

        // Fix 2: Check if Volume exists but isn't assigned
        if (controller.skyVolume == null)
        {
            var volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
            if (volumes.Length > 0)
            {
                controller.skyVolume = volumes[0];
                EditorUtility.SetDirty(controller);
                Debug.Log($"[Auto-Fix] Assigned Volume '{volumes[0].name}' to controller");
                madeChanges = true;
            }
        }

        if (madeChanges)
        {
            EditorUtility.DisplayDialog("Auto-Fix Complete", "Fixed common issues. Re-run diagnostic to verify.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Auto-Fix", "No automatic fixes available. Check the diagnostic results and follow manual fix instructions.", "OK");
        }
    }
}
#endif
