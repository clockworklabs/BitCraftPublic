#ifndef WORLD_POSITION_DISPLACEMENT_INCLUDED
#define WORLD_POSITION_DISPLACEMENT_INCLUDED

#include "../Lib/HexCoordinatesUtil.hlsl"

int getElevation(SamplerState s, float2 offsetCoordinates)
{
    float2 uv = terrainMapUV(offsetCoordinates, _HexHeightMap_TexelSize.xy);
    half value = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, s, float4(uv, 0, 0), 0).x * terrainMapValid(offsetCoordinates, _HexHeightMap_TexelSize.xy); // Convert unsigned to signed 2's complement
    int ivalue = value * 65535;
    int elevation = -(ivalue & 32768) + (ivalue & ~32768);
    
    return elevation;
}

float3 getWorldPosition(SamplerState s, float2 offsetCoordinates)
{
    float2 hexCoordinates = fromOffset(offsetCoordinates);
    float2 worldPosition2D = coordinatesToPosition(hexCoordinates);
    int elevation = getElevation(s, offsetCoordinates);
    
    return float3(worldPosition2D.x, elevation, worldPosition2D.y);
}

void sampleHexHeightMap_float(float3 objectPosition, float3 samplePosition, SamplerState s, out float3 position, out float3 normal)
{
    float2 hexCoordinates = positionToCoordinates(samplePosition);
    float2 offsetCoordinates = toOffset(hexCoordinates);
    int elevation = getElevation(s, offsetCoordinates);
    float3 worldPos3D = float3(samplePosition.x, elevation, samplePosition.z);
    float3 crossProductTotal = float3(0, 0, 0);
    
    for (int i = 0; i < 6; i++)
    {
        float2 neighbor1 = offsetCoordinates + neighborOffsets[i];
        float2 neighbor2 = offsetCoordinates + neighborOffsets[i == 5 ? 0 : i + 1];
        float3 vertex1 = getWorldPosition(s, neighbor1);
        float3 vertex2 = getWorldPosition(s, neighbor2);
        
        crossProductTotal += normalize(cross(vertex1 - worldPos3D, vertex2 - worldPos3D));
    }
    
    position = float3(objectPosition.x, elevation, objectPosition.z);
    normal = crossProductTotal / 6;
}

float sampleWaterHeightMap_float(float3 samplePosition, SamplerState s)
{
    float2 coordinates = positionToCoordinates(samplePosition);
    float2 offset = toOffset(coordinates);
    float2 uv = terrainMapUV(offset, _HexHeightMap_TexelSize.xy);
    half value = SAMPLE_TEXTURE2D_LOD(_HexHeightMap, s, float4(uv, 0, 0), 0).x * terrainMapValid(offset, _HexHeightMap_TexelSize.xy); // Convert unsigned to signed 2's complement
    int ivalue = value * 65535;
    return -(ivalue & 32768) + (ivalue & ~32768);
}

#endif