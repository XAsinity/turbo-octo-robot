# HDRP Sky Shader Fix Explanation

## Problem
The `ProceduralSkybox.shader` was originally written for Unity's Built-in Render Pipeline, which uses a different rendering approach than HDRP for skyboxes.

### Built-in Pipeline Skybox Rendering
- Uses a cube mesh with UVs that directly provide 3D view directions
- Vertex shader receives `float3 uv : TEXCOORD0` which IS the view direction
- Simple to use: just normalize and use

### HDRP Sky Rendering
- Uses `CoreUtils.DrawFullScreen()` to render a full-screen triangle
- Vertex shader receives vertex ID only
- View direction must be **reconstructed** from screen position
- Requires using camera inverse projection and view matrices

## Solution

### 1. Changed Vertex Input
**Before:**
```csharp
struct appdata
{
    float4 vertex : POSITION;
};
```

**After:**
```csharp
struct appdata
{
    uint vertexID : SV_VertexID;
    UNITY_VERTEX_INPUT_INSTANCE_ID  // For VR support
};
```

### 2. Added Full-Screen Triangle Generator
```csharp
float4 GetFullScreenTriangleVertexPosition(uint vertexID)
{
    // Generate a full-screen triangle covering the entire screen
    // vertexID: 0 => (-1, -1), 1 => (3, -1), 2 => (-1, 3)
    float2 uv = float2((vertexID << 1) & 2, vertexID & 2);
    return float4(uv * 2.0 - 1.0, 0.0, 1.0);
}
```

This generates three vertices that form a triangle covering the entire screen:
- Vertex 0: bottom-left (-1, -1)
- Vertex 1: far right (3, -1) - extends beyond screen
- Vertex 2: far top (-1, 3) - extends beyond screen

The triangle is deliberately oversized so it covers all pixels even after clipping.

### 3. Added View Direction Reconstruction
```csharp
float3 GetSkyViewDirWS(float4 positionCS)
{
    // Convert clip space position to UV coordinates
    float2 uv = positionCS.xy / _ScreenParams.xy;
    
    // Create view ray in clip space (z=1 for far plane)
    float4 viewRay = float4(uv * 2.0 - 1.0, 1.0, 1.0);
    
    // Invert the perspective projection to get view space position
    float4 viewPosHomogeneous = mul(unity_CameraInvProjection, viewRay);
    float3 viewDir = viewPosHomogeneous.xyz / viewPosHomogeneous.w;
    
    // Transform from view space to world space
    float3 worldDir = mul((float3x3)unity_CameraToWorld, viewDir);
    
    return normalize(worldDir);
}
```

This reconstructs the world-space view direction by:
1. Converting screen position to UV (0-1 range)
2. Converting UV to clip space (-1 to 1 range)
3. Using `unity_CameraInvProjection` to go from clip space to view space
4. Using `unity_CameraToWorld` to go from view space to world space
5. Normalizing the result

### 4. Updated Vertex Shader
**Before:**
```csharp
v2f vert(appdata v)
{
    v2f o;
    o.pos = float4(v.vertex.xy, 1.0, 1.0);
    o.viewDir = normalize(v.vertex.xyz); // WRONG - doesn't work in HDRP
    return o;
}
```

**After:**
```csharp
v2f vert(appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    
    // Generate full-screen triangle position
    o.pos = GetFullScreenTriangleVertexPosition(v.vertexID);
    
    return o;
}
```

### 5. Updated Fragment Shader
**Before:**
```csharp
fixed4 frag(v2f i) : SV_Target
{
    float3 viewDir = normalize(i.viewDir); // Received from vertex shader
    // ... rest of shader
}
```

**After:**
```csharp
fixed4 frag(v2f i) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    
    // Calculate view direction from screen position
    float3 viewDir = GetSkyViewDirWS(i.pos);
    // ... rest of shader
}
```

## Why This Matters

### The Old Approach Failed Because:
1. `CoreUtils.DrawFullScreen()` provides screen-space vertex positions, not view rays
2. Using `v.vertex.xyz` as a view direction was incorrect
3. HDRP automatically removes sky overrides that fail to render
4. No error messages were shown - just silent removal

### The New Approach Works Because:
1. Properly generates full-screen triangle vertices using vertex ID
2. Reconstructs view direction using camera matrices (same way HDRP does internally)
3. Compatible with HDRP's rendering pipeline
4. Maintains VR/stereo rendering support

## Result
The sky should now:
- ✅ Appear in the Visual Environment dropdown
- ✅ Stay in the Volume Profile when entering Play mode
- ✅ Actually render instead of being removed by HDRP
- ✅ Work with all the procedural effects (sun, moon, stars, gradients)
- ✅ Update properly from DayNightCycleController via Volume system

## Testing
1. Open Unity Editor
2. Check Volume Profile has "Procedural Day Night Sky" override
3. Enter Play mode
4. Verify the override stays (doesn't disappear)
5. Sky should render with gradient, sun, moon visible
6. DayNightCycleController should update sky in real-time
