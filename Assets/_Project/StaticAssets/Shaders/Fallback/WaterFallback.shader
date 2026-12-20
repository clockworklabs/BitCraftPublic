// Clean-room URP 14 stylized water shader for BitCraftPublic.
// Displaces HexTerrain's flat WaterMesh using _HexHeightMap + _PositionVerticalOffset
// (floating-origin-safe via _FloatingOriginOffset), with broad painterly ripples,
// clear shallow-to-deep translucency, underwater refraction + caustics, exact hex-edge
// ShoreDistance, and soft outward-drifting shoreline foam.
Shader "BitCraft/Fallback/Water"
{
    Properties
    {
        [HDR] _BaseColor ("Deep", Color) = (0, 0.44, 0.62, 1)
        [HDR] _ShallowColor ("Shallow", Color) = (0.1, 0.9, 0.89, 0.02)
        [HDR] _WaterColorDeep ("Deep Accent", Color) = (0.012, 0.286, 0.510, 1)
        [HDR] _WaterColorShallow ("Shallow Accent", Color) = (0.0, 0.773, 0.624, 0.5)
        [HDR] _HorizonColor ("Horizon", Color) = (0.84, 1, 1, 0.15)
        _DepthVertical ("Vertical Depth", Range(0.01, 8)) = 4
        _DepthExp ("Exponential Blend", Range(0, 1)) = 1

        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _NormalTiling ("Normal Tiling", Float) = 0.08
        _NormalSpeed ("Normal Speed", Float) = 0.2
        _NormalStrength ("Normal Strength", Range(0, 1)) = 0.25

        [NoScaleOffset] _IntersectionNoise ("Intersection Noise", 2D) = "gray" {}
        _IntersectionColor ("Intersection Color", Color) = (1, 1, 1, 0.25)
        _IntersectionTiling ("Intersection Tiling", Float) = 0.1
        _IntersectionSpeed ("Intersection Speed", Float) = 0.1
        _FoamWidth ("Shore Foam Width", Range(0.5, 7.2)) = 7.0
        _WaveSpacing ("Shore Wave Spacing", Range(0.5, 8.0)) = 2.5
        _ShoreWaveSpeed ("Shore Wave Speed", Range(0.0, 2.0)) = 0.25

        [NoScaleOffset] _CausticsTex ("Caustics Texture", 2D) = "black" {}
        _CausticsTiling ("Caustics Tiling", Float) = 0.07
        _CausticsSpeed ("Caustics Speed", Float) = 0.22
        _CausticsBrightness ("Caustics Brightness", Float) = 0.35

        [NoScaleOffset] _HexHeightMap ("Hex Height Map", 2D) = "black" {}
        [NoScaleOffset] _HexTerrainHeightMap ("Hex Terrain Height Map", 2D) = "black" {}
        _WorldSpaceSampling ("World Space Sampling", Float) = 0
        _SamplingOffset ("Sampling Offset", Vector) = (0, 0, 0, 0)
        _PositionVerticalOffset ("Vertical Offset", Float) = -0.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShallowColor;
                half4 _WaterColorDeep;
                half4 _WaterColorShallow;
                half4 _HorizonColor;
                half4 _IntersectionColor;
                half _DepthVertical;
                half _DepthExp;
                half _NormalTiling;
                half _NormalSpeed;
                half _NormalStrength;
                float _IntersectionTiling;
                float _IntersectionSpeed;
                float _FoamWidth;
                float _WaveSpacing;
                float _ShoreWaveSpeed;
                half _CausticsTiling;
                half _CausticsSpeed;
                half _CausticsBrightness;
                float4 _HexHeightMap_TexelSize;
                float _WorldSpaceSampling;
                float4 _SamplingOffset;
                float _PositionVerticalOffset;
            CBUFFER_END

            // Globals set by FloatingOriginManager / water fog controls (not per-material).
            float3 _FloatingOriginOffset;
            float _WaterFogDisabled;

            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_IntersectionNoise); SAMPLER(sampler_IntersectionNoise);
            TEXTURE2D(_CausticsTex); SAMPLER(sampler_CausticsTex);
            TEXTURE2D(_HexHeightMap); SAMPLER(sampler_HexHeightMap);
            TEXTURE2D(_HexTerrainHeightMap); SAMPLER(sampler_HexTerrainHeightMap);
            SAMPLER(sampler_ClampPoint);

            #include "../Lib/SampleHexHeightMap.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);

                // Displace flat WaterMesh vertices from HexTerrain's WaterHeightMap.
                // Skip when _HexHeightMap is unbound (4x4 built-in blackTexture in Material Preview).
                if (_HexHeightMap_TexelSize.z > 4.0 || _HexHeightMap_TexelSize.w > 4.0)
                {
                    float3 samplingOffset = float3(_SamplingOffset.x, 0.0, _SamplingOffset.y);
                    if (_WorldSpaceSampling != 0.0)
                    {
                        positionWS.y = sampleWaterHeightMap_float(positionWS + samplingOffset - _FloatingOriginOffset, sampler_ClampPoint) + _PositionVerticalOffset;
                    }
                    else
                    {
                        positionWS.y = sampleWaterHeightMap_float(input.positionOS.xyz + samplingOffset, sampler_ClampPoint) + _PositionVerticalOffset;
                    }

                    // Gentle broad floating-origin-safe bob so water breathes softly without jitter.
                    float2 waveXZ = positionWS.xz - _FloatingOriginOffset.xz;
                    positionWS.y += sin(waveXZ.x * 0.22 + _Time.y * 1.1) * cos(waveXZ.y * 0.18 + _Time.y * 0.85) * 0.025;
                }

                o.positionWS = positionWS;
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half IsLandHex(float2 hexCoords)
            {
                float2 offset = toOffset(hexCoords);
                float2 uv = terrainMapUV(offset, _HexHeightMap_TexelSize.xy);
                half valid = terrainMapValid(offset, _HexHeightMap_TexelSize.xy);
                half wRaw = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, sampler_ClampPoint, float4(uv, 0, 0), 0).x * valid;
                half tRaw = SAMPLE_TEXTURE2D_LOD(_HexTerrainHeightMap, sampler_ClampPoint, float4(uv, 0, 0), 0).x * valid;
                int wi = (int)(wRaw * 65535.0h);
                int ti = (int)(tRaw * 65535.0h);
                int wElev = -(wi & 32768) + (wi & ~32768);
                int tElev = -(ti & 32768) + (ti & ~32768);
                return (tElev >= wElev && valid > 0.5h) ? 1.0h : 0.0h;
            }

            // Exact world-unit distance from p (in heightmap sampling space) to the nearest land-hex wall.
            // Equivalent to Shaders/Lib/distanceFromShore.hlsl (used by OpenSource/VendorPatches/StylizedWater2.patch,
            // normalized by 20 units), kept inline here so heightmap reads use sampler_ClampPoint.
            // Exact up to ~8.66 world units (one inner radius); returns 1e4 in open water.
            float ShoreDistance(float3 p)
            {
                float2 hex = positionToCoordinates(p);
                if (IsLandHex(hex) > 0.5h)
                {
                    return 0.0;
                }

                float d = 1e4;
                [unroll] for (int i = 0; i < 6; ++i)
                {
                    float2 n = hex + neighborOffsets[i];
                    if (IsLandHex(n) > 0.5h)
                    {
                        d = min(d, distanceFromBorder(p.xz, n));
                    }
                }
                return d;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Recompute geometric normal from displaced world position so sloped rivers/waterfalls
                // shade properly instead of keeping flat Y-up vertex normals.
                float3 geoNormalWS = SafeNormalize(cross(ddy(input.positionWS), ddx(input.positionWS)) * _ProjectionParams.x);
                if (dot(geoNormalWS, geoNormalWS) < 0.001)
                {
                    geoNormalWS = normalize(input.normalWS);
                }
                else if (geoNormalWS.y < 0.0)
                {
                    geoNormalWS = -geoNormalWS;
                }

                float t = _Time.y;
                float2 worldXZ = input.positionWS.xz - _FloatingOriginOffset.xz;

                // Exact world-unit shoreline distance from nearest land-hex wall, gently warped
                // by ±0.55 units at higher frequency (~18m wavelength) so hex corners/edges soften
                // organically without laterally shifting one side of a peninsula into a thick shelf
                // and pulling foam away from the opposite side.
                float wx = SAMPLE_TEXTURE2D(_IntersectionNoise, sampler_IntersectionNoise, worldXZ * 0.055).r;
                float wy = SAMPLE_TEXTURE2D(_IntersectionNoise, sampler_IntersectionNoise, worldXZ * 0.055 + float2(0.37, 0.71)).r;
                float2 shoreWarp = (float2(wx, wy) - 0.5) * 1.1;

                float shoreDist = 1e4;
                if (_HexHeightMap_TexelSize.z > 4.0 || _HexHeightMap_TexelSize.w > 4.0)
                {
                    float3 samplingOffset = float3(_SamplingOffset.x, 0.0, _SamplingOffset.y);
                    float3 shoreSamplePos = (_WorldSpaceSampling != 0.0)
                        ? (input.positionWS + samplingOffset - _FloatingOriginOffset)
                        : (input.positionOS + samplingOffset);
                    shoreSamplePos.xz += shoreWarp;
                    shoreDist = ShoreDistance(shoreSamplePos);
                }

                // Broad, smooth painterly ripples attenuated by both gradual eye distance
                // and screen-space pixel footprint (fwidth) so waves and sparkles carry far
                // across open water while grazing horizons still fade cleanly before aliasing.
                float pixelMeters = max(length(ddx(worldXZ)), length(ddy(worldXZ)));
                half aaFade = 1.0h - smoothstep(0.35h, 1.15h, (half)pixelMeters);
                half distFade = (1.0h - smoothstep(100.0h, 360.0h, (half)input.screenPos.w)) * aaFade;
                float broadTiling = _NormalTiling * 0.35;
                float normalTime = t * max((float)_NormalSpeed, 0.05);
                float2 uv1 = worldXZ * broadTiling + normalTime * float2(0.14, 0.09);
                float2 uv2 = worldXZ * (broadTiling * 0.65) + normalTime * float2(-0.09, 0.12);
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2));
                half2 rippleXZ = (n1.xy + n2.xy) * (_NormalStrength * 0.55h * distFade);
                float3 normalWS = SafeNormalize(geoNormalWS + float3(rippleXZ.x, 0.0, rippleXZ.y));

                float3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));

                // Approximate vertical water depth (accounts for isometric camera pitch).
                float2 screenUV = input.screenPos.xy / max(input.screenPos.w, 1e-5);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float viewDepth = max(sceneDepth - input.screenPos.w, 0.0);
                float verticalDepth = viewDepth * max(abs(viewDir.y), 0.25);

                // Gentle, clear shallow-to-deep depth ramp so riverbed & banks stay readable.
                half depthRange = max(_DepthVertical * 3.0h, 1.5h);
                half depthLinear = saturate((half)verticalDepth / depthRange);
                half depthExp = saturate(1.0h - exp(-(half)verticalDepth / depthRange));
                half depthFactor = lerp(depthLinear, depthExp, _DepthExp);

                // Main light, ambient SH, and soft stylized water shadows.
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord, input.positionWS, half4(1.0h, 1.0h, 1.0h, 1.0h));
                half ndotl = saturate(dot(normalWS, light.direction));
                half shadow = lerp(0.70h, 1.0h, light.shadowAttenuation);
                half3 ambient = SampleSH(normalWS);
                half lightLuma = dot(light.color, half3(0.299h, 0.587h, 0.114h));
                half dayBlend = smoothstep(0.10h, 0.45h, lightLuma);
                half ambientGate = saturate(dot(ambient, half3(1.0h, 1.0h, 1.0h)) * 2.0h);

                // Subtle painterly underwater refraction (depth-guarded so banks/characters never bleed).
                float2 refractOffset = rippleXZ * (0.006 * saturate(verticalDepth * 0.5));
                float2 refractedUV = saturate(screenUV + refractOffset);
                float refractedSceneDepth = LinearEyeDepth(SampleSceneDepth(refractedUV), _ZBufferParams);
                float2 sampleUV = (refractedSceneDepth > input.screenPos.w) ? refractedUV : screenUV;
                half3 underwaterColor = SampleSceneColor(sampleUV);

                // Soft, broad stylized seabed caustics visible in clear shallows (with subtle moonlight tint at night).
                float causticsTime = t * max((float)_CausticsSpeed, 0.05);
                float2 cUV1 = worldXZ * (_CausticsTiling * 0.65) + causticsTime * float2(0.08, 0.05);
                float2 cUV2 = worldXZ * (_CausticsTiling * 0.90) - causticsTime * float2(0.06, 0.09);
                half c1 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, cUV1).r;
                half c2 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, cUV2).r;
                half caustics = smoothstep(0.32h, 0.72h, min(c1, c2) * 1.6h);
                half causticsMask = (1.0h - depthFactor) * smoothstep(0.0h, 0.20h, (half)verticalDepth) * light.shadowAttenuation * distFade;
                half3 causticsLight = lerp(half3(0.24h, 0.36h, 0.54h) * ambientGate, light.color, dayBlend);
                underwaterColor += caustics * causticsLight * (_CausticsBrightness * 0.65h) * causticsMask;

                // Bright stylized water colors (blending DefaultWater's shallow/deep tones with its vibrant accents).
                half3 shallowCol = lerp(_ShallowColor.rgb, _WaterColorShallow.rgb, 0.50h);
                half3 deepCol = lerp(_BaseColor.rgb, _WaterColorDeep.rgb, 0.50h);
                half3 waterCol = lerp(shallowCol, deepCol, depthFactor);

                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDir)), 3.5h);
                waterCol = lerp(waterCol, _HorizonColor.rgb, fresnel * 0.30h);

                // Stylized lighting: stays bright and lively in daytime while dimming cleanly at sunset/night.
                half3 sunTint = lerp(half3(1.0h, 1.0h, 1.0h), light.color, 0.75h);
                half3 litWater = waterCol * (sunTint * (ndotl * 0.35h + 0.75h) * shadow + ambient * 0.45h);

                // Translucent shallows (0.16) transitioning smoothly to rich semi-opaque deep water (0.78).
                half waterOpacity = lerp(0.16h, 0.78h, depthFactor);
                waterOpacity = saturate(waterOpacity + fresnel * 0.25h);
                half3 color = lerp(underwaterColor, litWater, waterOpacity);

                // Shoreline foam: soft surf rings that form near the bank and drift slowly outward,
                // dispersing as they travel with staggered coastal phase and dynamic organic gaps
                // (suppressed on steep waterfall slopes).
                half flatMask = smoothstep(0.6h, 1.0h, (half)geoNormalWS.y);
                float phaseJitter = saturate((wx - 0.42) / 0.27) * 1.4 + saturate((wy - 0.42) / 0.27) * 0.9;
                float swashWidth = min(max(_FoamWidth, 0.01) * (0.85 + 0.25 * wy + 0.06 * sin(t * 0.7 + phaseJitter * 6.28318)), 8.4);
                float g = saturate(1.0 - shoreDist / swashWidth);

                // Faint lighter shallows glow sitting beneath the surf zone.
                color = lerp(color, shallowCol * 1.15h * (sunTint * shadow + ambient * 0.4h), (half)(g * 0.16 * flatMask));

                // Crests drifting slowly outward from shore, overlapping softly with the thin bank rim
                // so no dark seam forms between the wall and newly formed rings.
                float phase = frac(shoreDist / max(_WaveSpacing, 0.01) - frac(t * _ShoreWaveSpeed * 0.65) + phaseJitter);
                float crest = smoothstep(0.0, 0.22, phase) * (1.0 - smoothstep(0.22, 0.65, phase));
                float waveEnvelope = smoothstep(0.0, 0.85, g) * smoothstep(0.0, 0.18, shoreDist);
                float rimMask = (1.0 - smoothstep(0.0, 0.28, shoreDist)) * 0.45;
                float shoreMask = max(rimMask, crest * waveEnvelope * 1.15 * (float)aaFade);

                // Delicate thin depth contact line for small in-water props (salt nodes, rocks, pier posts).
                float propMask = (1.0 - smoothstep(0.0, 0.18, verticalDepth)) * 0.48;
                float combinedMask = max(shoreMask, propMask);

                // Keep the smooth approved foam pattern, modulated by a non-repeating mip-blurred
                // _IntersectionNoise gap mask (calibrated in linear space since sRGBTexture: 1 puts
                // mip-3 samples around 0.20..0.36 linear).
                float foamTiling = _IntersectionTiling * 0.95;
                float2 fuv = worldXZ * foamTiling + float2(0.0, normalTime * 4.5 * foamTiling);
                float fn = SAMPLE_TEXTURE2D(_IntersectionNoise, sampler_IntersectionNoise, fuv).r;
                float foamNoise = saturate((fn - 0.42) / 0.27);
                float cellLod = lerp(0.50, foamNoise, (float)aaFade);
                float foamRaw = combinedMask * lerp(0.35, 1.45, cellLod);

                float gn = SAMPLE_TEXTURE2D_BIAS(_IntersectionNoise, sampler_IntersectionNoise,
                    worldXZ * 0.03 + t * _IntersectionSpeed * float2(0.10, 0.06), 2.5).r;
                float gapMask = smoothstep(0.22, 0.32, gn);

                half foamDistFade = lerp(0.25h, 1.0h, (1.0h - smoothstep(80.0h, 260.0h, (half)input.screenPos.w)) * lerp(0.45h, 1.0h, aaFade));
                half foam = (half)(smoothstep(0.16, 0.78, foamRaw) * gapMask) * flatMask * foamDistFade;

                // Keep foam clean white with gentle light tinting and a cool moonlit night floor;
                // let the soft gradient carry natural translucent froth without hard cartoon edges.
                half3 foamLight = lerp(half3(1.0h, 1.0h, 1.0h), light.color, 0.40h) * lerp(0.80h, 1.0h, light.shadowAttenuation)
                                + ambient * 0.40h;
                half3 foamCol = _IntersectionColor.rgb * max(foamLight, half3(0.34h, 0.40h, 0.48h));
                half foamAlpha = foam * lerp(0.55h, 0.80h, foam);
                color = lerp(color, foamCol, foamAlpha);

                // Stylized sun & moonlight open-water wave sparkles + directional sheen.
                // Multiplying two counter-scrolling wave slopes facing the sun/moon+view direction
                // produces twinkling wave-crest flecks from any isometric camera angle while fading
                // cleanly out over distance so far water stays calm and noise-free.
                half sparkleFade = (1.0h - smoothstep(90.0h, 320.0h, (half)input.screenPos.w)) * aaFade;
                float2 glintRaw = light.direction.xz + viewDir.xz * 0.5;
                float2 glintDir = glintRaw * rsqrt(max(dot(glintRaw, glintRaw), 1e-4));
                half g1 = saturate(dot(n1.xy, glintDir));
                half g2 = saturate(dot(n2.xy, glintDir));
                half sparkle = smoothstep(0.10h, 0.20h, g1 * g2) * 0.65h * sparkleFade;

                float3 halfVec = SafeNormalize(light.direction + viewDir);
                half specRaw = pow(saturate(dot(normalWS, halfVec)), 48.0h);
                half specSheen = smoothstep(0.28h, 0.58h, specRaw) * 0.35h * distFade;

                half3 moonSpecColor = half3(0.55h, 0.70h, 0.92h) * ambientGate;
                half3 specColor = lerp(moonSpecColor, light.color, dayBlend);
                color += specColor * (sparkle + specSheen) * light.shadowAttenuation * (1.0h - foam);

                if (_WaterFogDisabled < 0.5)
                {
                    color = MixFog(color, input.fogFactor);
                }

                half edgeAlpha = saturate(max(smoothstep(0.0h, 0.08h, (half)verticalDepth), foam));
                return half4(color, edgeAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
