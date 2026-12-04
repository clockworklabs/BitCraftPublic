void ToonShading_float(
    in float3 Normal,
    in float ToonRampSmoothness,
    in float3 ClipSpacePos,
    in float3 WorldPos,
    in float3 ToonRampTinting,
    in float ToonRampOffset,
    in float ToonRampOffsetPoint,   // kept for signature compatibility (unused)
    in float Ambient,
    out float3 ToonRampOutput,
    out float3 Direction)
{
    // Shader Graph preview colors
    #ifdef SHADERGRAPH_PREVIEW
        ToonRampOutput = float3(0.5, 0.5, 0.0);
        Direction      = float3(0.5, 0.5, 0.0);
    #else

        // Shadow coord for main light
        #if SHADOWS_SCREEN
            half4 shadowCoord = ComputeScreenPos(ClipSpacePos);
        #else
            half4 shadowCoord = TransformWorldToShadowCoord(WorldPos);
        #endif

        // Main (directional) light with/without cascaded shadows
        #if _MAIN_LIGHT_SHADOWS_CASCADE || _MAIN_LIGHT_SHADOWS
            Light light = GetMainLight(shadowCoord);
        #else
            Light light = GetMainLight();
        #endif

        // Lambert term remapped to [0,1] for toon ramp
        half ndl = dot(NormalizeNormalPerPixel(Normal), light.direction) * 0.5h + 0.5h;

        // Toon ramp
        half toonRamp = smoothstep(ToonRampOffset, ToonRampOffset + ToonRampSmoothness, ndl);

        // Apply shadowing from the main light only
        toonRamp *= light.shadowAttenuation;

        // Final color: main light only + tint + ambient
        ToonRampOutput = light.color * (toonRamp + ToonRampTinting) + Ambient;

        // Explicitly ignore any additional lights
        // (kept zero to avoid changing the node interface)
        float3 extraLights = 0.0;
        ToonRampOutput += extraLights;

        // Output light direction for rim/etc.
        #if defined(MAIN_LIGHT)
            Direction = normalize(light.direction);
        #else
            Direction = float3(0.5, 0.5, 0.0);
        #endif

    #endif
}
