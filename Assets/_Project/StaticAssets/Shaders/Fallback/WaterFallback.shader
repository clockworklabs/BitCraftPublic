// Open stand-in for the Staggart "Stylized Water 2" shader, used in the public repository where that paid
// package is not included (remapped at publish time by OpenSource/publish_transform.py). Blends the
// material's shallow and deep colours by scene depth, adds a horizon colour at grazing angles and a simple
// sun highlight. No waves, foam or caustics.
Shader "BitCraft/Fallback/Water"
{
    Properties
    {
        [HDR] _BaseColor ("Deep", Color) = (0, 0.44, 0.62, 1)
        [HDR] _ShallowColor ("Shallow", Color) = (0.1, 0.9, 0.89, 0.02)
        [HDR] _HorizonColor ("Horizon", Color) = (0.84, 1, 1, 0.15)
        _DepthVertical ("Vertical Depth", Range(0.01, 8)) = 4
        _DepthExp ("Exponential Blend", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _ShallowColor, _HorizonColor;
                half _DepthVertical, _DepthExp;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float2 uv = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float surfaceDepth = input.screenPos.w;
                half depth = saturate((sceneDepth - surfaceDepth) / _DepthVertical);
                depth = lerp(depth, 1 - exp(-depth * 4), _DepthExp);

                half4 water = lerp(_ShallowColor, _BaseColor, depth);
                float3 normalWS = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(1 - saturate(dot(normalWS, viewDir)), 4);
                water.rgb = lerp(water.rgb, _HorizonColor.rgb, fresnel * _HorizonColor.a);

                Light light = GetMainLight();
                half3 color = water.rgb * (light.color * saturate(dot(normalWS, light.direction)) * 0.5 + 0.5 + SampleSH(normalWS) * 0.5);
                half spec = pow(saturate(dot(normalWS, normalize(light.direction + viewDir))), 256);
                color += light.color * spec;
                color = MixFog(color, input.fogFactor);
                return half4(color, saturate(water.a + fresnel * 0.5 + spec));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
