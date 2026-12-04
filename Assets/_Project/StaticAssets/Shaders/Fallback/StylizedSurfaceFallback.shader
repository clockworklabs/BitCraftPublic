// Open stand-in for the Flat Kit "Stylized Surface" shader, used in the public repository where Flat Kit
// (a paid package) is not included. Materials are remapped to this shader at publish time
// (OpenSource/publish_transform.py, "materials" step). It reads the same material properties and keywords,
// so existing materials keep their colours, textures, cel-shading ramps, alpha clipping, emission,
// specular, rim and height gradient. It is a simplified approximation, not a reimplementation.
Shader "BitCraft/Fallback/Stylized Surface"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        _FadeOut ("Opacity", Range(0, 2)) = 1
        [KeywordEnum(None, Single, Steps, Curve)] _CelPrimaryMode ("Cel Shading Mode", Float) = 1
        _ColorDim ("Color Shaded", Color) = (0.85, 0.85, 0.85, 1)
        _ColorDimSteps ("Color Shaded (Steps)", Color) = (0.85, 0.85, 0.85, 1)
        _ColorDimCurve ("Color Shaded (Curve)", Color) = (0.85, 0.85, 0.85, 1)
        _SelfShadingSize ("Self Shading Size", Range(0, 1)) = 0.5
        _ShadowEdgeSize ("Shadow Edge Size", Range(0, 0.5)) = 0.05
        _Flatness ("Localized Shading", Range(0, 1)) = 1
        _CelStepTexture ("Cel Steps", 2D) = "black" {}
        _CelCurveTexture ("Ramp", 2D) = "black" {}
        [Toggle(DR_CEL_EXTRA_ON)] _CelExtraEnabled ("Enable Extra Cel Layer", Int) = 0
        _ColorDimExtra ("Color Shaded (Extra)", Color) = (0.85, 0.85, 0.85, 1)
        _SelfShadingSizeExtra ("Self Shading Size (Extra)", Range(0, 1)) = 0.6
        _ShadowEdgeSizeExtra ("Shadow Edge Size (Extra)", Range(0, 0.5)) = 0.05
        [Toggle(DR_SPECULAR_ON)] _SpecularEnabled ("Enable Specular", Int) = 0
        [HDR] _FlatSpecularColor ("Specular Color", Color) = (0.85, 0.85, 0.85, 1)
        _FlatSpecularSize ("Specular Size", Range(0, 1)) = 0.1
        _FlatSpecularEdgeSmoothness ("Specular Edge Smoothness", Range(0, 1)) = 0
        [Toggle(DR_RIM_ON)] _RimEnabled ("Enable Rim", Int) = 0
        [HDR] _FlatRimColor ("Rim Color", Color) = (0.85, 0.85, 0.85, 1)
        _FlatRimLightAlign ("Rim Light Align", Range(0, 1)) = 0
        _FlatRimSize ("Rim Size", Range(0, 1)) = 0.5
        _FlatRimEdgeSmoothness ("Rim Edge Smoothness", Range(0, 1)) = 0.5
        [Toggle(DR_GRADIENT_ON)] _GradientEnabled ("Enable Height Gradient", Int) = 0
        [HDR] _ColorGradient ("Gradient Color", Color) = (0.85, 0.85, 0.85, 1)
        _GradientCenterX ("Gradient Center X", Float) = 0
        _GradientCenterY ("Gradient Center Y", Float) = 0
        _GradientSize ("Gradient Size", Float) = 10
        _GradientAngle ("Gradient Angle", Range(0, 360)) = 0
        _LightContribution ("Light Color Contribution", Range(0, 1)) = 0
        [KeywordEnum(None, Multiply, Color)] _UnityShadowMode ("Shadow Mode", Float) = 0
        _UnityShadowPower ("Shadow Power", Range(0, 1)) = 0.2
        _UnityShadowColor ("Shadow Color", Color) = (0.85, 0.85, 0.85, 1)
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        _TextureImpact ("Texture Impact", Range(0, 1)) = 1
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpMapStrength ("Normal Map Strength", Range(0, 10)) = 1
        _EmissionMap ("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _SrcBlend ("__src", Float) = 1
        [HideInInspector] _DstBlend ("__dst", Float) = 0
        [HideInInspector] _ZWrite ("__zw", Float) = 1
        [HideInInspector] _Cull ("__cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _ColorDim, _ColorDimSteps, _ColorDimCurve, _ColorDimExtra;
            half4 _FlatSpecularColor, _FlatRimColor, _ColorGradient, _UnityShadowColor, _EmissionColor;
            half _FadeOut, _SelfShadingSize, _ShadowEdgeSize, _Flatness, _SelfShadingSizeExtra, _ShadowEdgeSizeExtra;
            half _FlatSpecularSize, _FlatSpecularEdgeSmoothness, _FlatRimLightAlign, _FlatRimSize, _FlatRimEdgeSmoothness;
            float _GradientCenterX, _GradientCenterY, _GradientSize, _GradientAngle;
            half _LightContribution, _UnityShadowPower, _TextureImpact, _BumpMapStrength, _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_CelStepTexture); SAMPLER(sampler_CelStepTexture);
        TEXTURE2D(_CelCurveTexture); SAMPLER(sampler_CelCurveTexture);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        half SampleAlpha(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma shader_feature_local _CELPRIMARYMODE_NONE _CELPRIMARYMODE_SINGLE _CELPRIMARYMODE_STEPS _CELPRIMARYMODE_CURVE
            #pragma shader_feature_local DR_CEL_EXTRA_ON
            #pragma shader_feature_local DR_SPECULAR_ON
            #pragma shader_feature_local DR_RIM_ON
            #pragma shader_feature_local DR_GRADIENT_ON
            #pragma shader_feature_local _UNITYSHADOWMODE_NONE _UNITYSHADOWMODE_MULTIPLY _UNITYSHADOWMODE_COLOR
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Shaded (0) to lit (1) for a single cel step.
            half CelStep(half ndotl, half size, half edge)
            {
                half threshold = 1 - size * 2;
                return smoothstep(threshold - edge, threshold + edge, ndotl);
            }

            half4 Frag(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = tex.a * _BaseColor.a * saturate(_FadeOut);
                #if defined(_ALPHATEST_ON)
                    clip(alpha - _Cutoff);
                #endif

                float3 normalWS = normalize(input.normalWS) * (frontFace ? 1 : -1);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpMapStrength);
                float3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                normalWS = normalize(mul(normalTS, float3x3(input.tangentWS.xyz, bitangent, normalWS)));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ndotl = dot(normalWS, light.direction);

                half3 lit = _BaseColor.rgb;
                half3 color;
                #if defined(_CELPRIMARYMODE_SINGLE)
                    color = lerp(_ColorDim.rgb, lit, CelStep(lerp(ndotl, 1, 1 - _Flatness), _SelfShadingSize, _ShadowEdgeSize));
                #elif defined(_CELPRIMARYMODE_STEPS)
                    half ramp = SAMPLE_TEXTURE2D(_CelStepTexture, sampler_CelStepTexture, float2(saturate(ndotl * 0.5 + 0.5), 0.5)).r;
                    color = lerp(_ColorDimSteps.rgb, lit, ramp);
                #elif defined(_CELPRIMARYMODE_CURVE)
                    half ramp = SAMPLE_TEXTURE2D(_CelCurveTexture, sampler_CelCurveTexture, float2(saturate(ndotl * 0.5 + 0.5), 0.5)).r;
                    color = lerp(_ColorDimCurve.rgb, lit, ramp);
                #else
                    color = lit;
                #endif

                #if defined(DR_CEL_EXTRA_ON)
                    color = lerp(color * _ColorDimExtra.rgb, color, CelStep(ndotl, _SelfShadingSizeExtra, _ShadowEdgeSizeExtra));
                #endif

                color *= lerp(half3(1, 1, 1), tex.rgb, _TextureImpact);

                #if defined(DR_GRADIENT_ON)
                    float angle = radians(_GradientAngle);
                    float2 p = input.positionWS.xy - float2(_GradientCenterX, _GradientCenterY);
                    float along = p.x * sin(angle) + p.y * cos(angle);
                    color = lerp(color, _ColorGradient.rgb, saturate(along / max(_GradientSize, 0.0001) + 0.5));
                #endif

                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                #if defined(DR_SPECULAR_ON)
                    half ndoth = saturate(dot(normalWS, normalize(light.direction + viewDir)));
                    half specThreshold = 1 - _FlatSpecularSize;
                    color += _FlatSpecularColor.rgb * smoothstep(specThreshold - _FlatSpecularEdgeSmoothness * 0.5, specThreshold + 0.0001, ndoth) * step(0, ndotl);
                #endif
                #if defined(DR_RIM_ON)
                    half rim = 1 - saturate(dot(viewDir, normalWS));
                    rim *= lerp(1, saturate(ndotl), _FlatRimLightAlign);
                    half rimThreshold = 1 - _FlatRimSize;
                    color = lerp(color, _FlatRimColor.rgb, smoothstep(rimThreshold - _FlatRimEdgeSmoothness * 0.5, rimThreshold + _FlatRimEdgeSmoothness * 0.5, rim) * _FlatRimColor.a);
                #endif

                color *= lerp(half3(1, 1, 1), light.color, _LightContribution);

                half shadow = light.shadowAttenuation;
                #if defined(_UNITYSHADOWMODE_MULTIPLY)
                    color *= lerp(1, shadow, _UnityShadowPower);
                #elif defined(_UNITYSHADOWMODE_COLOR)
                    color = lerp(color * _UnityShadowColor.rgb, color, shadow);
                #endif

                #if defined(_EMISSION)
                    color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V ShadowVert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 ShadowFrag(V input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SampleAlpha(input.uv) - _Cutoff);
                #endif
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V DepthVert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half DepthFrag(V input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SampleAlpha(input.uv) - _Cutoff);
                #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }
        // URP renders this pass instead of DepthOnly when a feature (decals, SSAO) needs the normals texture.
        // Without it these objects would be missing from _CameraDepthTexture and soft particles would not fade.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V DepthNormalsVert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 DepthNormalsFrag(V input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SampleAlpha(input.uv) - _Cutoff);
                #endif
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
