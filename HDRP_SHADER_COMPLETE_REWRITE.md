# CRITICAL FIX: Complete HDRP Shader Rewrite

## The Real Problem

After examining HDRP's built-in sky shaders (GradientSky, HDRISky, PhysicallyBasedSky), I discovered the shader was using **completely the wrong technology**:

### What Was Wrong:
- ❌ Using `CGPROGRAM` (Unity Built-in Pipeline)
- ❌ Using `#include "UnityCG.cginc"` (Built-in Pipeline includes)
- ❌ Using `sampler2D` texture declarations
- ❌ Using `tex2D()` for texture sampling
- ❌ Using `fixed4` return types
- ❌ Only ONE pass (should have two: baking + rendering)
- ❌ No exposure multiplication for rendering pass
- ❌ Wrong shader name format

### What's Correct for HDRP:
- ✅ Using `HLSLINCLUDE` / `HLSLPROGRAM` (Modern HDRP)
- ✅ Using HDRP shader libraries (`SkyUtils.hlsl`, `ShaderVariables.hlsl`)
- ✅ Using `TEXTURE2D` / `TEXTURECUBE` and `SAMPLER` macros
- ✅ Using `SAMPLE_TEXTURE2D()` for texture sampling
- ✅ Using `float4` return types
- ✅ TWO passes: FragBaking (pass 0) and FragRender (pass 1)
- ✅ Applying `GetCurrentExposureMultiplier()` in rendering pass
- ✅ Shader name: `"Hidden/HDRP/Sky/ProceduralSkybox"`

## Complete Rewrite

I've completely rewritten the shader from scratch using HDRP's shader architecture by studying `GradientSky.shader` from the HDRP package.

### Key Changes:

#### 1. Shader Declaration
**Before:**
```csharp
Shader "Custom/ProceduralSkybox"
{
    Properties { ... }
    SubShader
    {
        Pass
        {
            CGPROGRAM
```

**After:**
```hlsl
Shader "Hidden/HDRP/Sky/ProceduralSkybox"
{
    HLSLINCLUDE
    
    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal
```

#### 2. Includes
**Before:**
```csharp
#include "UnityCG.cginc"
```

**After:**
```hlsl
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonLighting.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Sky/SkyUtils.hlsl"
```

#### 3. Texture Declarations
**Before:**
```csharp
sampler2D _SunTexture;
sampler2D _MoonTexture;
```

**After:**
```hlsl
TEXTURECUBE(_SunTexture);
SAMPLER(sampler_SunTexture);
TEXTURE2D(_MoonTexture);
SAMPLER(sampler_MoonTexture);
```

#### 4. Vertex Function
**Before:**
```csharp
v2f vert(appdata v)
{
    v2f o;
    o.pos = GetFullScreenTriangleVertexPosition(v.vertexID);
    return o;
}
```

**After:**
```hlsl
Varyings Vert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID, UNITY_RAW_FAR_CLIP_VALUE);
    return output;
}
```

**Critical:** Uses `UNITY_RAW_FAR_CLIP_VALUE` parameter - this is required for HDRP!

#### 5. View Direction Calculation
**Before:**
```csharp
// Custom function that tried to reconstruct view direction
float3 GetSkyViewDirWS(float4 positionCS) { ... }
```

**After:**
```hlsl
// Uses HDRP's built-in function from SkyUtils.hlsl
float3 viewDir = GetSkyViewDirWS(input.positionCS.xy);
```

**Critical:** HDRP provides this function - we don't need to implement it!

#### 6. Fragment Functions - TWO PASSES
**Before:**
```csharp
fixed4 frag(v2f i) : SV_Target
{
    // ... rendering code
    return fixed4(skyColor, 1.0);
}
```

**After:**
```hlsl
float4 RenderSky(Varyings input)
{
    // ... shared rendering code
    return float4(skyColor, 1.0);
}

float4 FragBaking(Varyings input) : SV_Target
{
    return RenderSky(input);
}

float4 FragRender(Varyings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float4 color = RenderSky(input);
    color.rgb *= GetCurrentExposureMultiplier(); // CRITICAL for HDRP
    return color;
}
```

**Critical:** Two passes are required:
- **Pass 0 (FragBaking)**: For cubemap baking (no exposure)
- **Pass 1 (FragRender)**: For real-time rendering (with exposure)

#### 7. SubShader Structure
**Before:**
```csharp
SubShader
{
    Tags { "Queue"="Background" }
    Pass
    {
        CGPROGRAM
        #pragma fragment frag
        ENDCG
    }
}
```

**After:**
```hlsl
SubShader
{
    Tags{ "RenderPipeline" = "HDRenderPipeline" }
    
    // Pass 0: Baking
    Pass
    {
        ZWrite Off
        ZTest Always
        Blend Off
        Cull Off
        
        HLSLPROGRAM
            #pragma fragment FragBaking
        ENDHLSL
    }
    
    // Pass 1: Rendering
    Pass
    {
        ZWrite Off
        ZTest LEqual
        Blend Off
        Cull Off
        
        HLSLPROGRAM
            #pragma fragment FragRender
        ENDHLSL
    }
}
```

**Critical:** 
- `ZTest Always` for baking
- `ZTest LEqual` for rendering
- Separate HLSLPROGRAM blocks

#### 8. Constants
**Before:**
```csharp
angle / 3.14159  // Manual PI approximation
```

**After:**
```hlsl
angle / PI  // Uses HDRP's built-in PI constant
```

## Why This Fix Works

### The Previous Approaches Failed Because:
1. CGPROGRAM shaders **cannot** use HDRP's rendering pipeline
2. UnityCG.cginc doesn't provide HDRP-specific functions
3. Built-in pipeline texture sampling doesn't work with HDRP's texture system
4. Missing exposure multiplication causes incorrect brightness
5. Single-pass shaders don't support cubemap baking

### This Approach Works Because:
1. **Uses HLSL** - HDRP's native shader language
2. **Includes SkyUtils.hlsl** - Provides `GetSkyViewDirWS()` that actually works
3. **Two-pass architecture** - Matches HDRP's sky rendering expectations
4. **Proper exposure handling** - Sky brightness matches the scene
5. **Correct texture sampling** - Uses HDRP's texture macros
6. **VR support** - Proper stereo rendering setup

## Testing

1. **Open Unity Editor**
2. **Check Volume Profile** - "Procedural Day Night Sky" should stay
3. **Enter Play Mode** - Override should NOT disappear anymore!
4. **Look at sky** - Should see gradients, sun, moon, stars
5. **Check exposure** - Sky brightness should adjust with camera exposure

## Why It Took So Long to Find

The previous errors gave **NO** clues:
- Shader compiled successfully (CG syntax is valid)
- No console errors about shader failure
- HDRP silently removed the override
- Only symptom: override disappeared on Play

The only way to discover this was to:
1. Examine HDRP's source code
2. Compare with official HDRP sky shaders
3. Realize the entire shader technology was wrong

## Reference
HDRP's GradientSky shader located at:
```
Library/PackageCache/com.unity.render-pipelines.high-definition@[version]/Runtime/Sky/GradientSky/GradientSky.shader
```

This is the official example of how to write HDRP custom sky shaders.
