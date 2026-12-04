#ifndef WORLD_POSITION_DISPLACEMENT_INCLUDED
#define WORLD_POSITION_DISPLACEMENT_INCLUDED

#include "../Lib/HexCoordinatesUtil.hlsl"

void sampleHexHeightMap_float(float3 objectPosition, float3 samplePosition, float4 UV, SamplerState s, out float3 position, out float3 normal) {
    float2 coordinates = positionToCoordinates(samplePosition);
    float2 offset = toOffset(coordinates);
    float2 uv = terrainMapUV(offset, _HexHeightMap_TexelSize.xy);
    half value = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, s, float4(uv, 0, 0), 0).x * terrainMapValid(offset, _HexHeightMap_TexelSize.xy); // Convert unsigned to signed 2's complement
    int ivalue = value * 65535;
    int elevation = -(ivalue & 32768) + (ivalue & ~32768);

    float3 n1vertex = float3(UV.x, 0, UV.y);
    float2 neighbor1 = positionToCoordinates(n1vertex - objectPosition + samplePosition);
    float2 offset1 = toOffset(neighbor1);
    float2 uv1 = terrainMapUV(offset1, _HexHeightMap_TexelSize.xy);
    half value1 = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, s, float4(uv1, 0, 0), 0).x * terrainMapValid(offset1, _HexHeightMap_TexelSize.xy);
    int ivalue1 = value1 * 65535;
    int elevation1 = -(ivalue1 & 32768) + (ivalue1 & ~32768);

    float3 n2vertex = float3(UV.z, 0, UV.w);
    float2 neighbor2 = positionToCoordinates(n2vertex - objectPosition + samplePosition);
    float2 offset2 = toOffset(neighbor2);
    float2 uv2 = terrainMapUV(offset2, _HexHeightMap_TexelSize.xy);
    half value2 = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, s, float4(uv2, 0, 0), 0).x * terrainMapValid(offset2, _HexHeightMap_TexelSize.xy);
    int ivalue2 = value2 * 65535;
    int elevation2 = -(ivalue2 & 32768) + (ivalue2 & ~32768);

    position = float3(objectPosition.x, elevation, objectPosition.z);
    n1vertex.y = elevation1;
    n2vertex.y = elevation2;

    normal = normalize(cross(n1vertex - position, n2vertex - position));
}

float sampleWaterHeightMap_float(float3 samplePosition, SamplerState s) {
    float2 coordinates = positionToCoordinates(samplePosition);
    float2 offset = toOffset(coordinates);
    float2 uv = terrainMapUV(offset, _HexHeightMap_TexelSize.xy);
    half value = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, s, float4(uv, 0, 0), 0).x * terrainMapValid(offset, _HexHeightMap_TexelSize.xy); // Convert unsigned to signed 2's complement
    int ivalue = value * 65535;
    return -(ivalue & 32768) + (ivalue & ~32768);
}

#endif