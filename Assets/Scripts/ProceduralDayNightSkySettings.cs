using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Custom HDRP Sky Settings for procedural day/night sky.
/// This integrates with HDRP's Volume system and appears in Volume Profile inspector.
/// </summary>
[VolumeComponentMenu("Sky/Procedural Day Night Sky")]
[SkyUniqueID(SkyUniqueId)]
public class ProceduralDayNightSkySettings : SkySettings
{
    public const int SkyUniqueId = 123456;

    [Header("Sun Settings")]
    public ColorParameter sunColor = new ColorParameter(new Color(1f, 0.95f, 0.8f));
    public ClampedFloatParameter sunSize = new ClampedFloatParameter(0.04f, 0.01f, 0.5f);
    public ClampedFloatParameter sunIntensity = new ClampedFloatParameter(1.5f, 0f, 5f);
    public ClampedFloatParameter sunGlowSize = new ClampedFloatParameter(0.5f, 0.1f, 2f);
    public ClampedFloatParameter sunGlowIntensity = new ClampedFloatParameter(2f, 0f, 5f);

    [Header("Moon Settings")]
    public ColorParameter moonColor = new ColorParameter(new Color(0.8f, 0.85f, 1f));
    public ClampedFloatParameter moonSize = new ClampedFloatParameter(0.03f, 0.01f, 0.5f);
    public ClampedFloatParameter moonIntensity = new ClampedFloatParameter(1f, 0f, 3f);
    public ClampedFloatParameter moonGlow = new ClampedFloatParameter(0.3f, 0f, 1f);

    [Header("Sky Gradient")]
    public ColorParameter dayTopColor = new ColorParameter(new Color(0.4f, 0.7f, 1f));
    public ColorParameter dayBottomColor = new ColorParameter(new Color(0.7f, 0.85f, 1f));
    public ColorParameter nightTopColor = new ColorParameter(new Color(0.02f, 0.02f, 0.05f));
    public ColorParameter nightBottomColor = new ColorParameter(new Color(0.05f, 0.05f, 0.1f));
    public ColorParameter horizonColor = new ColorParameter(new Color(1f, 0.6f, 0.4f));
    public ClampedFloatParameter horizonBlend = new ClampedFloatParameter(0.3f, 0f, 1f);
    public ClampedFloatParameter skyIntensity = new ClampedFloatParameter(1f, 0f, 2f);

    [Header("Stars")]
    public ClampedFloatParameter starDensity = new ClampedFloatParameter(1000f, 100f, 5000f);
    public ClampedFloatParameter starSize = new ClampedFloatParameter(0.003f, 0.001f, 0.01f);
    public ClampedFloatParameter starBrightness = new ClampedFloatParameter(2f, 0f, 5f);
    public ClampedFloatParameter starTwinkleSpeed = new ClampedFloatParameter(1f, 0f, 5f);
    public ClampedFloatParameter starColorVariation = new ClampedFloatParameter(0.5f, 0f, 1f);
    public ClampedFloatParameter starFadeStart = new ClampedFloatParameter(0.3f, 0f, 1f);
    public ClampedFloatParameter starFadeEnd = new ClampedFloatParameter(0.6f, 0f, 1f);

    [Header("Milky Way")]
    public ClampedFloatParameter milkyWayIntensity = new ClampedFloatParameter(1.5f, 0f, 3f);
    public ColorParameter milkyWayColor = new ColorParameter(new Color(0.5f, 0.6f, 0.8f));
    public ClampedFloatParameter milkyWayDensity = new ClampedFloatParameter(0.8f, 0.1f, 2f);
    public ClampedFloatParameter milkyWayRotation = new ClampedFloatParameter(45f, 0f, 360f);
    public ClampedFloatParameter milkyWayWidth = new ClampedFloatParameter(0.6f, 0.1f, 2f);

    [Header("Celestial Positions")]
    public Vector3Parameter sunDirection = new Vector3Parameter(new Vector3(0f, 0.5f, 0.5f));
    public Vector3Parameter moonDirection = new Vector3Parameter(new Vector3(0f, -0.5f, -0.5f));

    [Header("Atmosphere")]
    public ClampedFloatParameter atmosphereThickness = new ClampedFloatParameter(1f, 0f, 5f);

    /// <summary>
    /// Returns the hash code for this sky instance.
    /// Called by HDRP to determine if sky needs re-rendering.
    /// </summary>
    public override int GetHashCode()
    {
        int hash = base.GetHashCode();

        unchecked
        {
            // Sun parameters
            hash = hash * 23 + sunColor.GetHashCode();
            hash = hash * 23 + sunSize.GetHashCode();
            hash = hash * 23 + sunIntensity.GetHashCode();
            hash = hash * 23 + sunGlowSize.GetHashCode();
            hash = hash * 23 + sunGlowIntensity.GetHashCode();

            // Moon parameters
            hash = hash * 23 + moonColor.GetHashCode();
            hash = hash * 23 + moonSize.GetHashCode();
            hash = hash * 23 + moonIntensity.GetHashCode();
            hash = hash * 23 + moonGlow.GetHashCode();

            // Sky colors
            hash = hash * 23 + dayTopColor.GetHashCode();
            hash = hash * 23 + dayBottomColor.GetHashCode();
            hash = hash * 23 + nightTopColor.GetHashCode();
            hash = hash * 23 + nightBottomColor.GetHashCode();
            hash = hash * 23 + horizonColor.GetHashCode();
            hash = hash * 23 + horizonBlend.GetHashCode();
            hash = hash * 23 + skyIntensity.GetHashCode();

            // Stars
            hash = hash * 23 + starDensity.GetHashCode();
            hash = hash * 23 + starBrightness.GetHashCode();

            // Milky Way
            hash = hash * 23 + milkyWayIntensity.GetHashCode();

            // Celestial positions
            hash = hash * 23 + sunDirection.GetHashCode();
            hash = hash * 23 + moonDirection.GetHashCode();

            // Atmosphere
            hash = hash * 23 + atmosphereThickness.GetHashCode();
        }

        return hash;
    }

    /// <summary>
    /// Returns the type of renderer to use for this sky.
    /// HDRP uses this to instantiate the correct renderer.
    /// </summary>
    public override Type GetSkyRendererType()
    {
        return typeof(ProceduralDayNightSkyRenderer);
    }
}
