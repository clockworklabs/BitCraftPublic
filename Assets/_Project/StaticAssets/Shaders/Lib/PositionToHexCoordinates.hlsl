#ifndef POSITION_TO_HEX_COORDINATES_INCLUDED
#define POSITION_TO_HEX_COORDINATES_INCLUDED

#include "HexCoordinatesUtil.hlsl"

void positionToHexCoordinates_float(float3 worldPos, out float2 coordinates) {
  coordinates = positionToCoordinates(worldPos);
}

#endif