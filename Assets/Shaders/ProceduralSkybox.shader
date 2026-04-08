Shader "Hidden/HDRP/Sky/ProceduralSkybox"
{
    HLSLINCLUDE

    #pragma vertex Vert
    #pragma editor_sync_compilation
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonLighting.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Sky/SkyUtils.hlsl"

    // Sun Settings
    TEXTURECUBE(_SunTexture);
    SAMPLER(sampler_SunTexture);
    TEXTURE2D(_MoonTexture);
    SAMPLER(sampler_MoonTexture);

    float4 _SunColor;
    float _SunSize;
    float _SunGlowSize;
    float _SunGlowIntensity;
    float _SunIntensity;

    // Moon Settings
    float4 _MoonColor;
    float _MoonSize;
    float _MoonIntensity;
    float _MoonGlow;

    // Sky Gradient
    float4 _DayTopColor;
    float4 _DayBottomColor;
    float4 _NightTopColor;
    float4 _NightBottomColor;
    float4 _HorizonColor;
    float _HorizonBlend;
    float _SkyIntensity;

    // Stars
    float _StarDensity;
    float _StarSize;
    float _StarBrightness;
    float _StarTwinkleSpeed;
    float _StarColorVariation;
    float _StarFadeStart;
    float _StarFadeEnd;

    // Milky Way
    float _MilkyWayIntensity;
    float4 _MilkyWayColor;
    float _MilkyWayDensity;
    float _MilkyWayRotation;
    float _MilkyWayWidth;

    // Celestial Positions
    float3 _SunDirection;
    float3 _MoonDirection;

    // Atmosphere
    float _AtmosphereThickness;
    float _SunScattering;

    float _TimeOfDay;

    struct Attributes
    {
        uint vertexID : SV_VertexID;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID, UNITY_RAW_FAR_CLIP_VALUE);
        return output;
    }

    // Hash function for procedural generation
                float hash(float3 p)
                {
                    p = frac(p * 0.3183099 + 0.1);
                    p *= 17.0;
                    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
                }

                // 3D noise function  
                float noise(float3 x)
                {
                    float3 p = floor(x);
                    float3 f = frac(x);
                    f = f * f * (3.0 - 2.0 * f);

                    return lerp(lerp(lerp(hash(p + float3(0,0,0)), 
                                         hash(p + float3(1,0,0)), f.x),
                                    lerp(hash(p + float3(0,1,0)), 
                                         hash(p + float3(1,1,0)), f.x), f.y),
                               lerp(lerp(hash(p + float3(0,0,1)), 
                                         hash(p + float3(1,0,1)), f.x),
                                    lerp(hash(p + float3(0,1,1)), 
                                         hash(p + float3(1,1,1)), f.x), f.y), f.z);
                }

                // Fractional Brownian Motion
                float fbm(float3 p)
                {
                    float value = 0.0;
                    float amplitude = 0.5;
                    for (int i = 0; i < 4; i++)
                    {
                        value += amplitude * noise(p);
                        p *= 2.0;
                        amplitude *= 0.5;
                    }
                    return value;
                }

                // Generate stars
                float3 generateStars(float3 viewDir, float fade)
                {
                    float3 starColor = float3(0, 0, 0);
                    float3 p = viewDir * _StarDensity;
                    float3 fp = floor(p);

                    for(int i = -1; i <= 1; i++)
                    {
                        for(int j = -1; j <= 1; j++)
                        {
                            for(int k = -1; k <= 1; k++)
                            {
                                float3 offset = float3(i, j, k);
                                float3 cellPos = fp + offset;
                                float3 starPos = cellPos + float3(
                                    hash(cellPos),
                                    hash(cellPos * 1.3),
                                    hash(cellPos * 1.7)
                                );

                                float3 diff = p - starPos;
                                float dist = length(diff);

                                if(dist < _StarSize)
                                {
                                    float twinkle = sin(_Time.y * _StarTwinkleSpeed + hash(cellPos) * 6.28) * 0.5 + 0.5;
                                    float brightness = (1.0 - dist / _StarSize) * _StarBrightness;
                                    brightness *= (0.7 + twinkle * 0.3);

                                    float colorSeed = hash(cellPos * 2.1);
                                    float3 starHue = float3(1, 1, 1);

                                    if(colorSeed < 0.3 * _StarColorVariation)
                                        starHue = float3(0.7, 0.8, 1.0);
                                    else if(colorSeed < 0.5 * _StarColorVariation)
                                        starHue = float3(1.0, 0.8, 0.7);
                                    else if(colorSeed < 0.7 * _StarColorVariation)
                                        starHue = float3(1.0, 1.0, 0.8);

                                    starColor += starHue * brightness * fade;
                                }
                            }
                        }
                    }

                    return starColor;
                }

                // Generate Milky Way
                float3 generateMilkyWay(float3 viewDir, float fade)
                {
                    float angle = _MilkyWayRotation * 0.0174533;
                    float3 rotated = float3(
                        viewDir.x * cos(angle) - viewDir.z * sin(angle),
                        viewDir.y,
                        viewDir.x * sin(angle) + viewDir.z * cos(angle)
                    );

                    float milkyWayBand = abs(rotated.y);
                    float bandMask = smoothstep(_MilkyWayWidth, 0, milkyWayBand);
                    float3 noisePos = rotated * 5.0;
                    float milkyWayNoise = fbm(noisePos) * _MilkyWayDensity;
                    float milkyWay = bandMask * milkyWayNoise * _MilkyWayIntensity * fade;

                    return _MilkyWayColor.rgb * milkyWay;
                }

                // Calculate sun
                float3 calculateSun(float3 viewDir, float3 sunDir)
                {
                    float sunDot = dot(viewDir, normalize(sunDir));
                    float angle = acos(sunDot);
                    float sun = smoothstep(_SunSize, _SunSize * 0.9, angle / PI);
                    float glow = smoothstep(_SunGlowSize, 0, angle / PI);
                    glow = pow(glow, 2) * _SunGlowIntensity;
                    float3 sunColor = _SunColor.rgb * _SunIntensity * sun + (_SunColor.rgb * _SunIntensity * glow);
                    return sunColor;
                }

                // Calculate moon
                float3 calculateMoon(float3 viewDir, float3 moonDir)
                {
                    float moonDot = dot(viewDir, normalize(moonDir));
                    float angle = acos(moonDot);
                    float moon = smoothstep(_MoonSize, _MoonSize * 0.95, angle / PI);
                    float glow = smoothstep(_MoonSize * 3, 0, angle / PI);
                    glow *= _MoonGlow;
                    float3 moonColor = _MoonColor.rgb * _MoonIntensity * moon + (_MoonColor.rgb * _MoonIntensity * glow);
                    return moonColor;
                }

                float4 RenderSky(Varyings input)
                {
                    float3 viewDir = GetSkyViewDirWS(input.positionCS.xy);

                    // Calculate day/night blend
                    float sunHeight = normalize(_SunDirection).y;
                    float dayNightBlend = saturate(sunHeight * 2 + 0.5);

                    // Sky gradient
                    float skyGradient = pow(saturate(viewDir.y), 0.7);
                    float3 topColor = lerp(_NightTopColor.rgb, _DayTopColor.rgb, dayNightBlend);
                    float3 bottomColor = lerp(_NightBottomColor.rgb, _DayBottomColor.rgb, dayNightBlend);
                    float3 skyColor = lerp(bottomColor, topColor, skyGradient);

                    // Horizon glow
                    float horizonGlow = pow(1.0 - abs(viewDir.y), 4.0);
                    float sunsetFactor = saturate(1.0 - abs(sunHeight) * 4);
                    skyColor = lerp(skyColor, _HorizonColor.rgb, horizonGlow * _HorizonBlend * sunsetFactor);

                    // Atmospheric scattering
                    float3 sunDir = normalize(_SunDirection);
                    float sunScatter = pow(saturate(dot(viewDir, sunDir)), 8.0);
                    skyColor += _SunColor.rgb * sunScatter * _SunScattering * dayNightBlend;

                    // Stars and Milky Way
                    float starFade = 1.0 - smoothstep(_StarFadeStart, _StarFadeEnd, dayNightBlend);
                    if(starFade > 0.01)
                    {
                        float3 stars = generateStars(viewDir, starFade);
                        float3 milkyWay = generateMilkyWay(viewDir, starFade);
                        skyColor += stars + milkyWay;
                    }

                    // Sun
                    if(sunHeight > -0.2)
                    {
                        float3 sun = calculateSun(viewDir, sunDir);
                        skyColor += sun;
                    }

                    // Moon
                    float3 moonDir = normalize(_MoonDirection);
                    if(moonDir.y > -0.2)
                    {
                        float3 moon = calculateMoon(viewDir, moonDir);
                        skyColor += moon;
                    }

                    // Apply sky intensity
                    skyColor *= _SkyIntensity;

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
                    color.rgb *= GetCurrentExposureMultiplier();
                    return color;
                }

                ENDHLSL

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

                Fallback Off
            }
