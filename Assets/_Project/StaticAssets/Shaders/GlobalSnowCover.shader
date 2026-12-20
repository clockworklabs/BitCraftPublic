Shader "Hidden/BitCraft/Global Snow Cover"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
    #include "Assets/_Project/StaticAssets/Shaders/Lib/GlobalSnowLighting.hlsl"
    #include "Assets/_Project/StaticAssets/Shaders/Lib/HexCoordinatesUtil.hlsl"
    TEXTURE2D(_HexTerrainHeightMap);
    SAMPLER(sampler_HexTerrainHeightMap);
    float4 _BitCraftSnowTerrainSize;
    float4 _SnowSettings;
    float4 _SnowLighting; // minimum open-snow light, overall brightness, fog lighting response
    float _SnowDistance;
    float3 _FloatingOriginOffset;
    float4 _WinterFogColor, _WinterFogSettings, _WinterFogCenter;
    float4 _SnowImprintSettings; // current time, lifetime, strength, ground tolerance
    TEXTURE2D_X(_SnowExclusionMask);
    SAMPLER(sampler_SnowExclusionMask);

    struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
    Varyings Vert(uint id : SV_VertexID)
    {
        Varyings o;
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionCS = GetFullScreenTriangleVertexPosition(id);
        return o;
    }
    float3 WorldPosition(float2 uv, float depth)
    {
        #if !UNITY_REVERSED_Z
            depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
        #endif
        return ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
    }
    bool IsSky(float depth)
    {
        #if UNITY_REVERSED_Z
            return depth <= 0.000001;
        #else
            return depth >= 0.999999;
        #endif
    }
    float EyeDepth(float depth)
    {
        if (unity_OrthoParams.w < 0.5) return LinearEyeDepth(depth, _ZBufferParams);
        #if UNITY_REVERSED_Z
            depth = 1 - depth;
        #endif
        return lerp(_ProjectionParams.y, _ProjectionParams.z, depth);
    }
    // Main light, with shadows when the pass enables _SNOW_SHADOWS.
    Light SnowMainLight(float2 uv, float3 position)
    {
        #if defined(_SNOW_SHADOWS)
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                return GetMainLight(float4(uv, 0, 1));
            #else
                return GetMainLight(TransformWorldToShadowCoord(position));
            #endif
        #else
            return GetMainLight();
        #endif
    }
    float SnowSurfaceMask(float3 position, float upNormal)
    {
        // Full winter retains the previous look and needs no height-map lookup.
        if (_BitCraftSnowStage.x >= 1 && _BitCraftSnowStage.z >= 1 && abs(_BitCraftSnowStage.w - _SnowSettings.y) < 0.0001)
            return smoothstep(_SnowSettings.y, _SnowSettings.y + _SnowSettings.z, upNormal);
        float2 offset = toOffset(positionToCoordinates(position - _BitCraftSnowOrigin));
        if (_BitCraftSnowTerrainSize.z == 0 || terrainMapValid(offset, _BitCraftSnowTerrainSize.xy) == 0) return 0;
        float raw = SAMPLE_TEXTURE2D_LOD(_HexTerrainHeightMap, sampler_HexTerrainHeightMap,
            terrainMapUV(offset, _BitCraftSnowTerrainSize.xy), 0).r;
        int encoded = (int)round(raw * 65535.0);
        float height = -(encoded & 32768) + (encoded & 32767);
        // Tight tolerance keeps low bushes and building foundations out of the ground preset.
        bool ground = abs(position.y - height) < 0.15;
        float area = ground ? _BitCraftSnowStage.x : _BitCraftSnowStage.z;
        float minimumUp = ground ? _SnowSettings.y : _BitCraftSnowStage.w;
        return BitCraftSnowPatch(position, area) * smoothstep(minimumUp, minimumUp + _SnowSettings.z, upNormal);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Snow Cover"
            ZWrite Off ZTest Always Cull Off
            // Geometry snow already shades using interpolated normals. Do not flatten it
            // with a second depth-reconstructed, per-triangle lighting calculation.
            Stencil { Ref 0 ReadMask 192 Comp Equal Pass Keep }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _SNOW_FAST_NORMALS
            #pragma multi_compile_local_fragment _ _SNOW_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(uv);
                float3 position = WorldPosition(uv, depth);
                // Derivatives must run before divergent early-outs.
                #if defined(_SNOW_FAST_NORMALS)
                    float3 dx = ddx(position), dy = ddy(position);
                #else
                    float2 texel = rcp(_ScaledScreenParams.xy);
                    float2 leftUV = saturate(uv - float2(texel.x, 0));
                    float2 rightUV = saturate(uv + float2(texel.x, 0));
                    float2 downUV = saturate(uv - float2(0, texel.y));
                    float2 upUV = saturate(uv + float2(0, texel.y));
                    float l = SampleSceneDepth(leftUV), r = SampleSceneDepth(rightUV);
                    float d = SampleSceneDepth(downUV), u = SampleSceneDepth(upUV);
                    float3 dx = abs(l - depth) < abs(r - depth)
                        ? position - WorldPosition(leftUV, l) : WorldPosition(rightUV, r) - position;
                    float3 dy = abs(d - depth) < abs(u - depth)
                        ? position - WorldPosition(downUV, d) : WorldPosition(upUV, u) - position;
                #endif
                if (IsSky(depth)) return 0;
                if (BitCraftSnowOnPavement(position)) return 0;
                if (SAMPLE_TEXTURE2D_X(_SnowExclusionMask, sampler_SnowExclusionMask, uv).r > 0.5) return 0;
                float distanceFade = 1 - smoothstep(_SnowDistance * 0.8, _SnowDistance, distance(position, _WorldSpaceCameraPos));
                if (distanceFade <= 0) return 0;
                float3 n = cross(dx, dy);
                n *= rsqrt(max(dot(n, n), 1e-12));
                if (dot(n, GetWorldSpaceNormalizeViewDir(position)) < 0) n = -n;
                float amount = saturate(_SnowSettings.x);
                float mask = SnowSurfaceMask(position, n.y) * amount * distanceFade;
                Light light = SnowMainLight(uv, position);
                half3 color = BitCraftSnowLit(n, light);
                return half4(color, mask);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Exclude Actors And Deployables"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MaskVert
            #pragma fragment MaskFrag
            struct MaskInput { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct MaskVaryings { float4 positionCS : SV_POSITION; float eyeDepth : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            MaskVaryings MaskVert(MaskInput input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                MaskVaryings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 position = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(position);
                o.eyeDepth = -TransformWorldToView(position).z;
                return o;
            }
            half4 MaskFrag(MaskVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = EyeDepth(SampleSceneDepth(uv));
                // Hidden actors must not mask snow on the surface in front of them.
                clip(0.08 - abs(sceneDepth - input.eyeDepth));
                return 1;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Winter Distance Fog"
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FogFrag
            half4 FogFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(uv);
                float fog = _WinterFogSettings.z;
                if (!IsSky(depth))
                {
                    float3 position = WorldPosition(uv, depth);
                    float distanceToPlayer = length(position.xz - _WinterFogCenter.xz);
                    float extinction = max(0, distanceToPlayer - _WinterFogSettings.x) * _WinterFogSettings.y;
                    fog *= 1 - exp2(-extinction * 1.442695);
                }
                half snowLight = max(_SnowLighting.x, BitCraftSnowReferenceLight(GetMainLight())) * _SnowLighting.y;
                half fogLight = lerp(1, saturate(snowLight), _SnowLighting.z);
                return half4(_WinterFogColor.rgb * fogLight, fog);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Snow Boot Impressions"
            ZWrite Off ZTest Always Cull Off
            // Skip snow-free resources and terrain grass, which mark themselves with stencil bit 64.
            Stencil { Ref 0 ReadMask 64 Comp Equal Pass Keep }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ImprintVert
            #pragma fragment ImprintFrag
            #pragma multi_compile_local_fragment _ _SNOW_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct ImprintInput
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 born : TEXCOORD1;
                float3 style : TEXCOORD2; // strength, wheel/foot, ground tolerance
            };
            struct ImprintVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fade : TEXCOORD3;
                float2 imprint : TEXCOORD4;
            };
            ImprintVaryings ImprintVert(ImprintInput input)
            {
                ImprintVaryings o;
                // The combined mesh stores world-space vertices, shifted with the floating origin.
                o.positionWS = input.position;
                o.positionCS = TransformWorldToHClip(input.position);
                o.normalWS = input.normal;
                o.uv = input.uv;
                float age = _SnowImprintSettings.x - input.born.x;
                o.fade = (1 - smoothstep(input.born.y * 0.5, input.born.y, age)) * input.style.x;
                o.imprint = input.style.yz;
                return o;
            }
            half4 ImprintFrag(ImprintVaryings input) : SV_Target
            {
                clip(input.fade - 0.001);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(uv);
                if (IsSky(depth)) discard;
                if (SAMPLE_TEXTURE2D_X(_SnowExclusionMask, sampler_SnowExclusionMask, uv).r > 0.5) discard;
                float3 position = WorldPosition(uv, depth);
                // The decal only reaches the ground where it was placed, never a wall or actor in front.
                if (BitCraftSnowOnPavement(position)) discard;
                clip(input.imprint.y - abs(dot(position - input.positionWS, input.normalWS)));
                float2 p = input.uv * 2 - 1;
                float width = lerp(0.58, 0.95, smoothstep(-0.6, 0.1, p.y));
                // Wheel segments stay open at both ends so successive quads form continuous ruts.
                float shape = input.imprint.x > 0.5 ? p.x*p.x : (p.x / width) * (p.x / width) + p.y * p.y;
                clip(1.08 - shape);
                float depression = 1 - smoothstep(0.55, 0.9, shape);
                float rim = smoothstep(0.65, 0.9, shape) * (1 - smoothstep(0.9, 1.08, shape));
                float cover = BitCraftGroundSnow(position) * smoothstep(_SnowSettings.y, _SnowSettings.y + _SnowSettings.z, input.normalWS.y) * _SnowSettings.x;
                cover *= 1 - smoothstep(_SnowDistance * 0.8, _SnowDistance, distance(position, _WorldSpaceCameraPos));
                Light light = SnowMainLight(uv, position);
                half3 color = BitCraftSnowLit(input.normalWS, light);
                color *= lerp(1.12, 0.52, depression);
                return half4(color, max(depression * 0.85, rim * 0.5) * input.fade * cover);
            }
            ENDHLSL
        }
    }
}
