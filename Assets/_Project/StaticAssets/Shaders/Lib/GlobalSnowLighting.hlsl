#ifndef BITCRAFT_GLOBAL_SNOW_LIGHTING_INCLUDED
#define BITCRAFT_GLOBAL_SNOW_LIGHTING_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
#include "SnowCoverage.hlsl"
float4 _BitCraftSnowColor;
float4 _BitCraftSnowLook; // lighting saturation, receive shadows
float3 _BitCraftSnowAmbient;
float4 _BitCraftSnowGeometry; // thickness, radius, height variation, enabled
float3 _BitCraftSnowCenter;
TEXTURE2D(_BitCraftSnowPavementMask);
float4 _BitCraftSnowPavementBounds; // minimum offset x/z, inverse size, size (zero disables)

bool BitCraftSnowOnPavement(float3 position)
{
    if (_BitCraftSnowPavementBounds.w == 0) return false;
    // Match HexCoordinates.FromPosition, including cube rounding and C# integer division
    // for negative rows. Small hex radii are 10/3 and (10/3)*sqrt(3)/2.
    float2 p = (position - _BitCraftSnowOrigin).xz;
    float x = p.x / 5.77350269 - p.y / 10.0;
    float y = -p.x / 5.77350269 - p.y / 10.0;
    float3 cube = float3(x, y, -x-y);
    float3 cell = round(cube);
    if (cell.x + cell.y + cell.z != 0)
    {
        float3 error = abs(cube - cell);
        if (error.x > error.y && error.x > error.z) cell.x = -cell.y - cell.z;
        else if (error.z > error.y) cell.z = -cell.x - cell.y;
    }
    float2 offset = float2(cell.x + trunc(cell.z / 2), cell.z);
    float2 pixel = offset - _BitCraftSnowPavementBounds.xy;
    if (any(pixel < 0) || any(pixel >= _BitCraftSnowPavementBounds.w)) return false;
    // Shared point sampler: FlatKit and grass forward passes are close to the D3D11 limit of 16 samplers.
    float2 pavement = SAMPLE_TEXTURE2D_LOD(_BitCraftSnowPavementMask, sampler_PointClamp,
        (pixel + 0.5) * _BitCraftSnowPavementBounds.z, 0).rg;
    return pavement.x > 0.5 && abs(position.y - pavement.y) < 2.5;
}

half BitCraftSnowReferenceLight(Light light)
{
    half3 reference = _BitCraftSnowAmbient + light.color * saturate(light.direction.y);
    return max(0, dot(reference, half3(0.2126, 0.7152, 0.0722)));
}
half3 BitCraftSnowLit(half3 normal, Light light)
{
    if (_BitCraftSnowLook.y < 0.5) light.shadowAttenuation = 1;
    // Shared environment lighting, independent of whichever renderer/probe last set unity_SH.
    half3 lighting = _BitCraftSnowAmbient + light.color * saturate(dot(normal, light.direction)) * light.shadowAttenuation;
    half luminance = dot(lighting, half3(0.2126, 0.7152, 0.0722));
    lighting = lerp(luminance.xxx, lighting, _BitCraftSnowLook.x);
    half fill = max(0, _BitCraftSnowParameters.y - BitCraftSnowReferenceLight(light));
    return _BitCraftSnowColor.rgb * max(lighting + fill, half3(0.01, 0.01, 0.01)) * _BitCraftSnowParameters.z;
}
// Ground decals keep their mesh and cutout; only their colour follows the snow on the ground beneath them.
half3 BitCraftSnowGroundDecal(half3 color, float3 position, Light light)
{
    float snow = BitCraftSnowOnPavement(position) ? 0 : BitCraftGroundSnow(position) * saturate(_BitCraftSnowParameters.x);
    return lerp(color, BitCraftSnowLit(half3(0, 1, 0), light), snow);
}
float BitCraftSnowGeometryFade(float3 position)
{
    return (1 - smoothstep(_BitCraftSnowGeometry.y * 0.7, _BitCraftSnowGeometry.y,
        distance(position.xz, _BitCraftSnowCenter.xz))) * saturate(_BitCraftSnowParameters.x);
}
#endif
