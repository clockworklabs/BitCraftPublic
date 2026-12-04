#ifndef WATER_DEPTH_INCLUDED
#define WATER_DEPTH_INCLUDED

#include "HexCoordinatesUtil.hlsl"

void WaterDepth_float(float3 worldPos, Texture2D<float4> _DataTexture, out float Depth) {
    float2 coordinates = positionToCoordinates(worldPos);
    float2 offset = toOffset(coordinates);
    float2 uv = (offset + 0.5) * _DataTexture_TexelSize.xy;

    float4 data = SAMPLE_TEXTURE2D_LOD(_DataTexture, sampler_DataTexture, float4(uv, 0, 0), 0) * 255;
    float elevation = data.x;
    float waterLevel = data.z;
    Depth = (waterLevel - 0.5) - elevation;
}

#endif