float3 _FloatingOriginOffset;

#include "HexCoordinatesUtil.hlsl"

void GetChunkExplored_float(
    float3 worldPos,
    Texture2D tex,
    out float explored
)
{
    float3 worldPos_offset = worldPos - _FloatingOriginOffset;

    float2 chunkSizeWorld = float2(32 * 2 * innerRadius, 32 * 0.75 * 2 * outerRadius);
    float2 chunkXY = worldPos_offset.xz / chunkSizeWorld + float2(0.25 / 32, 0.5 / 32); 

    explored = tex.Load(int3(chunkXY, 0)).r;
}
