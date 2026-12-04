#include "HexCoordinatesUtil.hlsl"

float3 _FloatingOriginOffset;

void GetChunkExploredFade_float(
    float3 worldPos,
    Texture2D tex,
    float fadeSizeWorld,
    out float fadeAlpha
)
{
    float3 offsetPos = worldPos - _FloatingOriginOffset;

    float2 chunkSizeWorld = float2(32.0 * 2.0 * innerRadius, 32.0 * 0.75 * 2.0 * outerRadius);
    float2 chunkXY = offsetPos.xz / chunkSizeWorld + float2(0.25 / 32.0, 0.5 / 32.0);
    float2 chunkFrac = frac(chunkXY);
    int2 coord = int2(chunkXY);

    float center = tex.Load(int3(coord, 0)).r;
    if (center < 0.5)
    {
        fadeAlpha = 0.0;
        return;
    }

    // Cardinal neighbors
    float eXp = tex.Load(int3(coord + int2( 1,  0), 0)).r;
    float eXn = tex.Load(int3(coord + int2(-1,  0), 0)).r;
    float eYp = tex.Load(int3(coord + int2( 0,  1), 0)).r;
    float eYn = tex.Load(int3(coord + int2( 0, -1), 0)).r;

    // Diagonal neighbors
    float eNE = tex.Load(int3(coord + int2( 1,  1), 0)).r;
    float eNW = tex.Load(int3(coord + int2(-1,  1), 0)).r;
    float eSE = tex.Load(int3(coord + int2( 1, -1), 0)).r;
    float eSW = tex.Load(int3(coord + int2(-1, -1), 0)).r;

    float fade = 1.0;

    // Cardinal fades
    if (eXp < 0.5)
        fade = min(fade, saturate((1.0 - chunkFrac.x) * chunkSizeWorld.x / fadeSizeWorld));
    if (eXn < 0.5)
        fade = min(fade, saturate(chunkFrac.x * chunkSizeWorld.x / fadeSizeWorld));
    if (eYp < 0.5)
        fade = min(fade, saturate((1.0 - chunkFrac.y) * chunkSizeWorld.y / fadeSizeWorld));
    if (eYn < 0.5)
        fade = min(fade, saturate(chunkFrac.y * chunkSizeWorld.y / fadeSizeWorld));

    // Diagonal fades – proper circular falloff from corner
    if (eNE < 0.5)
    {
        float2 local = float2(1.0 - chunkFrac.x, 1.0 - chunkFrac.y);
        fade = min(fade, saturate(length(local * chunkSizeWorld) / fadeSizeWorld));
    }
    if (eNW < 0.5)
    {
        float2 local = float2(chunkFrac.x, 1.0 - chunkFrac.y);
        fade = min(fade, saturate(length(local * chunkSizeWorld) / fadeSizeWorld));
    }
    if (eSE < 0.5)
    {
        float2 local = float2(1.0 - chunkFrac.x, chunkFrac.y);
        fade = min(fade, saturate(length(local * chunkSizeWorld) / fadeSizeWorld));
    }
    if (eSW < 0.5)
    {
        float2 local = float2(chunkFrac.x, chunkFrac.y);
        fade = min(fade, saturate(length(local * chunkSizeWorld) / fadeSizeWorld));
    }

    fadeAlpha = fade;
}
