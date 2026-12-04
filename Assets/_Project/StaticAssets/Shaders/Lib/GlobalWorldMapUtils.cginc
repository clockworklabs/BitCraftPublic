// GlobalWorldMapUtils.cginc

#ifndef HEX_COORD_UTIL
#define HEX_COORD_UTIL
#include <HLSLSupport.cginc>
#include "UnityCG.cginc"

// world → axial
inline float2 WorldToHex(float2 position, float hexSize, float2 worldScale, float2 worldOffset, float3 floatingOriginOffset)
{
    position -= floatingOriginOffset.xz + worldOffset;
    position.x -= hexSize;
    position.y -= hexSize * 1.5;

    position.x *= worldScale.x;
    position.y *= worldScale.y;

    float outerRadius = hexSize;
    float innerRadius = hexSize * 0.866025404; // sqrt(3)/2

    float x = position.x / (innerRadius * 2.0);
    float y = -x;
    float offset = position.y / (outerRadius * 3.0);
    x -= offset;
    y -= offset;

    float iX = round(x);
    float iY = round(y);
    float iZ = round(-x - y);

    if (iX + iY + iZ != 0.0)
    {
        float dX = abs(x - iX);
        float dY = abs(y - iY);
        float dZ = abs(-x - y - iZ);

        if (dX > dY && dX > dZ)
            iX = -iY - iZ;
        else if (dZ > dY)
            iZ = -iX - iY;
    }
    return float2(iX, iZ);
}

inline float2 HexToWorld(float2 hex, float hexSize, float2 worldScale, float2 worldOffset, float3 floatingOriginOffset)
{
    float outerRadius = hexSize;
    float innerRadius = hexSize * 0.866025404; // sqrt(3)/2

    // Convert axial (q, r) to world coordinates
    float x = innerRadius * 2.0 * (hex.x + hex.y * 0.5);
    float y = outerRadius * 1.5 * hex.y;

    // Apply world scale
    x /= worldScale.x;
    y /= worldScale.y;

    // Apply offsets
    x += hexSize;
    y += hexSize * 1.5;
    x += floatingOriginOffset.x + worldOffset.x;
    y += floatingOriginOffset.z + worldOffset.y;

    return float2(x, y);
}

// axial → offset for sampling a grid‐texture
inline float2 HexToOffset(float2 hex)
{
    return float2(hex.x + trunc(hex.y / 2), hex.y * 0.866025404);
}

// axial → world‐space center of hex
inline float2 AxialToWorldT(float2 axial, float _HexSize)
{
    float inner = _HexSize * 0.866025404;
    return float2((axial.x + axial.y * 0.5) * (inner * 2.0),
                  axial.y * (_HexSize * 1.5));
}

// neighbor offsets for axial (pointy‑top)
static const int NUM_NEIGHBORS = 6;
inline void InitNeighborOffsets(out float2 offsets[6])
{
    offsets[0] = float2( 1,  0);
    offsets[1] = float2( 0,  1);
    offsets[2] = float2(-1,  1);
    offsets[3] = float2(-1,  0);
    offsets[4] = float2( 0, -1);
    offsets[5] = float2( 1, -1);
}

//-------------------------------------------------------------------------
// WorldToT:
// Converts the world XZ position into a 2D coordinate space used for outlining.
inline float2 WorldToT(float2 worldXZ, float hexSize, float2 worldScale, float2 worldOffset, float3 floatingOriginOffset)
{
    float2 pos = worldXZ - (floatingOriginOffset.xz + worldOffset);
    pos.x -= hexSize;
    pos.y -= hexSize * 1.5;

    pos.x *= worldScale.x;
    pos.y *= worldScale.y;
    return pos;
}

#include "HexCoordinatesUtil.hlsl"

// ------------------------------------------------------------------------------------------------
// Samples your explored mask at worldPos.
// Returns true if fully explored (fadeAlpha>=1), false otherwise.
// Also writes out the raw fadeAlpha.
// ------------------------------------------------------------------------------------------------
inline bool SampleFadeAlpha(
    float3   worldPos,
    Texture2D exploredTex,
    float    hexSize,
    float2   worldScale,
    float2   worldOffset,
    float3   floatingOriginOffset,
    out float fadeAlpha
)
{
    // 1) compute axial coords → world center → chunk UV
    float2 hex       = WorldToHex(worldPos.xz, hexSize, worldScale, worldOffset, floatingOriginOffset);
    float2 center    = HexToWorld(hex,     hexSize, worldScale, worldOffset, floatingOriginOffset);
    float3 offPos    = float3(center.x,0,center.y) - floatingOriginOffset;
    float2 chunkSize = float2(32*2*innerRadius, 32*0.75*2*outerRadius);
    float2 chunkUV   = offPos.xz / chunkSize + float2(0.25/32, 0.5/32);
    int2   coord     = int2(floor(chunkUV));

    // 2) sample the red channel
    fadeAlpha = exploredTex.Load(int3(coord,0)).r;

    // 3) early‐out if fully explored
    return (fadeAlpha >= 1.0);
}

inline bool ApplyExplorationFade_Normal(
    float3   worldPos,
    Texture2D exploredTex,
    float    hexSize,
    float    exploredSaturation,
    float4   exploredTint,
    float    exploredBrightness,
    float    exploredContrast,
    float2   worldScale,
    float2   worldOffset,
    float3   floatingOriginOffset,
    inout fixed4 color
)
{
    float fadeA;
    if (SampleFadeAlpha(worldPos, exploredTex, hexSize, worldScale, worldOffset, floatingOriginOffset, fadeA))
        return true;

    // … your normal‐mode logic using `color` …
    float3 o = color.rgb;
    float  g = dot(o, float3(0.299,0.587,0.114));
    float3 d = lerp(o, float3(g,g,g), 1 - exploredSaturation);
    float3 t = d * exploredTint.rgb;
    float3 b = t * exploredBrightness;
    color.rgb = (b - 0.5) * exploredContrast + 0.5;
    return false;
}

inline bool ApplyExplorationFade_Grayscale(
    float3   worldPos,
    Texture2D exploredTex,
    float    hexSize,
    float2   worldScale,
    float2   worldOffset,
    float3   floatingOriginOffset,
    inout fixed4 color
)
{
    float fadeA;
    if (SampleFadeAlpha(worldPos, exploredTex, hexSize, worldScale, worldOffset, floatingOriginOffset, fadeA))
        return true;

    float g = dot(color.rgb, float3(0.299,0.587,0.114));
    color.rgb = float3(g,g,g);
    return false;
}

inline bool ApplyExplorationFade_Flat(
    float3   worldPos,
    Texture2D exploredTex,
    float    hexSize,
    float2   worldScale,
    float2   worldOffset,
    float3   floatingOriginOffset,
    uint     landType,
    float3   unexploredLand,
    float3   unexploredOcean,
    inout fixed4 color
)
{
    float fadeA;
    if (SampleFadeAlpha(worldPos, exploredTex, hexSize, worldScale, worldOffset, floatingOriginOffset, fadeA))
        return true;

    color.rgb = (landType == 2 ? unexploredOcean : unexploredLand);
    return false;
}

// ------------------------------------------------------------------------------------------------
// 4) HIDDEN mode (fade‐out to transparent)
// ------------------------------------------------------------------------------------------------
inline bool ApplyExplorationFade_Hidden(
    float3   worldPos,
    Texture2D exploredTex,
    float    hexSize,
    float2   worldScale,
    float2   worldOffset,
    float3   floatingOriginOffset,
    inout fixed4 color
)
{
    float fadeA;
    if (SampleFadeAlpha(worldPos, exploredTex, hexSize, worldScale, worldOffset, floatingOriginOffset, fadeA))
        return true;

    // unexplored ⇒ fully transparent
    color = fixed4(0,0,0,0);
    return false;
}

inline void ApplyExplorationOverlay_float(
    float3 worldPos,
    Texture2D exploredTex,
    float hexSize,
    float2 worldScale,
    float2 worldOffset,
    float3 floatingOriginOffset,
    float4 shadowColor, // Shadow color
    float shadowStrength, // Shadow intensity (0 to 1)
    float shadowFadeDistance, // Distance for shadow fade in world units
    inout fixed4 color
)
{
    // Compute the current hex's axial coordinate
    float2 hex = WorldToHex(worldPos.xz, hexSize, worldScale, worldOffset, floatingOriginOffset);
    
    // Get the world position of the hex's center
    float2 hexCenterWorld = HexToWorld(hex, hexSize, worldScale, worldOffset, floatingOriginOffset);
    
    // Convert to chunk coordinates for texture sampling
    float3 offsetPos = float3(hexCenterWorld.x, 0, hexCenterWorld.y) - floatingOriginOffset;
    float2 chunkSizeWorld = float2(32.0 * 2.0 * innerRadius, 32.0 * 0.75 * 2.0 * outerRadius);
    float2 chunkXY = offsetPos.xz / chunkSizeWorld + float2(0.25 / 32.0, 0.5 / 32.0);
    int2 coord = int2(chunkXY);
    
    // Sample the explored texture at the hex center
    float fadeAlpha = exploredTex.Load(int3(coord, 0)).r;
    
    // Apply shadow for unexplored hexes near explored ones
    float shadowFactor = 0.0;
    bool isExplored = fadeAlpha >= 1.0;
    if (!isExplored)
    {
        // Axial neighbor offsets
        float2 neighbors[6] = {
            float2( 1,  0), float2( 1, -1), float2( 0, -1),
            float2(-1,  0), float2(-1,  1), float2( 0,  1)
        };

        for (int i = 0; i < 6; i++)
        {
            float2 nHex = hex + neighbors[i];
            // Sample explored state in the neighbor chunk
            float2 nWorld = HexToWorld(nHex, hexSize, worldScale, worldOffset, floatingOriginOffset);
            int2 nCoord = int2((nWorld - floatingOriginOffset.xz) / chunkSizeWorld + float2(0.25/32, 0.5/32));
            float nFade = exploredTex.Load(int3(nCoord,0)).r;

            if (nFade >= 1.0) // neighbor is explored
            {
                // 1) direction from current hex center to neighbor center
                float2 dir = normalize(nWorld - hexCenterWorld);
                // 2) midpoint = shared edge line origin
                float2 mid = (nWorld + hexCenterWorld) * 0.5;
                // 3) signed distance from pixel to that edge line
                float dist = dot(worldPos.xz - mid, -dir);
                // 4) compute fade from 0 at edge to 1 at shadowFadeDistance
                float f = saturate((shadowFadeDistance - dist) / shadowFadeDistance) * shadowStrength;
                shadowFactor = max(shadowFactor, f);
            }
        }
    }

    fixed4 shadowColorZero = shadowColor;
    shadowColorZero.a = 0;

    // finally blend shadow
    if (shadowFactor > 0.0)
    {
        color = lerp(shadowColorZero, shadowColor, shadowFactor);
    }
}

inline float3 AdjustColorByElevation(
    float3 color,
    float  norm,
    float  underwaterColorPower,
    float  terrainColorSoftener,
    float  elevationLightingMultiplierMax
)
{
    // Underwater: norm<0
    if (norm < 0.0)
    {
        float m = 1.0 - pow(1.0 + norm, underwaterColorPower);
        m = saturate(m);
        return color * (1.0 - m);
    }

    // Land: norm>=0
    float m = 1.0 - pow(1.0 - norm, terrainColorSoftener);
    m = clamp(m, 0.0, elevationLightingMultiplierMax);
    return lerp(color, float3(1,1,1), m);
}

#endif // HEX_COORD_UTIL