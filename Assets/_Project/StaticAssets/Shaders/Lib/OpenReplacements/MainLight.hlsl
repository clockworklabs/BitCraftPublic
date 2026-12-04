// Used by "Main Light.shadersubgraph": direction and colour of URP's main (directional) light.
#ifndef BITCRAFT_MAIN_LIGHT_INCLUDED
#define BITCRAFT_MAIN_LIGHT_INCLUDED

void BitCraftMainLight_float(float3 WorldPos, out float3 Direction, out float3 Color)
{
#if defined(SHADERGRAPH_PREVIEW)
    Direction = normalize(float3(0.5, 0.5, -0.5));
    Color = float3(1, 1, 1);
#else
    Light light = GetMainLight();
    Direction = light.direction;
    Color = light.color;
#endif
}

void BitCraftMainLight_half(half3 WorldPos, out half3 Direction, out half3 Color)
{
    float3 direction, color;
    BitCraftMainLight_float(WorldPos, direction, color);
    Direction = direction;
    Color = color;
}
#endif
