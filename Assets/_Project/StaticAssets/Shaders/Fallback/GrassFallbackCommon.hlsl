// Shared by the passes of "BitCraft/Fallback/Stylized Grass". See StylizedGrassFallback.shader.
#ifndef BITCRAFT_GRASS_FALLBACK_COMMON
#define BITCRAFT_GRASS_FALLBACK_COMMON

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor, _HueVariation;
    half _Cutoff, _UseHexTerrainColor, _ColorMapStrength, _ColorMapHeight, _OcclusionStrength, _VertexDarkening;
    half _TranslucencyDirect, _FadeOut;
    half _WindAmbientStrength, _WindSpeed, _WindVertexRand, _WindObjectRand, _WindSwinging;
    float4 _WindDirection;
CBUFFER_END

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

float Hash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

// Simple ambient sway. The vertex colour's red channel masks bending (0 at the root, 1 at the tip).
float3 ApplyWind(float3 positionWS, float mask)
{
    float3 objectPos = TransformObjectToWorld(float3(0, 0, 0));
    float objectRand = Hash13(floor(objectPos * 10)) * _WindObjectRand;
    float vertexRand = Hash13(positionWS * 7.3) * _WindVertexRand * 0.25;
    float phase = _Time.y * _WindSpeed + objectRand * 6.2831 + vertexRand + dot(positionWS.xz, float2(0.13, 0.17));
    float sway = sin(phase) * (1 - _WindSwinging) + sin(phase * 2.3) * _WindSwinging;
    float3 dir = normalize(float3(_WindDirection.x, 0, _WindDirection.z) + float3(1e-4, 0, 0));
    return positionWS + dir * sway * _WindAmbientStrength * mask * 0.5;
}

half SampleGrassAlpha(float2 uv)
{
    return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
}

#endif
