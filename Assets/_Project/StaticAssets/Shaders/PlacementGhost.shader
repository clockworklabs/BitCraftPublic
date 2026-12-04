// Placement preview ("ghost") of buildings, walls, elevators... shown while choosing where to build.
// Fantasy look instead of a sci-fi hologram: a soft, translucent, enchanted silhouette lit like the rest of the world, with a warm
// golden rim, drifting magical mist, a slow rising shimmer and a few twinkling motes. No grid or scan lines.
// Uses a depth pre-pass so only the front-most surface of the ghost is drawn (no messy overlapping transparent layers).
Shader "BitCraft/PlacementGhost"
{
    Properties
    {
        [Header(Body)]
        _Tint("Lit Color", Color) = (1.0, 0.93, 0.76, 1)
        _ShadeTint("Shaded Color", Color) = (0.58, 0.66, 0.86, 1)
        _Opacity("Body Opacity", Range(0, 1)) = 0.38
        _ShadeSoftness("Light Wrap", Range(0, 1)) = 0.6

        [Header(Rim)]
        _RimColor("Rim Color", Color) = (1.0, 0.84, 0.48, 1)
        _RimPower("Rim Power", Range(0.5, 8)) = 2.6
        _RimIntensity("Rim Intensity", Range(0, 3)) = 1.1
        _RimOpacity("Rim Opacity", Range(0, 1)) = 0.55

        [Header(Mist)]
        _MistScale("Mist Scale", Float) = 0.45
        _MistSpeed("Mist Speed", Float) = 0.18
        _MistStrength("Mist Strength", Range(0, 1)) = 0.35

        [Header(Rising Shimmer)]
        _ShimmerColor("Shimmer Color", Color) = (1.0, 0.95, 0.8, 1)
        _ShimmerSpacing("Shimmer Spacing", Float) = 4
        _ShimmerSpeed("Shimmer Speed", Float) = 0.35
        _ShimmerWidth("Shimmer Width", Range(0.01, 0.5)) = 0.12
        _ShimmerStrength("Shimmer Strength", Range(0, 1)) = 0.3

        [Header(Motes)]
        _MoteScale("Mote Density", Float) = 2.2
        _MoteSize("Mote Size", Range(0.01, 0.4)) = 0.12
        _MoteStrength("Mote Strength", Range(0, 3)) = 1.2

        [Header(Pulse)]
        _PulseSpeed("Pulse Speed", Float) = 1.4
        _PulseAmount("Pulse Amount", Range(0, 0.5)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _ShadeTint;
            half _Opacity;
            half _ShadeSoftness;
            half4 _RimColor;
            half _RimPower;
            half _RimIntensity;
            half _RimOpacity;
            float _MistScale;
            float _MistSpeed;
            half _MistStrength;
            half4 _ShimmerColor;
            float _ShimmerSpacing;
            float _ShimmerSpeed;
            half _ShimmerWidth;
            half _ShimmerStrength;
            float _MoteScale;
            half _MoteSize;
            half _MoteStrength;
            float _PulseSpeed;
            half _PulseAmount;
        CBUFFER_END
        ENDHLSL

        // Depth pre-pass: lets the colour pass below only draw the closest surface of the ghost.
        Pass
        {
            Name "GhostDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "GhostColor"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Set globally by FloatingOriginManager; used to keep the world-space patterns stable when the origin shifts
            float4 _FloatingOriginOffset;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float ValueNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash31(i);
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                float sum = 0.0;
                float amplitude = 0.5;
                [unroll]
                for (int octave = 0; octave < 3; octave++)
                {
                    sum += ValueNoise(p) * amplitude;
                    p = p * 2.03 + 17.1;
                    amplitude *= 0.5;
                }
                return sum / 0.875;
            }

            // Sparse soft points of light that fade in and out
            float Motes(float3 p, float time)
            {
                float3 cell = floor(p);
                float3 local = frac(p);
                float3 rnd = Hash33(cell);
                float3 center = 0.2 + rnd * 0.6;
                float dist = length(local - center);
                float glow = saturate(1.0 - dist / _MoteSize);
                glow *= glow;
                // Only ~30% of cells have a mote, each on its own slow twinkle cycle
                float twinkle = saturate(sin(time * (0.8 + rnd.y * 1.2) + rnd.z * 6.2831));
                twinkle *= twinkle * twinkle;
                return glow * twinkle * step(0.7, rnd.x);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float time = _Time.y;
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 worldPos = input.positionWS - _FloatingOriginOffset.xyz;

                // Soft painterly lighting from the sun so the shape still reads: warm on the lit side, cool in the shade
                Light mainLight = GetMainLight();
                float ndl = dot(normalWS, mainLight.direction);
                float wrapped = saturate((ndl + _ShadeSoftness) / (1.0 + _ShadeSoftness));
                half3 body = lerp(_ShadeTint.rgb, _Tint.rgb, smoothstep(0.0, 1.0, wrapped));

                // Drifting magical mist
                float mist = Fbm(worldPos * _MistScale + float3(0.3, -1.0, 0.2) * time * _MistSpeed);
                float mistSigned = (mist - 0.5) * 2.0;
                body *= 1.0 + mistSigned * _MistStrength * 0.5;

                // Golden rim
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);

                // Slow shimmer rising up through the ghost, made wavy by the mist
                float band = frac(worldPos.y / max(0.01, _ShimmerSpacing) - time * _ShimmerSpeed + mist * 0.15);
                float shimmer = exp(-pow((band - 0.5) / _ShimmerWidth, 2.0)) * _ShimmerStrength;

                float motes = Motes(worldPos * _MoteScale + float3(0, -time * 0.15, 0), time) * _MoteStrength;

                float pulse = 1.0 + sin(time * _PulseSpeed) * _PulseAmount;

                half3 color = body
                    + _RimColor.rgb * fresnel * _RimIntensity
                    + _ShimmerColor.rgb * shimmer
                    + _RimColor.rgb * motes;

                half alpha = _Opacity * (1.0 + mistSigned * _MistStrength * 0.6)
                    + fresnel * _RimOpacity
                    + shimmer * 0.35
                    + motes * 0.5;
                alpha = saturate(alpha * pulse);

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
