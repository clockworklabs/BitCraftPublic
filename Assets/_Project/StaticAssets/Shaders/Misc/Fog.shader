Shader "BitCraft/Fog"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1,1,1,1)
        _EmissionColor("Emission Color", Color) = (0,0,0)

        // -------------------------------------
        // Particle specific
        _SoftParticlesNearFadeDistance("Soft Particles Near Fade", Float) = 0.0
        _SoftParticlesFarFadeDistance("Soft Particles Far Fade", Float) = 1.0
        _CameraNearFadeDistance("Camera Near Fade", Float) = 1.0
        _CameraFarFadeDistance("Camera Far Fade", Float) = 2.0

        // -------------------------------------
        // Fog specific
        _AlphaVerticalDecay("Alpha Vertical Decay", Float) = 40.0

        // -------------------------------------
        // Hidden properties - Generic
        [HideInInspector] _EmissionMap("Emission", 2D) = "white" {}
        [HideInInspector] _DistortionBlend("Distortion Blend", Float) = 0.5
        [HideInInspector] _DistortionStrength("Distortion Strength", Float) = 1.0
        [HideInInspector] _BaseMap("Base Map", 2D) = "white" {}
        [HideInInspector] _BumpMap("Normal Map", 2D) = "bump" {}
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _Surface("__surface", Float) = 0.0
        [HideInInspector] _Blend("__mode", Float) = 0.0
        [HideInInspector] _AlphaClip("__clip", Float) = 0.0
        [HideInInspector] _BlendOp("__blendop", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
        [HideInInspector] _Cull("__cull", Float) = 2.0
        // Particle specific
        [HideInInspector] _ColorMode("_ColorMode", Float) = 0.0
        [HideInInspector] _BaseColorAddSubDiff("_ColorMode", Vector) = (0,0,0,0)
        [HideInInspector] _FlipbookBlending("__flipbookblending", Float) = 0.0
        [HideInInspector] _SoftParticlesEnabled("__softparticlesenabled", Float) = 0.0
        [HideInInspector] _CameraFadingEnabled("__camerafadingenabled", Float) = 0.0
        [HideInInspector] _SoftParticleFadeParams("__softparticlefadeparams", Vector) = (0,0,0,0)
        [HideInInspector] _CameraFadeParams("__camerafadeparams", Vector) = (0,0,0,0)
        [HideInInspector] _DistortionEnabled("__distortionenabled", Float) = 0.0
        [HideInInspector] _DistortionStrengthScaled("Distortion Strength Scaled", Float) = 0.1

        // Editmode props
        [HideInInspector] _QueueOffset("Queue offset", Float) = 0.0

        // ObsoleteProperties
        [HideInInspector] _FlipbookMode("flipbook", Float) = 0
        [HideInInspector] _Mode("mode", Float) = 0
        [HideInInspector] _Color("color", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags{"RenderType" = "Opaque" "IgnoreProjector" = "True" "PreviewType" = "Plane" "PerformanceChecks" = "False" "RenderPipeline" = "UniversalPipeline"}

        // ------------------------------------------------------------------
        //  Forward pass.
        Pass
        {
            // Lightmode matches the ShaderPassName set in UniversalRenderPipeline.cs. SRPDefaultUnlit and passes with
            // no LightMode tag are also rendered by Universal Render Pipeline
            Name "ForwardLit"

            BlendOp[_BlendOp]
            Blend[_SrcBlend][_DstBlend]
            ZWrite[_ZWrite]
            Cull[_Cull]
            ColorMask RGB

            HLSLPROGRAM
            // Required to compile gles 2.0 with standard SRP library
            // All shaders must be compiled with HLSLcc and currently only gles is not using HLSLcc by default
            #pragma prefer_hlslcc gles
            #pragma exclude_renderers d3d11_9x
            #pragma target 2.0

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature _NORMALMAP
            #pragma shader_feature _EMISSION

            // -------------------------------------
            // Particle Keywords
            #pragma shader_feature _ _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON
            #pragma shader_feature _ALPHATEST_ON
            #pragma shader_feature _ _COLOROVERLAY_ON _COLORCOLOR_ON _COLORADDSUBDIFF_ON
            #pragma shader_feature _FLIPBOOKBLENDING_ON
            #pragma shader_feature _SOFTPARTICLES_ON
            #pragma shader_feature _FADING_ON
            #pragma shader_feature _DISTORTION_ON

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fog

            #pragma vertex vertParticleUnlit
            #pragma fragment fragParticleUnlit

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Particles.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _SoftParticleFadeParams;
            float4 _CameraFadeParams;
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _BaseColorAddSubDiff;
            half _Cutoff;
            half _DistortionStrengthScaled;
            half _DistortionBlend;
            half _AlphaVerticalDecay;
            CBUFFER_END

            #define SOFT_PARTICLE_NEAR_FADE _SoftParticleFadeParams.x
            #define SOFT_PARTICLE_INV_FADE_DISTANCE _SoftParticleFadeParams.y

            #define CAMERA_NEAR_FADE _CameraFadeParams.x
            #define CAMERA_INV_FADE_DISTANCE _CameraFadeParams.y

            half4 SampleAlbedo(float2 uv, float3 blendUv, half4 color, float4 particleColor, float4 projectedPosition, TEXTURE2D_PARAM(albedoMap, sampler_albedoMap))
            {
                half4 albedo = BlendTexture(TEXTURE2D_ARGS(albedoMap, sampler_albedoMap), uv, blendUv) * color;

                // No distortion Support
                half4 colorAddSubDiff = half4(0, 0, 0, 0);
            #if defined (_COLORADDSUBDIFF_ON)
                colorAddSubDiff = _BaseColorAddSubDiff;
            #endif
                albedo = MixParticleColor(albedo, particleColor, colorAddSubDiff);

                AlphaDiscard(albedo.a, _Cutoff);


                albedo.rgb = AlphaModulate(albedo.rgb, albedo.a);

            #if defined(_SOFTPARTICLES_ON)
                albedo = SOFT_PARTICLE_MUL_ALBEDO(albedo, SoftParticles(SOFT_PARTICLE_NEAR_FADE, SOFT_PARTICLE_INV_FADE_DISTANCE, projectedPosition));
            #endif

             #if defined(_FADING_ON)
                 ALBEDO_MUL *= CameraFade(CAMERA_NEAR_FADE, CAMERA_INV_FADE_DISTANCE, projectedPosition);
             #endif

                return albedo;
            }

            struct AttributesParticle
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            #if defined(_FLIPBOOKBLENDING_ON) && !defined(UNITY_PARTICLE_INSTANCING_ENABLED)
                float4 texcoords : TEXCOORD0;
                float texcoordBlend : TEXCOORD1;
            #else
                float2 texcoords : TEXCOORD0;
            #endif
                float4 tangent : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsParticle
            {
                half4 color                     : COLOR;
                float2 texcoord                 : TEXCOORD0;

                float4 positionWS               : TEXCOORD1;

            #ifdef _NORMALMAP
                half4 normalWS                  : TEXCOORD2;    // xyz: normal, w: viewDir.x
                half4 tangentWS                 : TEXCOORD3;    // xyz: tangent, w: viewDir.y
                half4 bitangentWS               : TEXCOORD4;    // xyz: bitangent, w: viewDir.z
            #else
                half3 normalWS                  : TEXCOORD2;
                half3 viewDirWS                 : TEXCOORD3;
            #endif

            #if defined(_FLIPBOOKBLENDING_ON)
                float3 texcoord2AndBlend        : TEXCOORD5;
            #endif
            #if defined(_SOFTPARTICLES_ON) || defined(_FADING_ON) || defined(_DISTORTION_ON)
                float4 projectedPosition        : TEXCOORD6;
            #endif

                float3 vertexSH                 : TEXCOORD8; // SH
                float4 clipPos                  : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            void InitializeInputData(VaryingsParticle input, half3 normalTS, out InputData output)
            {
                output = (InputData)0;

                output.positionWS = input.positionWS.xyz;

            #ifdef _NORMALMAP
                half3 viewDirWS = half3(input.normalWS.w, input.tangentWS.w, input.bitangentWS.w);
                output.normalWS = TransformTangentToWorld(normalTS,
                    half3x3(input.tangentWS.xyz, input.bitangentWS.xyz, input.normalWS.xyz));
            #else
                half3 viewDirWS = input.viewDirWS;
                output.normalWS = input.normalWS;
            #endif

                output.normalWS = NormalizeNormalPerPixel(output.normalWS);

            #if SHADER_HINT_NICE_QUALITY
                viewDirWS = SafeNormalize(viewDirWS);
            #endif

                output.viewDirectionWS = viewDirWS;

                output.fogCoord = (half)input.positionWS.w;
                output.vertexLighting = half3(0.0h, 0.0h, 0.0h);
                output.bakedGI = SampleSHPixel(input.vertexSH, output.normalWS);
            }

            ///////////////////////////////////////////////////////////////////////////////
            //                  Vertex and Fragment functions                            //
            ///////////////////////////////////////////////////////////////////////////////

            VaryingsParticle vertParticleUnlit(AttributesParticle input)
            {
                VaryingsParticle output = (VaryingsParticle)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.vertex.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normal, input.tangent);

                // position ws is used to compute eye depth in vertFading
                output.positionWS.xyz = vertexInput.positionWS;
                output.positionWS.w = ComputeFogFactor(vertexInput.positionCS.z);
                output.clipPos = vertexInput.positionCS;
                output.color = input.color;

                half3 viewDirWS = GetCameraPositionWS() - vertexInput.positionWS;
            #if !SHADER_HINT_NICE_QUALITY
                viewDirWS = SafeNormalize(viewDirWS);
            #endif

            #ifdef _NORMALMAP
                output.normalWS = half4(normalInput.normalWS, viewDirWS.x);
                output.tangentWS = half4(normalInput.tangentWS, viewDirWS.y);
                output.bitangentWS = half4(normalInput.bitangentWS, viewDirWS.z);
            #else
                output.normalWS = normalInput.normalWS;
                output.viewDirWS = viewDirWS;
            #endif

                output.texcoord = input.texcoords.xy;
            #ifdef _FLIPBOOKBLENDING_ON
                output.texcoord2AndBlend.xy = input.texcoords.zw;
                output.texcoord2AndBlend.z = input.texcoordBlend;
            #endif

            #if defined(_SOFTPARTICLES_ON) || defined(_FADING_ON) || defined(_DISTORTION_ON)
                output.projectedPosition = ComputeScreenPos(vertexInput.positionCS);
            #endif

                return output;
            }

            half4 fragParticleUnlit(VaryingsParticle input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float3 blendUv = float3(0, 0, 0);
            #if defined(_FLIPBOOKBLENDING_ON)
                blendUv = input.texcoord2AndBlend;
            #endif

                float4 projectedPosition = float4(0,0,0,0);
            #if defined(_SOFTPARTICLES_ON) || defined(_FADING_ON) || defined(_DISTORTION_ON)
                projectedPosition = input.projectedPosition;
            #endif

                half4 albedo = SampleAlbedo(uv, blendUv, _BaseColor, input.color, projectedPosition, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap));
                half3 normalTS = SampleNormalTS(uv, blendUv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap));

            #if defined (_DISTORTION_ON)
                albedo.rgb = Distortion(albedo, normalTS, _DistortionStrengthScaled, _DistortionBlend, projectedPosition);
            #endif

            #if defined(_EMISSION)
                half3 emission = BlendTexture(TEXTURE2D_ARGS(_EmissionMap, sampler_EmissionMap), uv, blendUv).rgb * _EmissionColor.rgb;
            #else
                half3 emission = half3(0, 0, 0);
            #endif

                half3 result = albedo.rgb + emission;
                result = saturate(lerp(1, 0, input.positionWS.y/_AlphaVerticalDecay) * result);
                half alpha = saturate(lerp(1, 0, input.positionWS.y/_AlphaVerticalDecay) * albedo.a);
                return half4(result, alpha);
            }

            ENDHLSL
        }
    }
}