Shader "BitCraft/Weather/Geometry Snow"
{
    SubShader
    {
        // Last opaque queue makes the stencil marker belong only to visible snow pixels.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="AlphaTest+50" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/_Project/StaticAssets/Shaders/Lib/GlobalSnowLighting.hlsl"
        struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float fade : TEXCOORD1; float3 normalWS : TEXCOORD2; };
        Varyings Vert(Attributes input)
        {
            Varyings o;
            float3 position = TransformObjectToWorld(input.positionOS);
            o.fade = BitCraftSnowGeometryFade(position) * input.uv.x * BitCraftGroundSnow(position);
            float mound = lerp(1 - _BitCraftSnowGeometry.z, 1 + _BitCraftSnowGeometry.z,
                BitCraftSnowPatchNoise((position - _BitCraftSnowOrigin).xz * 0.35));
            // The ground blanket slopes down continuously at paving boundaries.
            position.y += _BitCraftSnowGeometry.x * o.fade * mound;
            o.positionWS = position;
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.positionCS = TransformWorldToHClip(position);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Snow Geometry"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite On
            // Match the thin layer's coverage compositing instead of switching to opaque white.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            // Bit 7 is reserved for this forward-rendered snow. Existing outlines use bit 0.
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                if (dot(normal, GetWorldSpaceNormalizeViewDir(input.positionWS)) < 0) normal = -normal;
                clip(input.fade - 0.002);
                if (BitCraftSnowOnPavement(input.positionWS)) discard;
                clip(BitCraftGroundSnow(input.positionWS) - 0.002);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadow = float4(GetNormalizedScreenSpaceUV(input.positionCS), 0, 1);
                #else
                    float4 shadow = TransformWorldToShadowCoord(input.positionWS);
                #endif
                return half4(BitCraftSnowLit(normal, GetMainLight(shadow)), saturate(_BitCraftSnowParameters.x));
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Varyings input) : SV_Target
            {
                clip(input.fade - 0.002);
                if (BitCraftSnowOnPavement(input.positionWS)) discard;
                clip(BitCraftGroundSnow(input.positionWS) - 0.002);
                return 0;
            }
            ENDHLSL
        }
    }
}
