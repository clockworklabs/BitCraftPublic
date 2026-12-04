#ifndef MAP_INCLUDED
#define MAP_INCLUDED

#include "HexCoordinatesUtil.hlsl"
#include "Conditionals.hlsl"

void Map_float(float3 worldPos, int chunkWidth, int chunkHeight, Texture2D<float4> _ExploredTexture, SamplerState s, out bool missing, out float4 pixelColor)  {
    float2 hexCoordinates = positionToCoordinates(worldPos);
    float2 offset = toOffset(hexCoordinates);
    float2 uv = (offset + 0.5) * _ExploredTexture_TexelSize.xy;

    float4 value = SAMPLE_TEXTURE2D_LOD(_ExploredTexture, s, float4(uv, 0, 0), 0);
	pixelColor = float4(value.x, value.y, value.z, 1);

    float insideBorder = when_gt(uv.x, 0) * when_lt(uv.x, 1) * when_gt(uv.y, 0) * when_lt(uv.y, 1);
    float explored = when_neq(value.w, 0);
    missing = (insideBorder * explored) == 0;
}

#endif