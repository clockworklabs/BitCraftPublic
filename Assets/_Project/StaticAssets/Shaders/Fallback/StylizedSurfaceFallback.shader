// Clean-room URP 14 stylized surface shader for BitCraftPublic.
// Preserves the exact material properties, keywords, and GUID (a98eec4f16d7c45fbbe7584b82968acf)
// used by all 922 existing materials mapped from Flat Kit "Stylized Surface".
Shader "BitCraft/Fallback/Stylized Surface"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _FadeOut ("Opacity", Range(0, 2)) = 1
        _DitherStrength ("Dither Strength", Range(0, 1)) = 0

        [KeywordEnum(None, Single, Steps, Curve)] _CelPrimaryMode ("Cel Shading Mode", Float) = 1
        _ColorDim ("Color Shaded", Color) = (0.85, 0.85, 0.85, 1)
        _ColorDimSteps ("Color Shaded (Steps)", Color) = (0.85, 0.85, 0.85, 1)
        _ColorDimCurve ("Color Shaded (Curve)", Color) = (0.85, 0.85, 0.85, 1)
        _SelfShadingSize ("Self Shading Size", Range(0, 1)) = 0.5
        _ShadowEdgeSize ("Shadow Edge Size", Range(0, 0.5)) = 0.05
        _Flatness ("Localized Shading", Range(0, 1)) = 1
        _CelNumSteps ("Cel Step Count (Fallback)", Float) = 3
        _CelStepTexture ("Cel Steps", 2D) = "black" {}
        _CelCurveTexture ("Ramp", 2D) = "black" {}

        [Toggle(DR_CEL_EXTRA_ON)] _CelExtraEnabled ("Enable Extra Cel Layer", Int) = 0
        _ColorDimExtra ("Color Shaded (Extra)", Color) = (0.85, 0.85, 0.85, 1)
        _SelfShadingSizeExtra ("Self Shading Size (Extra)", Range(0, 1)) = 0.6
        _ShadowEdgeSizeExtra ("Shadow Edge Size (Extra)", Range(0, 0.5)) = 0.05
        _FlatnessExtra ("Localized Shading (Extra)", Range(0, 1)) = 1

        [Toggle(DR_SPECULAR_ON)] _SpecularEnabled ("Enable Specular", Int) = 0
        [HDR] _FlatSpecularColor ("Specular Color", Color) = (0.85, 0.85, 0.85, 1)
        _FlatSpecularSize ("Specular Size", Range(0, 1)) = 0.1
        _FlatSpecularEdgeSmoothness ("Specular Edge Smoothness", Range(0, 1)) = 0
        _SpecularMap_ST ("Specular Map", 2D) = "white" {}

        [Toggle(DR_RIM_ON)] _RimEnabled ("Enable Rim", Int) = 0
        [HDR] _FlatRimColor ("Rim Color", Color) = (0.85, 0.85, 0.85, 1)
        _FlatRimLightAlign ("Rim Light Align", Range(0, 1)) = 0
        _FlatRimSize ("Rim Size", Range(0, 1)) = 0.5
        _FlatRimEdgeSmoothness ("Rim Edge Smoothness", Range(0, 1)) = 0.5

        [Toggle(DR_GRADIENT_ON)] _GradientEnabled ("Enable Height Gradient", Int) = 0
        [HDR] _ColorGradient ("Gradient Color", Color) = (0.85, 0.85, 0.85, 1)
        _GradientCenterX ("Gradient Center X", Float) = 0
        _GradientCenterY ("Gradient Center Y", Float) = 0
        _GradientSize ("Gradient Size", Float) = 10
        _GradientAngle ("Gradient Angle", Range(0, 360)) = 0

        _LightContribution ("Light Color Contribution", Range(0, 1)) = 0
        [KeywordEnum(None, Multiply, Color)] _UnityShadowMode ("Shadow Mode", Float) = 0
        _UnityShadowPower ("Shadow Power", Range(0, 1)) = 0.2
        _UnityShadowColor ("Shadow Color", Color) = (0.85, 0.85, 0.85, 1)
        _UnityShadowSharpness ("Shadow Sharpness", Float) = 1

        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [KeywordEnum(Multiply, Add)] _TextureBlendingMode ("Texture Blending Mode", Float) = 0
        _TextureImpact ("Texture Impact", Range(0, 1)) = 1
        [Toggle(DR_VERTEX_COLORS_ON)] _VertexColorsEnabled ("Enable Vertex Colors", Int) = 0

        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpMapStrength ("Normal Map Strength", Range(0, 10)) = 1
        _BumpMapScale ("Normal Map Scale", Float) = 1

        _EmissionMap ("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (1, 1, 1, 1)

        [HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Surface ("__surface", Float) = 0
        [HideInInspector] _SrcBlend ("__src", Float) = 1
        [HideInInspector] _DstBlend ("__dst", Float) = 0
        [HideInInspector] _ZWrite ("__zw", Float) = 1
        [HideInInspector] _Cull ("__cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            // Shader Stages
            #pragma vertex StylizedForwardVertex
            #pragma fragment StylizedForwardFragment

            // Material Keywords
            #pragma shader_feature_local_fragment _CELPRIMARYMODE_NONE _CELPRIMARYMODE_SINGLE _CELPRIMARYMODE_STEPS _CELPRIMARYMODE_CURVE
            #pragma shader_feature_local_fragment DR_CEL_EXTRA_ON
            #pragma shader_feature_local_fragment DR_SPECULAR_ON
            #pragma shader_feature_local_fragment DR_RIM_ON
            #pragma shader_feature_local DR_GRADIENT_ON
            #pragma shader_feature_local_fragment _UNITYSHADOWMODE_NONE _UNITYSHADOWMODE_MULTIPLY _UNITYSHADOWMODE_COLOR
            #pragma shader_feature_local_fragment _ _TEXTUREBLENDINGMODE_ADD
            #pragma shader_feature_local DR_VERTEX_COLORS_ON
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION

            // Universal Pipeline Keywords (trimmed to match BitCraftPublic URP settings)
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _OUTLINE_COLOR

            // Unity Defined Keywords
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            // Includes
            #include "StylizedSurfaceInput.hlsl"
            #include "StylizedSurfaceForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "StylizedSurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "StylizedSurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "StylizedSurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack Off
}
