#ifndef COMPOSITE_TEXTURE_2D_ARRAY
#define COMPOSITE_TEXTURE_2D_ARRAY

void compositeTexture2DArray_float(Texture2DArray textureArray, SamplerState s, float4 UV, int textureArrayLength, out float4 color) {
    float4 base = SAMPLE_TEXTURE2D_ARRAY(textureArray, s, float2(UV.x, UV.y), 0);
    for (int i = 1; i < textureArrayLength; ++i) {
        float4 next = SAMPLE_TEXTURE2D_ARRAY(textureArray, s, float2(UV.x, UV.y), i);
        float compositeAlpha = base.a + next.a * (1 - base.a);
        float3 compositeColor = (base.rgb * base.a + next.rgb * next.a * (1 - base.a)) / compositeAlpha;
        float4 composite = float4(compositeColor, compositeAlpha);
        base = composite;
    }
    color = base;
    //color = float4(base.a, base.a, base.a, base.a);
}

#endif