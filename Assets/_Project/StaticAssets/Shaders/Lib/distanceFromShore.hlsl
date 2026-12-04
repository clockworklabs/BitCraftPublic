#ifndef DISTANCE_FROM_SHORE_INCLUDED
#define DISTANCE_FROM_SHORE_INCLUDED

#include "HexCoordinatesUtil.hlsl"
#include "Conditionals.hlsl"
#include "Assets/_Project/StaticAssets/Shaders/Lib/SampleHexHeightMap.hlsl"

// return distance in [0,1] range, where 1 means more than 1 full hexagon away from the shore
void distanceFromShore_float(float3 samplePosition, out float distance) {
    // default distance
    distance = 1;

    // current coordinates
    float2 coordinates = positionToCoordinates(samplePosition);

    // check neighbors that are above water
    for (int i = 0; i != 6; ++i) {
        float2 neighbor = coordinates + neighborOffsets[i];
        float2 offset = toOffset(neighbor);
        float2 uv = terrainMapUV(offset, _HexHeightMap_TexelSize.xy);

        half value = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, sampler_HexHeightMap, float4(uv, 0, 0), 0).x * terrainMapValid(offset, _HexHeightMap_TexelSize.xy);
        int ivalue = value * 65535;
        int elevation = -(ivalue & 32768) + (ivalue & ~32768);

        half tvalue = SAMPLE_TEXTURE2D_LOD(_HexTerrainHeightMap, sampler_HexTerrainHeightMap, float4(uv, 0, 0), 0).x * terrainMapValid(offset, _HexHeightMap_TexelSize.xy);
        int tivalue = tvalue * 65535;
        int televation = -(tivalue & 32768) + (tivalue & ~32768);

        if (televation >= elevation) {
            distance = min(distance, distanceFromBorder(samplePosition.xz, neighbor) / (outerRadius * 2));
        }
    }
}

#endif