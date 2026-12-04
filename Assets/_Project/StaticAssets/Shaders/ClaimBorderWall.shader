// Claim border drawn as a translucent vertical wall in a plain color, fading out towards the top.
Shader "BitCraft/ClaimBorderWall"
{
    Properties
    {
        _Color("Color", Color) = (1, 1, 1, 1)
        _BaseOpacity("Base Opacity", Range(0, 1)) = 0.4
        _FadePower("Height Fade Power", Range(0.1, 8)) = 1.5

        // Set by BorderRenderer for distance culling
        _FarDistance("Far Render Distance", Float) = 500
        _PlayerPosition("Player Position", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+50"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BorderWall"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _BaseOpacity;
                half _FadePower;
                float _FarDistance;
                float4 _PlayerPosition;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float height : TEXCOORD0;
                float distanceFromPlayer : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.height = input.uv.y;
                output.distanceFromPlayer = length(positionWS.xz - _PlayerPosition.xz);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                if (input.distanceFromPlayer > _FarDistance)
                {
                    discard;
                }

                float fade = pow(1.0 - saturate(input.height), _FadePower);

                half alpha = _Color.a * _BaseOpacity * fade;
                half3 color = MixFog(_Color.rgb, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
