// Open stand-in for the Staggart "Stylized Grass" shader, used in the public repository where that paid
// package is not included. Materials are remapped to this shader at publish time
// (OpenSource/publish_transform.py, "materials" step). It reads the same material properties: albedo and
// alpha cutoff, colour and hue variation, ambient occlusion, translucency, ambient wind, and BitCraft's
// HexTerrain colour blending (which uses our own InterpolateHexTerrainLayers.hlsl).
Shader "BitCraft/Fallback/Stylized Grass"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [MaterialEnum(Both,0,Front,1,Back,2)] _Cull ("Render faces", Float) = 0
        [MainColor] _BaseColor ("Color", Color) = (0.49, 0.89, 0.12, 1)
        _HueVariation ("Hue Variation (Alpha = Intensity)", Color) = (1, 0.63, 0, 0.15)
        [Toggle] _UseHexTerrainColor ("Use HexTerrain Color", Float) = 1
        _ColorMapStrength ("Colormap Strength", Range(0, 1)) = 0
        _ColorMapHeight ("Colormap Height", Range(0, 1)) = 1
        _OcclusionStrength ("Ambient Occlusion", Range(0, 1)) = 0.25
        _VertexDarkening ("Random Darkening", Range(0, 1)) = 0.1
        _TranslucencyDirect ("Translucency (Direct)", Range(0, 1)) = 1
        _WindAmbientStrength ("Wind Strength", Range(0, 1)) = 0.2
        _WindSpeed ("Wind Speed", Float) = 3
        _WindDirection ("Wind Direction", Vector) = (1, 0, 0, 0)
        _WindVertexRand ("Vertex randomization", Range(0, 1)) = 0.6
        _WindObjectRand ("Object randomization", Range(0, 1)) = 0.5
        _WindSwinging ("Swinging", Range(0, 1)) = 0.15
        _FadeOut ("Alpha FadeOut", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "GrassFallbackCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_Project/StaticAssets/Shaders/Lib/InterpolateHexTerrainLayers.hlsl"

            // Globals set by BitCraft's HexTerrain.
            float3 _HexTerrainSamplingOffset;
            float3 _FloatingOriginOffset;
            TEXTURE2D_ARRAY(_HexTerrainTextures); SAMPLER(sampler_HexTerrainTextures);
            TEXTURE2D_ARRAY(_HexTerrainTextures2);
            TEXTURE2D(_HexTerrainTextureMap); float4 _HexTerrainTextureMap_TexelSize;
            TEXTURE2D(_HexTerrainTextureParameters); float4 _HexTerrainTextureParameters_TexelSize;
            SAMPLER(s_point_repeat_sampler);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 color : TEXCOORD3;
                float objectRand : TEXCOORD4;
                float fogFactor : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 positionWS = ApplyWind(TransformObjectToWorld(input.positionOS.xyz), input.color.r);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = input.color;
                o.objectRand = Hash13(floor(TransformObjectToWorld(float3(0, 0, 0)) * 10));
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 SampleTerrainColor(float3 positionWS)
            {
                float4 albedo;
                float3 normal;
                float3 absolutePositionWS = GetAbsolutePositionWS(positionWS);
                interpolateHexTerrainLayers_float(
                    float3(_HexTerrainSamplingOffset.x, 0, _HexTerrainSamplingOffset.y) + absolutePositionWS - _FloatingOriginOffset,
                    _HexTerrainTextureMap, 1 / _HexTerrainTextureMap_TexelSize.zw, s_point_repeat_sampler,
                    _HexTerrainTextures, _HexTerrainTextures, _HexTerrainTextures2, _HexTerrainTextures2, s_point_repeat_sampler,
                    _HexTerrainTextureParameters, 1 / _HexTerrainTextureParameters_TexelSize.zw,
                    albedo, normal);
                return albedo.rgb;
            }

            half4 Frag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = tex.a * _BaseColor.a;
                clip(alpha - _Cutoff);

                half mask = input.color.r;
                half3 albedo = tex.rgb * _BaseColor.rgb;
                albedo = lerp(albedo, _HueVariation.rgb, input.objectRand * _HueVariation.a);
                albedo *= lerp(1 - _OcclusionStrength, 1, mask);
                albedo *= 1 - input.objectRand * _VertexDarkening;

                if (_UseHexTerrainColor > 0.5 && _HexTerrainTextureMap_TexelSize.z > 1)
                {
                    half heightMask = smoothstep(_ColorMapHeight, 1 + _ColorMapHeight, sqrt(input.color.a));
                    albedo = lerp(lerp(albedo, SampleTerrainColor(input.positionWS), _ColorMapStrength), albedo, heightMask);
                }

                float3 normalWS = normalize(input.normalWS) * (frontFace ? 1 : -1);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half ndotl = saturate(dot(normalWS, light.direction) * 0.5 + 0.5);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half translucency = saturate(dot(-viewDir, light.direction)) * _TranslucencyDirect * mask;
                half3 direct = light.color * (ndotl + translucency) * light.shadowAttenuation;
                half3 color = albedo * (direct + SampleSH(normalWS));
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "GrassFallbackCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V Vert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = ApplyWind(TransformObjectToWorld(input.positionOS.xyz), input.color.r);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, TransformObjectToWorldNormal(input.normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 Frag(V input) : SV_Target
            {
                clip(SampleGrassAlpha(input.uv) - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "GrassFallbackCommon.hlsl"

            struct A { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V Vert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformWorldToHClip(ApplyWind(TransformObjectToWorld(input.positionOS.xyz), input.color.r));
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half Frag(V input) : SV_Target
            {
                clip(SampleGrassAlpha(input.uv) - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
        // See the matching pass in StylizedSurfaceFallback.shader.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "GrassFallbackCommon.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            V Vert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformWorldToHClip(ApplyWind(TransformObjectToWorld(input.positionOS.xyz), input.color.r));
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(V input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                clip(SampleGrassAlpha(input.uv) - _Cutoff);
                return half4(normalize(input.normalWS) * (frontFace ? 1 : -1), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
