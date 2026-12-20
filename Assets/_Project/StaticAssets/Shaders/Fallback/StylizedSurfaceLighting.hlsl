#ifndef BITCRAFT_STYLIZED_SURFACE_LIGHTING_INCLUDED
#define BITCRAFT_STYLIZED_SURFACE_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Stylized cel transition from shaded (0) to lit (1).
// Matches FlatKit's half-Lambert offset (NdotL * 0.5 + 0.5 - selfShadingSize)
// with one-sided edge smoothing blended by flatness (0 = soft ramp, 1 = sharp cel step).
half StylizedCelTransition(half ndotl, half selfShadingSize, half shadowEdgeSize, half flatness)
{
    half halfLambert = ndotl * 0.5h + 0.5h;
    half angleDiff = saturate(halfLambert - selfShadingSize);
    half softRamp = saturate(angleDiff / max(1.0h - selfShadingSize, 0.0001h));
    half stepRamp = smoothstep(0.0h, max(shadowEdgeSize, 0.0001h), angleDiff);
    return lerp(softRamp, stepRamp, flatness);
}

half3 EvaluatePrimaryCel(half ndotl)
{
    half3 lit = _BaseColor.rgb;
    #if defined(_CELPRIMARYMODE_SINGLE)
        half t = StylizedCelTransition(ndotl, _SelfShadingSize, _ShadowEdgeSize, _Flatness);
        return lerp(_ColorDim.rgb, lit, t);
    #elif defined(_CELPRIMARYMODE_STEPS)
        half halfLambert = saturate(ndotl * 0.5h + 0.5h);
        half ramp;
        // 19 authored materials (including Oak/Beech/Birch trunks) leave _CelStepTexture unassigned,
        // binding Unity's built-in 4x4 Texture2D.blackTexture. Authored FlatKit ramps are Nx1 (often 3x1 or 4x1),
        // so match 4x4 exactly rather than width <= 4.
        if (_CelStepTexture_TexelSize.z == 4.0 && _CelStepTexture_TexelSize.w == 4.0)
        {
            half steps = max(_CelNumSteps, 1.0h);
            ramp = steps > 1.0h
                ? saturate(floor(halfLambert * steps) / (steps - 1.0h))
                : step(0.5h, halfLambert);
        }
        else
        {
            ramp = SAMPLE_TEXTURE2D(_CelStepTexture, sampler_CelStepTexture, float2(halfLambert, 0.5h)).r;
        }
        return lerp(_ColorDimSteps.rgb, lit, ramp);
    #elif defined(_CELPRIMARYMODE_CURVE)
        half ramp = SAMPLE_TEXTURE2D(_CelCurveTexture, sampler_CelCurveTexture, float2(saturate(ndotl * 0.5h + 0.5h), 0.5h)).r;
        return lerp(_ColorDimCurve.rgb, lit, ramp);
    #else
        return lit;
    #endif
}

half3 EvaluateExtraCel(half3 color, half ndotl)
{
    #if defined(DR_CEL_EXTRA_ON)
        half t = StylizedCelTransition(ndotl, _SelfShadingSizeExtra, _ShadowEdgeSizeExtra, _FlatnessExtra);
        return lerp(_ColorDimExtra.rgb, color, t);
    #else
        return color;
    #endif
}

// Floating-origin-safe height gradient using object-relative world-oriented coordinates.
// Blends from bottom grounding color (_ColorGradient at t=0) to lit surface color (at t=1),
// matching authored ClaimTotem/GoldTrim/tree/rock gradient materials where _ColorGradient is darker than _BaseColor.
half3 EvaluateHeightGradient(half3 color, float3 gradientPos)
{
    #if defined(DR_GRADIENT_ON)
        float angle = radians(_GradientAngle);
        float2 p = gradientPos.xy - float2(_GradientCenterX, _GradientCenterY);
        float along = p.x * sin(angle) + p.y * cos(angle);
        half t = saturate(along / max(_GradientSize, 0.0001) + 0.5);
        return lerp(_ColorGradient.rgb, color, t);
    #else
        return color;
    #endif
}

// Stylized specular with _SpecularMap_ST masking (matches FlatKit's unnormalized L + V half-vector).
// With an isometric camera (~35 deg) and midday sun (~48 deg), normalize(L + V) tilts ~42 deg up,
// capping vertical trunks/gold trim at NdotH <= 0.75 (0% specular for size 0.59 / exp 16.5).
// Unnormalized (L + V) matches FlatKit's authored WonderTree/ore/gold specular sizes while keeping
// NdotH >= 0 (no silhouette back-face glints) and pre-albedo blend (unmasked berries stay tinted).
half EvaluateSpecularMask(half3 normalWS, half3 lightDirWS, half3 viewDirWS, float2 uv)
{
    #if defined(DR_SPECULAR_ON)
        float ndoth = max(dot((float3)normalWS, (float3)lightDirWS + (float3)viewDirWS), 0.0);
        float oneMinusSize = 1.0 - (float)_FlatSpecularSize;
        float exponent = 100.0 * oneMinusSize * oneMinusSize;
        float specular = saturate(pow(clamp(ndoth, 1e-5, 2.0), exponent));
        float edge = max((float)_FlatSpecularEdgeSmoothness * 0.1, 0.0001);
        float specularTransition = smoothstep(0.5 - edge, 0.5 + edge, specular);
        half specSample = SAMPLE_TEXTURE2D(_SpecularMap_ST, sampler_SpecularMap_ST, uv).r;
        return (half)specularTransition * specSample;
    #else
        return 0.0h;
    #endif
}

half3 EvaluateSpecular(half3 color, half3 normalWS, half3 lightDirWS, half3 viewDirWS, float2 uv)
{
    #if defined(DR_SPECULAR_ON)
        half specValue = EvaluateSpecularMask(normalWS, lightDirWS, viewDirWS, uv);
        color = lerp(color, _FlatSpecularColor.rgb, specValue);
    #endif
    return color;
}

half3 EvaluateRim(half3 color, half3 normalWS, half3 viewDirWS, half ndotl)
{
    #if defined(DR_RIM_ON)
        half rim = 1.0h - saturate(dot(viewDirWS, normalWS));
        rim *= lerp(1.0h, saturate(ndotl), _FlatRimLightAlign);
        half rimThreshold = 1.0h - _FlatRimSize;
        half edge = max(_FlatRimEdgeSmoothness * 0.5h, 0.0001h);
        half rimIntensity = smoothstep(rimThreshold - edge, rimThreshold + edge, rim);
        color = lerp(color, _FlatRimColor.rgb, rimIntensity * _FlatRimColor.a);
    #endif
    return color;
}

half3 ApplyUnityShadow(half3 color, half shadow)
{
    half sharpShadow = saturate((shadow - 0.5h) * max(_UnityShadowSharpness, 0.001h) + 0.5h);
    #if defined(_UNITYSHADOWMODE_MULTIPLY)
        return color * lerp(1.0h, sharpShadow, _UnityShadowPower);
    #elif defined(_UNITYSHADOWMODE_COLOR)
        return lerp(_UnityShadowColor.rgb, color, lerp(1.0h, sharpShadow, _UnityShadowPower));
    #else
        return color;
    #endif
}

half3 EvaluateStylizedMainLight(Light light, half3 normalWS, half3 viewDirWS, float3 gradientPos, float2 uv)
{
    half ndotl = dot(normalWS, light.direction);

    half3 color = EvaluatePrimaryCel(ndotl);
    color = EvaluateExtraCel(color, ndotl);
    color = EvaluateHeightGradient(color, gradientPos);
    color = EvaluateSpecular(color, normalWS, light.direction, viewDirWS, uv);
    color = EvaluateRim(color, normalWS, viewDirWS, ndotl);
    color *= lerp(half3(1.0h, 1.0h, 1.0h), light.color, _LightContribution);
    color = ApplyUnityShadow(color, light.shadowAttenuation);

    return color;
}

// Stylized per-pixel additional light (campfires, torches, lanterns).
// Preserves cel-banded diffuse falloff and masked specular glints without adding ambient/dim floor
// to unlit or out-of-range surfaces.
half3 EvaluateStylizedAdditionalLight(Light light, half3 normalWS, half3 viewDirWS, float2 uv)
{
    half atten = light.distanceAttenuation * light.shadowAttenuation;
    if (atten <= 0.0001h)
    {
        return half3(0.0h, 0.0h, 0.0h);
    }

    half ndotl = dot(normalWS, light.direction);
    // Clamp threshold to >= 0.5 so point lights never illuminate faces turned away from the light.
    half cel = StylizedCelTransition(ndotl, max(_SelfShadingSize, 0.5h), _ShadowEdgeSize, _Flatness);
    half3 color = _BaseColor.rgb * cel;

    #if defined(DR_SPECULAR_ON)
        half specValue = EvaluateSpecularMask(normalWS, light.direction, viewDirWS, uv) * saturate(ndotl * 2.0h);
        color = lerp(color, _FlatSpecularColor.rgb, specValue);
    #endif

    return color * light.color * atten;
}

#endif // BITCRAFT_STYLIZED_SURFACE_LIGHTING_INCLUDED
