# Automatic Shader Loading Fix

## Problem Solved
Previously, the "Hidden/HDRP/Sky/ProceduralSkybox" shader couldn't be assigned to materials through the Unity Inspector because "Hidden/" shaders are intentionally hidden from the shader dropdown menu. This caused the Visual Environment override to be removed when entering Play mode.

## Solution
Modified the `ProceduralDayNightSkyRenderer` to **automatically load the shader** at runtime using `Shader.Find()` and create the material dynamically. You no longer need to manually assign any material!

## What Changed

### 1. ProceduralDayNightSkyRenderer.cs
- **Build()**: Now automatically finds the shader "Hidden/HDRP/Sky/ProceduralSkybox" and creates a runtime material
- **Cleanup()**: Properly destroys the runtime material when the renderer is destroyed
- **Update()**: No longer requires a pre-assigned material from the Volume Profile

### 2. ProceduralDayNightSkySettings.cs
- **Removed**: `skyboxMaterial` parameter - no longer needed!
- The Volume Profile now only contains the sky parameters (sun, moon, stars, etc.)

### 3. Other Files Updated
- `DayNightCycleController.cs`: Removed material assignment logic
- `HDRPSkyDiagnostic.cs`: Removed material checking

## How to Use (Updated Steps)

1. **Volume Setup**:
   - Create a Global Volume (if you don't have one)
   - In the Volume Profile, Add Override → Visual Environment
   - Set Sky Type to "Procedural Day Night Sky"
   - Set Fog Type to "Volumetric Fog" (optional)

2. **Sky Settings**:
   - Add Override → Sky → Procedural Day Night Sky
   - Adjust sun, moon, stars, and other parameters as desired
   - **NO material assignment needed!** The shader loads automatically.

3. **Day/Night Cycle** (Optional):
   - Add `DayNightCycleController` component to a GameObject
   - Assign the Volume to the "Sky Volume" field
   - Configure time settings and enable cycle

4. **Test**:
   - Press Play
   - The Visual Environment should **stay active** (no longer auto-removed)
   - Your procedural sky should render correctly!

## Technical Details

### How It Works
When HDRP initializes the sky renderer:
1. Calls `Build()` on `ProceduralDayNightSkyRenderer`
2. Renderer uses `Shader.Find("Hidden/HDRP/Sky/ProceduralSkybox")` to locate the shader
3. Creates a new Material instance with that shader
4. Material is used for all subsequent sky rendering
5. On cleanup, the material is properly destroyed

### Error Messages to Watch For
- **"Failed to find shader 'Hidden/HDRP/Sky/ProceduralSkybox'"**: The shader failed to compile or has compilation errors
- **"Sky material is null! Build() may have failed"**: Check Console for shader compilation errors

## Advantages of This Approach
✅ No manual material assignment needed
✅ Shader automatically reloads when recompiled
✅ Cleaner Volume Profile (fewer fields to configure)
✅ Matches HDRP's built-in sky renderers (GradientSky, HDRISky, etc.)
✅ No "Hidden/" shader dropdown issues

## Files Modified
- `Assets/Scripts/ProceduralDayNightSkyRenderer.cs`
- `Assets/Scripts/ProceduralDayNightSkySettings.cs`
- `Assets/Scripts/DayNightCycleController.cs`
- `Assets/Scripts/Editor/HDRPSkyDiagnostic.cs`

## Next Steps
1. Enter Play mode
2. Verify Visual Environment override **stays active**
3. Verify the sky renders with gradients, sun, moon, and stars
4. Test day/night cycle transitions

If the Visual Environment is still being removed, check the Console for shader compilation errors!
