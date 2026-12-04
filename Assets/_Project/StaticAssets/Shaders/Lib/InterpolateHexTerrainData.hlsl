#ifndef INTERPOLATED_TERRAIN_VALUES_INCLUDED
#define INTERPOLATED_TERRAIN_VALUES_INCLUDED

#include "HexCoordinatesUtil.hlsl"

void interpolateHexTerrainData_float(float3 samplePosition, Texture2D<float4> dataTexture, float2 texelSize, SamplerState s, out float4 output) {
    float3 coordinatesW;
    float3 neighbor1W;
    float3 neighbor2W;

    interpolatedWeights(samplePosition, coordinatesW, neighbor1W, neighbor2W);

    float2 offset = toOffset(coordinatesW.xy);
    float2 uv = (offset + 0.5) * texelSize.xy;
    float4 value = SAMPLE_TEXTURE2D_LOD(dataTexture, s, float4(uv, 0, 0), 0);

    float2 offset1 = toOffset(neighbor1W.xy);
    float2 uv1 = (offset1 + 0.5) * texelSize.xy;
    float4 value1 = SAMPLE_TEXTURE2D_LOD(dataTexture, s, float4(uv1, 0, 0), 0);

    float2 offset2 = toOffset(neighbor2W.xy);
    float2 uv2 = (offset2 + 0.5) * texelSize.xy;
    float4 value2 = SAMPLE_TEXTURE2D_LOD(dataTexture, s, float4(uv2, 0, 0), 0);

    output = (value * coordinatesW.z + value1 * neighbor1W.z + value2 * neighbor2W.z) / (coordinatesW.z + neighbor1W.z + neighbor2W.z);
}

#endif