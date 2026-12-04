float4 SampleWithOutline(UnityTexture2D tex,
                         UnitySamplerState samp,
                         float2 uv,
                         float4 color,
                         float4 outlineColor,
                         float outlineStart,
                         float outlineEnd)
{
    float4 base_color = tex.Sample(samp, uv);

    if (base_color.a <= outlineStart)
    {
        return 0;
    }

    if (base_color.a >= outlineStart && base_color.a <= outlineEnd)
    {
        return outlineColor;
    }

    return color;
}

float4 Sample(UnityTexture2D tex,
              UnitySamplerState samp,
              float2 uv,
              float4 color,
              float outlineStart)
{
    float4 base_color = tex.Sample(samp, uv);

    if (base_color.a <= outlineStart)
    {
        return 0;
    }
    
    return color;
}


void OverlayEmblem_float(in float2 uv,
                         in float4 baseColor,
                         in UnityTexture2D iconTexture,
                         in UnitySamplerState iconSampler,
                         in float4 iconColor,
                         in UnityTexture2D shapeTexture,
                         in UnitySamplerState shapeSampler,
                         in float4 shapeColor,
                         in float scale,
                         in float outlineStart,
                         in float outlineEnd,
                         out float4 finalColor)
{
    float2 icon_uv = uv - 0.5;
    icon_uv /= scale * 0.5f;
    icon_uv += 0.5;

    float2 shape_uv = uv - 0.5;
    shape_uv /= scale;
    shape_uv += 0.5;

    half4 icon_color = SampleWithOutline(iconTexture, iconSampler, icon_uv, iconColor, shapeColor, outlineStart, outlineEnd);
    half4 shape_color = Sample(shapeTexture, shapeSampler, shape_uv, shapeColor, 0.5);

    finalColor = lerp(baseColor, shape_color, shape_color.a);
    finalColor = lerp(finalColor, icon_color, icon_color.a);
}
