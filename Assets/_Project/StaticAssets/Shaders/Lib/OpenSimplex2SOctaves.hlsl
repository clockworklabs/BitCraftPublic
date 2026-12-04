#include "OpenSimplex2S.hlsl"

void opensimplex2s_octaves_float(float3 position, float scale, int octaves, float persistance, float lacunarity, out float Out)
{
    float amplitude = 1;
    float frequency = 1;
    float height = 0;

    float max = 0;
    for (int i = 0; i < octaves; i++) {
        float3 s = position * scale * frequency + float3(1000, 1000, 1000) * i;

        float4 simplexValue;
        Bcc8NoiseClassic_float(s, simplexValue);
        float value = ((simplexValue.a + 1) / 2) * 2 - 1;
        max += amplitude;
        height += value * amplitude;

        amplitude *= persistance;
        frequency *= lacunarity;
    }

    Out = height / max;
}

void opensimplex2s_modoctaves_float(float3 position, float scale, float power, int octaves, float lacunarity, float powerity, out float Out)
{
    float p = power;
    float frequency = 1;
    float height = 1;

    for (int i = 0; i < octaves; i++) {
        float3 s = position * scale * frequency + float3(100000, 100000, 100000) * i;

        float4 simplexValue;
        Bcc8NoiseClassic_float(s, simplexValue);
        float noise = (simplexValue.a + 1) / 2;
        float value = pow(noise, p);

        height *= value;

        p *= powerity;
        frequency *= lacunarity;
    }

    Out = height * 2 - 1;
}