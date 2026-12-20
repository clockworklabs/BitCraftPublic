#ifndef BITCRAFT_SNOW_COVERAGE_INCLUDED
#define BITCRAFT_SNOW_COVERAGE_INCLUDED
float4 _BitCraftSnowStage; // ground area, patch frequency, object area, object minimum up normal
float4 _BitCraftSnowParameters; // opacity, minimum brightness, brightness, reserved
float _BitCraftSnowEnabled;
float3 _BitCraftSnowOrigin;
float4 _BitCraftSnowPattern; // domain warp, detail blend
float BitCraftSnowPatchHash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}
float BitCraftSnowPatchNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(BitCraftSnowPatchHash(i), BitCraftSnowPatchHash(i + float2(1,0)), f.x),
        lerp(BitCraftSnowPatchHash(i + float2(0,1)), BitCraftSnowPatchHash(i + 1), f.x), f.y);
}
float BitCraftSnowPatch(float3 position, float area)
{
    if (area >= 1) return 1;
    if (area <= 0) return 0;
    float2 p = (position - _BitCraftSnowOrigin).xz * _BitCraftSnowStage.y;
    // Rotate the base grid, bend it with low-frequency noise, then add a second rotated octave.
    float2 q = float2(0.8*p.x + 0.6*p.y, -0.6*p.x + 0.8*p.y);
    float2 warp = float2(BitCraftSnowPatchNoise(q*0.47 + 19.1), BitCraftSnowPatchNoise(q*0.47 + 73.8)) - 0.5;
    q += warp * (2 * _BitCraftSnowPattern.x);
    float2 detail = float2(0.6*q.x - 0.8*q.y, 0.8*q.x + 0.6*q.y) * 2.31 + 12.7;
    float noise = (BitCraftSnowPatchNoise(q) + _BitCraftSnowPattern.y * BitCraftSnowPatchNoise(detail)) / (1 + _BitCraftSnowPattern.y);
    float threshold = 0.5 + (0.5 - area) * 0.7;
    return smoothstep(threshold - 0.035, threshold + 0.035, noise);
}
float BitCraftGroundSnow(float3 position) { return BitCraftSnowPatch(position, _BitCraftSnowStage.x); }
void BitCraftClipSnowGrass(float3 position, float groundGrass)
{
    if (_BitCraftSnowEnabled > 0.5 && groundGrass > 0.5) clip(0.5 - BitCraftGroundSnow(position));
}
// Snow patches are metres wide and grass blades centimetres, so terrain grass evaluates the patch noise per vertex
// and interpolates it; per pixel only a compare remains. Zero when snow is off or the material isn't terrain grass.
float BitCraftSnowGrassVertex(float3 position, float groundGrass)
{
    return (_BitCraftSnowEnabled > 0.5 && groundGrass > 0.5) ? BitCraftGroundSnow(position) : 0;
}
void BitCraftClipSnowGrassCoverage(float coverage) { clip(0.5 - coverage); }
#endif
