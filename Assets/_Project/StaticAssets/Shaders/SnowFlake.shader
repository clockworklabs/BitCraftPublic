Shader "BitCraft/Particles/Snow Flake"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            // Cloud box around the player (centre, half size), the world-fixed field offset (wind and fall), per-flake
            // size range, colour and the number of flakes shown. Set per frame by GlobalSnowController.
            float3 _SnowCloudCenter, _SnowCloudSize, _SnowFlakePhase;
            float2 _SnowFlakeSize;
            half4 _SnowFlakeColor;
            float _SnowFlakeCount;
            // positionOS: unit field position shared by the quad's four vertices. uv: quad corner. flake: size
            // variation and flake index.
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 flake : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float eyeDepth : TEXCOORD1; float fog : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                // Wrap the world-fixed flake field into the box, so flakes stay put in the world as the player moves
                // and re-enter on the far side, without any CPU simulation.
                float3 boxSize = max(_SnowCloudSize * 2, 0.01);
                float3 boxMin = _SnowCloudCenter - _SnowCloudSize;
                float3 field = input.positionOS.xyz * boxSize + _SnowFlakePhase - boxMin;
                float3 center = boxMin + field - floor(field / boxSize) * boxSize;
                // Cheap flutter replaces the particle system's CPU noise simulation.
                center.x += sin(_Time.y * 1.3 + center.y * 0.35 + center.z * 0.08) * 0.3;
                center.z += sin(_Time.y * 0.9 + center.y * 0.27 + center.x * 0.06) * 0.22;
                // Camera-facing quad; flakes past the active count collapse to a point and draw nothing.
                float flakeSize = input.flake.y < _SnowFlakeCount ? lerp(_SnowFlakeSize.x, _SnowFlakeSize.y, input.flake.x) : 0;
                float2 corner = (input.uv * 2 - 1) * (flakeSize * 0.5);
                float3 position = center + UNITY_MATRIX_V[0].xyz * corner.x + UNITY_MATRIX_V[1].xyz * corner.y;
                o.positionCS = TransformWorldToHClip(position);
                o.eyeDepth = -TransformWorldToView(position).z;
                o.uv = input.uv;
                o.color = _SnowFlakeColor;
                float3 edge = saturate((_SnowCloudSize - abs(center - _SnowCloudCenter)) / max(_SnowCloudSize * 0.15, 0.01));
                o.color.a *= min(edge.x, min(edge.y, edge.z));
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float alpha = 1 - smoothstep(0.15, 1, dot(p, p));
                float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS));
                float sceneEyeDepth = LinearEyeDepth(depth, _ZBufferParams);
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        depth = 1 - depth;
                    #endif
                    sceneEyeDepth = lerp(_ProjectionParams.y, _ProjectionParams.z, depth);
                }
                alpha *= saturate((sceneEyeDepth - input.eyeDepth) * 2);
                alpha *= smoothstep(0.5, 3, input.eyeDepth);
                return half4(MixFog(input.color.rgb, input.fog), input.color.a * alpha);
            }
            ENDHLSL
        }
    }
}
