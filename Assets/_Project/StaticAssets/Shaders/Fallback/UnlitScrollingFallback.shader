// Open stand-in for the Ordoss "Selection Bases" effect shaders (claim borders, interior highlights), used
// in the public repository where that paid package is not included (remapped at publish time by
// OpenSource/publish_transform.py). Scrolling tinted texture, additive, faded out beyond _FarDistance.
Shader "BitCraft/Fallback/Unlit Scrolling Additive"
{
    Properties
    {
        [HDR] _TintColor ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
        _ScaleSpeedMainTex ("Scale XY, Speed ZW", Vector) = (1, 1, 0, 0)
        _AlphaMask ("Alpha Mask", 2D) = "white" {}
        _FarDistance ("Far Render Distance", Float) = 500
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                float4 _MainTex_ST, _AlphaMask_ST, _ScaleSpeedMainTex;
                float _FarDistance;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_AlphaMask); SAMPLER(sampler_AlphaMask);

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float fade : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V Vert(A input)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = input.uv;
                o.color = input.color;
                o.fade = saturate((_FarDistance - distance(positionWS, GetCameraPositionWS())) / max(_FarDistance * 0.1, 0.001));
                return o;
            }

            half4 Frag(V input) : SV_Target
            {
                float2 uv = TRANSFORM_TEX(input.uv, _MainTex) * _ScaleSpeedMainTex.xy + _ScaleSpeedMainTex.zw * _Time.y;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _TintColor * input.color;
                c.a *= SAMPLE_TEXTURE2D(_AlphaMask, sampler_AlphaMask, TRANSFORM_TEX(input.uv, _AlphaMask)).r * input.fade;
                return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
