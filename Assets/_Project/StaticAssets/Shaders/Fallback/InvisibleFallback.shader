// Draws nothing. Used in the public repository for materials whose original shader comes from a paid package
// and is purely cosmetic (fake light glows, some particle effects, the height-fog volume), so they disappear
// instead of rendering magenta. Remapped at publish time by OpenSource/publish_transform.py.
Shader "BitCraft/Fallback/Invisible"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return float4(2, 2, 2, 1); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
