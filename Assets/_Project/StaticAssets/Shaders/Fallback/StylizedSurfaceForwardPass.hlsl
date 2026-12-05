#ifndef BITCRAFT_STYLIZED_SURFACE_FORWARD_PASS_INCLUDED
#define BITCRAFT_STYLIZED_SURFACE_FORWARD_PASS_INCLUDED

#include "StylizedSurfaceLighting.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

// Global outline override color set by BitCraft's OutlineManager (not per-material).
float4 _BitcraftOutlineColor;

// 4x4 Bayer threshold matrix (1/17 .. 16/17) used by FadeDitherOpaque when _DitherStrength > 0.
static const half kStylizedBayerThresholds[16] =
{
     1.0h / 17.0h,  9.0h / 17.0h,  3.0h / 17.0h, 11.0h / 17.0h,
    13.0h / 17.0h,  5.0h / 17.0h, 15.0h / 17.0h,  7.0h / 17.0h,
     4.0h / 17.0h, 12.0h / 17.0h,  2.0h / 17.0h, 10.0h / 17.0h,
    16.0h / 17.0h,  8.0h / 17.0h, 14.0h / 17.0h,  6.0h / 17.0h
};

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    #if defined(DR_VERTEX_COLORS_ON)
        half4 color   : COLOR;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float2 uv          : TEXCOORD0;
    float3 positionWS  : TEXCOORD1;
    float3 normalWS    : TEXCOORD2;
    float4 tangentWS   : TEXCOORD3;
    float  fogFactor   : TEXCOORD4;
    half3  vertexSH    : TEXCOORD5;
    #if defined(DR_GRADIENT_ON)
        float3 gradientPos : TEXCOORD6;
    #endif
    #if defined(DR_VERTEX_COLORS_ON)
        half4 color    : COLOR;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings StylizedForwardVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalWS = normalInputs.normalWS;
    output.tangentWS = float4(normalInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
    output.vertexSH = SampleSHVertex(output.normalWS);

    #if defined(DR_GRADIENT_ON)
        // Object-relative world-oriented position: invariant under FloatingOriginManager shifts and terrain elevation.
        output.gradientPos = posInputs.positionWS - TransformObjectToWorld(float3(0.0, 0.0, 0.0));
    #endif

    #if defined(DR_VERTEX_COLORS_ON)
        output.color = input.color;
    #endif

    return output;
}

void ApplyStylizedBayerDither(half alpha, float2 positionCS)
{
    if (_DitherStrength > 0.0h && alpha < 0.999h)
    {
        uint2 pixelCoord = uint2(positionCS + 0.5) & 3u;
        uint index = pixelCoord.x * 4u + pixelCoord.y;
        clip(alpha - kStylizedBayerThresholds[index] * _DitherStrength - 0.01h);
    }
    else if (_Surface <= 0.5h && alpha < 0.01h)
    {
        discard;
    }
}

float3 ComputeStylizedNormalWS(float3 inputNormalWS, float4 inputTangentWS, float2 uv, bool frontFace)
{
    float3 geoNormalWS = normalize(inputNormalWS) * (frontFace ? 1.0 : -1.0);
    float tangentLenSq = dot(inputTangentWS.xyz, inputTangentWS.xyz);

    if (_BumpMapScale <= 0.0h || tangentLenSq <= 1e-6)
    {
        return geoNormalWS;
    }

    // Materials author _BumpMapStrength on the geometric normal Z column (larger = flatter, smaller = stronger)
    // with unit-strength normal unpacking and UV scaled by _BumpMapScale.
    half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv * _BumpMapScale));
    float3 tangentWS = inputTangentWS.xyz * rsqrt(tangentLenSq);
    float3 bitangentWS = inputTangentWS.w * cross(geoNormalWS, tangentWS);
    float3x3 tangentToWorld = float3x3(tangentWS, bitangentWS, geoNormalWS * max((float)_BumpMapStrength, 0.001));

    return normalize(TransformTangentToWorld(normalTS, tangentToWorld));
}

half4 StylizedForwardFragment(Varyings input, bool frontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    half4 tex = SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap));
    half surfaceAlpha = tex.a * _BaseColor.a;
    #if defined(_ALPHATEST_ON)
        // Keep texture cutout alpha testing independent of _FadeOut so dithered trunks
        // with _ALPHATEST_ON (e.g. BeechA, _Cutoff = 0.5) fade smoothly from 1 -> 0 instead
        // of popping invisible halfway through the fade.
        clip(surfaceAlpha - _Cutoff);
    #endif
    half alpha = surfaceAlpha * saturate(_FadeOut);
    ApplyStylizedBayerDither(alpha, input.positionCS.xy);

    #if defined(LOD_FADE_CROSSFADE)
        LODFadeCrossFade(input.positionCS);
    #endif

    #if defined(_OUTLINE_COLOR)
        return half4(_BitcraftOutlineColor);
    #endif

    float3 normalWS = ComputeStylizedNormalWS(input.normalWS, input.tangentWS, input.uv, frontFace);

    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    Light mainLight = GetMainLight(shadowCoord, input.positionWS, half4(1.0h, 1.0h, 1.0h, 1.0h));
    float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

    float3 gradientPos = 0.0;
    #if defined(DR_GRADIENT_ON)
        gradientPos = input.gradientPos;
    #endif

    // Ambient GI added pre-texture-multiply (matches FlatKit's GlobalIllumination + post-multiply),
    // preventing black-crushed tree shadows while avoiding washed-out bright surfaces.
    half3 bakedGI = SampleSHPixel(input.vertexSH, normalWS);
    half3 color = bakedGI * (tex.rgb * _BaseColor.rgb);
    color += EvaluateStylizedMainLight(mainLight, normalWS, viewDirWS, gradientPos, input.uv);

    #if defined(_ADDITIONAL_LIGHTS)
        uint pixelLightCount = GetAdditionalLightsCount();
        for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
        {
            Light addLight = GetAdditionalLight(lightIndex, input.positionWS, half4(1.0h, 1.0h, 1.0h, 1.0h));
            color += EvaluateStylizedAdditionalLight(addLight, normalWS, viewDirWS, input.uv);
        }
    #endif

    // Post-lighting albedo blend (matches FlatKit.patch:154-156).
    #if defined(_TEXTUREBLENDINGMODE_ADD)
        color += lerp(half3(0.0h, 0.0h, 0.0h), tex.rgb, _TextureImpact);
    #else
        color *= lerp(half3(1.0h, 1.0h, 1.0h), tex.rgb, _TextureImpact);
    #endif

    #if defined(DR_VERTEX_COLORS_ON)
        color *= input.color.rgb;
    #endif

    #if defined(_EMISSION)
        color += SampleEmission(input.uv, _EmissionColor.rgb, TEXTURE2D_ARGS(_EmissionMap, sampler_EmissionMap));
    #endif

    color = MixFog(color, input.fogFactor);
    return half4(color, OutputAlpha(alpha, _Surface > 0.5h));
}

#endif // BITCRAFT_STYLIZED_SURFACE_FORWARD_PASS_INCLUDED
