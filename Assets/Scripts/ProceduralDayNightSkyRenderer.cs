using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Custom HDRP Sky Renderer for procedural day/night sky.
/// This is called by HDRP every frame to render the sky using your ProceduralSkybox shader.
/// </summary>
public class ProceduralDayNightSkyRenderer : SkyRenderer
{
    private Material skyMaterial; // Cached material instance
    private MaterialPropertyBlock propertyBlock;
    private static readonly int SunColorID = Shader.PropertyToID("_SunColor");
    private static readonly int SunSizeID = Shader.PropertyToID("_SunSize");
    private static readonly int SunIntensityID = Shader.PropertyToID("_SunIntensity");
    private static readonly int SunGlowSizeID = Shader.PropertyToID("_SunGlowSize");
    private static readonly int SunGlowIntensityID = Shader.PropertyToID("_SunGlowIntensity");
    private static readonly int MoonColorID = Shader.PropertyToID("_MoonColor");
    private static readonly int MoonSizeID = Shader.PropertyToID("_MoonSize");
    private static readonly int MoonIntensityID = Shader.PropertyToID("_MoonIntensity");
    private static readonly int MoonGlowID = Shader.PropertyToID("_MoonGlow");
    private static readonly int DayTopColorID = Shader.PropertyToID("_DayTopColor");
    private static readonly int DayBottomColorID = Shader.PropertyToID("_DayBottomColor");
    private static readonly int NightTopColorID = Shader.PropertyToID("_NightTopColor");
    private static readonly int NightBottomColorID = Shader.PropertyToID("_NightBottomColor");
    private static readonly int HorizonColorID = Shader.PropertyToID("_HorizonColor");
    private static readonly int HorizonBlendID = Shader.PropertyToID("_HorizonBlend");
    private static readonly int SkyIntensityID = Shader.PropertyToID("_SkyIntensity");
    private static readonly int StarDensityID = Shader.PropertyToID("_StarDensity");
    private static readonly int StarSizeID = Shader.PropertyToID("_StarSize");
    private static readonly int StarBrightnessID = Shader.PropertyToID("_StarBrightness");
    private static readonly int StarTwinkleSpeedID = Shader.PropertyToID("_StarTwinkleSpeed");
    private static readonly int StarColorVariationID = Shader.PropertyToID("_StarColorVariation");
    private static readonly int StarFadeStartID = Shader.PropertyToID("_StarFadeStart");
    private static readonly int StarFadeEndID = Shader.PropertyToID("_StarFadeEnd");
    private static readonly int MilkyWayIntensityID = Shader.PropertyToID("_MilkyWayIntensity");
    private static readonly int MilkyWayColorID = Shader.PropertyToID("_MilkyWayColor");
    private static readonly int MilkyWayDensityID = Shader.PropertyToID("_MilkyWayDensity");
    private static readonly int MilkyWayRotationID = Shader.PropertyToID("_MilkyWayRotation");
    private static readonly int MilkyWayWidthID = Shader.PropertyToID("_MilkyWayWidth");
    private static readonly int SunDirectionID = Shader.PropertyToID("_SunDirection");
    private static readonly int MoonDirectionID = Shader.PropertyToID("_MoonDirection");
    private static readonly int AtmosphereThicknessID = Shader.PropertyToID("_AtmosphereThickness");

    /// <summary>
    /// Called by HDRP to set up the renderer.
    /// </summary>
    public override void Build()
    {
        // Create material property block for efficient updates
        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        // Load the shader and create the material if not already created
        if (skyMaterial == null)
        {
            Shader shader = Shader.Find("Hidden/HDRP/Sky/ProceduralSkybox");
            if (shader == null)
            {
                Debug.LogError("[ProceduralDayNightSkyRenderer] Failed to find shader 'Hidden/HDRP/Sky/ProceduralSkybox'! Make sure the shader compiles without errors.");
                return;
            }

            skyMaterial = new Material(shader);
            skyMaterial.name = "ProceduralSky Material (Runtime)";
            Debug.Log("[ProceduralDayNightSkyRenderer] Created sky material from shader: " + shader.name);
        }
    }

    /// <summary>
    /// Called by HDRP to clean up resources.
    /// </summary>
    public override void Cleanup()
    {
        // Clean up the runtime material
        if (skyMaterial != null)
        {
            CoreUtils.Destroy(skyMaterial);
            skyMaterial = null;
        }
    }

    /// <summary>
    /// Called by HDRP every frame to set up rendering parameters.
    /// </summary>
    protected override bool Update(BuiltinSkyParameters builtinParams)
    {
        // Get our custom sky settings from the Volume
        var settings = builtinParams.skySettings as ProceduralDayNightSkySettings;
        if (settings == null)
        {
            Debug.LogWarning("[ProceduralDayNightSkyRenderer] Sky settings are null!");
            return false;
        }

        // Ensure material exists
        if (skyMaterial == null)
        {
            Debug.LogWarning("[ProceduralDayNightSkyRenderer] Sky material is null! Build() may have failed.");
            return false;
        }

        // Update all material properties from Volume settings
        propertyBlock.Clear();

        // Sun
        propertyBlock.SetColor(SunColorID, settings.sunColor.value);
        propertyBlock.SetFloat(SunSizeID, settings.sunSize.value);
        propertyBlock.SetFloat(SunIntensityID, settings.sunIntensity.value);
        propertyBlock.SetFloat(SunGlowSizeID, settings.sunGlowSize.value);
        propertyBlock.SetFloat(SunGlowIntensityID, settings.sunGlowIntensity.value);

        // Moon
        propertyBlock.SetColor(MoonColorID, settings.moonColor.value);
        propertyBlock.SetFloat(MoonSizeID, settings.moonSize.value);
        propertyBlock.SetFloat(MoonIntensityID, settings.moonIntensity.value);
        propertyBlock.SetFloat(MoonGlowID, settings.moonGlow.value);

        // Sky gradient
        propertyBlock.SetColor(DayTopColorID, settings.dayTopColor.value);
        propertyBlock.SetColor(DayBottomColorID, settings.dayBottomColor.value);
        propertyBlock.SetColor(NightTopColorID, settings.nightTopColor.value);
        propertyBlock.SetColor(NightBottomColorID, settings.nightBottomColor.value);
        propertyBlock.SetColor(HorizonColorID, settings.horizonColor.value);
        propertyBlock.SetFloat(HorizonBlendID, settings.horizonBlend.value);
        propertyBlock.SetFloat(SkyIntensityID, settings.skyIntensity.value);

        // Stars
        propertyBlock.SetFloat(StarDensityID, settings.starDensity.value);
        propertyBlock.SetFloat(StarSizeID, settings.starSize.value);
        propertyBlock.SetFloat(StarBrightnessID, settings.starBrightness.value);
        propertyBlock.SetFloat(StarTwinkleSpeedID, settings.starTwinkleSpeed.value);
        propertyBlock.SetFloat(StarColorVariationID, settings.starColorVariation.value);
        propertyBlock.SetFloat(StarFadeStartID, settings.starFadeStart.value);
        propertyBlock.SetFloat(StarFadeEndID, settings.starFadeEnd.value);

        // Milky Way
        propertyBlock.SetFloat(MilkyWayIntensityID, settings.milkyWayIntensity.value);
        propertyBlock.SetColor(MilkyWayColorID, settings.milkyWayColor.value);
        propertyBlock.SetFloat(MilkyWayDensityID, settings.milkyWayDensity.value);
        propertyBlock.SetFloat(MilkyWayRotationID, settings.milkyWayRotation.value);
        propertyBlock.SetFloat(MilkyWayWidthID, settings.milkyWayWidth.value);

        // Celestial positions
        propertyBlock.SetVector(SunDirectionID, settings.sunDirection.value);
        propertyBlock.SetVector(MoonDirectionID, settings.moonDirection.value);

        // Atmosphere
        propertyBlock.SetFloat(AtmosphereThicknessID, settings.atmosphereThickness.value);

        return true;
    }

    /// <summary>
    /// Called by HDRP to actually render the sky.
    /// This is where your ProceduralSkybox shader gets drawn.
    /// </summary>
    public override void RenderSky(BuiltinSkyParameters builtinParams, bool renderForCubemap, bool renderSunDisk)
    {
        if (skyMaterial == null)
        {
            Debug.LogWarning("[ProceduralDayNightSkyRenderer] Skybox material is null! Cannot render.");
            return;
        }

        var cmd = builtinParams.commandBuffer;

        // Pass 0 = baking, Pass 1 = runtime render
        int passIndex = renderForCubemap ? 0 : 1;

        // HDRP expects us to render the sky with proper depth and stencil state
        // The material PropertyBlock contains all our updated parameters
        CoreUtils.DrawFullScreen(cmd, skyMaterial, propertyBlock, passIndex);
    }
}
