#ifndef BITCRAFT_STYLIZED_SURFACE_INPUT_INCLUDED
#define BITCRAFT_STYLIZED_SURFACE_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

// Single shared UnityPerMaterial CBUFFER across ForwardLit, ShadowCaster, DepthOnly, and DepthNormals
// to guarantee SRP Batcher compatibility across all passes.
// Note: _BaseMap, _BumpMap, and _EmissionMap are already declared by URP's SurfaceInput.hlsl.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _CelStepTexture_TexelSize;

    half4 _BaseColor;
    half4 _ColorDim;
    half4 _ColorDimSteps;
    half4 _ColorDimCurve;
    half4 _ColorDimExtra;

    half4 _FlatSpecularColor;
    half4 _FlatRimColor;
    half4 _ColorGradient;
    half4 _UnityShadowColor;
    half4 _EmissionColor;

    half _FadeOut;
    half _SelfShadingSize;
    half _ShadowEdgeSize;
    half _Flatness;
    half _CelNumSteps;
    half _SelfShadingSizeExtra;
    half _ShadowEdgeSizeExtra;
    half _FlatnessExtra;

    half _FlatSpecularSize;
    half _FlatSpecularEdgeSmoothness;
    half _FlatRimLightAlign;
    half _FlatRimSize;
    half _FlatRimEdgeSmoothness;

    float _GradientCenterX;
    float _GradientCenterY;
    float _GradientSize;
    float _GradientAngle;

    half _LightContribution;
    half _UnityShadowPower;
    half _UnityShadowSharpness;
    half _TextureImpact;
    half _BumpMapStrength;
    half _BumpMapScale;
    half _DitherStrength;
    half _Cutoff;
    half _Surface;
CBUFFER_END

#ifdef UNITY_DOTS_INSTANCING_ENABLED
UNITY_DOTS_INSTANCING_START(MaterialPropertyMetadata)
    UNITY_DOTS_INSTANCED_PROP(float4, _BaseColor)
    UNITY_DOTS_INSTANCED_PROP(float,  _FadeOut)
    UNITY_DOTS_INSTANCED_PROP(float,  _Cutoff)
    UNITY_DOTS_INSTANCED_PROP(float,  _Surface)
UNITY_DOTS_INSTANCING_END(MaterialPropertyMetadata)

static float4 unity_DOTS_Sampled_BaseColor;
static float  unity_DOTS_Sampled_FadeOut;
static float  unity_DOTS_Sampled_Cutoff;
static float  unity_DOTS_Sampled_Surface;

void SetupDOTSStylizedMaterialPropertyCaches()
{
    unity_DOTS_Sampled_BaseColor = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float4, _BaseColor);
    unity_DOTS_Sampled_FadeOut   = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float,  _FadeOut);
    unity_DOTS_Sampled_Cutoff    = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float,  _Cutoff);
    unity_DOTS_Sampled_Surface   = UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float,  _Surface);
}

#undef UNITY_SETUP_DOTS_MATERIAL_PROPERTY_CACHES
#define UNITY_SETUP_DOTS_MATERIAL_PROPERTY_CACHES() SetupDOTSStylizedMaterialPropertyCaches()

#define _BaseColor unity_DOTS_Sampled_BaseColor
#define _FadeOut   unity_DOTS_Sampled_FadeOut
#define _Cutoff    unity_DOTS_Sampled_Cutoff
#define _Surface   unity_DOTS_Sampled_Surface
#endif

// Additional stylized textures (not declared in URP's SurfaceInput.hlsl)
TEXTURE2D(_CelStepTexture);  SAMPLER(sampler_CelStepTexture);
TEXTURE2D(_CelCurveTexture); SAMPLER(sampler_CelCurveTexture);
TEXTURE2D(_SpecularMap_ST);  SAMPLER(sampler_SpecularMap_ST);

#endif // BITCRAFT_STYLIZED_SURFACE_INPUT_INCLUDED
