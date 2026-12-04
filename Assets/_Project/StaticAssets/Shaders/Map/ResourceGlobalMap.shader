Shader "Map/ResourceGlobalMap"
{
    Properties
    {
        _DataTexture ("Resource Index Texture", 2D) = "white" {}
        _ResourceArray ("Resource Array", 2DArray) = "" {}
        _SliceCount ("Array Slice Count", Float) = 1
        _FallbackTex ("Fallback Icon (when index invalid)", 2D) = "white" {}

        _HexSize ("Hex Size", Float) = 10.0
        _WorldOffset ("World Offset (X,Z)", Vector) = (0,0,0,0)
        _WorldScale ("World Scale (X,Y)", Vector) = (1,1,0,0)

        _IconScale ("Icon Scale (W%,H%)", Vector) = (1,1,0,0)
        _IconOffset ("Icon Offset (X,Z)", Vector) = (0,0,0,0)
        _AlphaCutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _IconUVPadding ("Icon UV Padding", Range(0,0.05)) = 0.01
        _BaseColor ("Base Color Tint", Color) = (1,1,1,1)
        _IconJitterRangeXY ("Random Jitter Range (X,Y)", Vector) = (0,0,0,0)
        
        _ExploredTexture ("Explored Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off

        CGINCLUDE
        #include "Assets/_Project/StaticAssets/Shaders/Lib/GlobalWorldMapUtils.cginc"
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma require 2darray
            #include "UnityCG.cginc"

            float3 _FloatingOriginOffset;

            sampler2D _DataTexture;
            float4 _DataTexture_TexelSize;
            UNITY_DECLARE_TEX2DARRAY(_ResourceArray);
            float _SliceCount;
            sampler2D _FallbackTex;

            float _HexSize;
            float2 _WorldOffset, _WorldScale, _IconScale, _IconOffset;
            float _AlphaCutoff;
            float _IconUVPadding;
            float4 _BaseColor;
            float2 _IconJitterRangeXY;
            
            Texture2D _ExploredTexture;
            
            float _ExploredContrast;
            float _ExploredSaturation;
            float _ExploredBrightness;
            float4 _ExploredTint;

            float4 _ShadowColor;
            float _ShadowStrength;
            float _ShadowFadeDistance;
            
            float2 Hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 19.19);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            struct appdata { float4 vertex : POSITION; };
            struct v2f {
                float4 vertex : SV_POSITION;
                float2 worldXZ : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                o.worldXZ = wp.xz;
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 T = WorldToT(i.worldXZ, _HexSize, _WorldScale, _WorldOffset, _FloatingOriginOffset);
                float2 hex = WorldToHex(i.worldXZ, _HexSize, _WorldScale, _WorldOffset, _FloatingOriginOffset);

                static const int NEIGHBOR_COUNT = 7;
                const float2 neighborOffsets[NEIGHBOR_COUNT] = {
                    float2(0,0), float2(0,-1), float2(-1,0),
                    float2(-1,1), float2(1,-1), float2(1,0), float2(0,1)
                };

                float innerR = _HexSize * 0.8660254;
                float2 span = float2(innerR * 2.0, _HexSize * 1.5) * _IconScale;

                fixed4 col = fixed4(0,0,0,0);
                bool foundSomething = false;
                float highestZ = -1e6;

                [unroll]
                for (int n = 0; n < NEIGHBOR_COUNT; n++)
                {
                    float2 neighborHex = hex + neighborOffsets[n];
                    float2 offset = HexToOffset(neighborHex);
                    float2 idxUV = saturate((offset + 0.5) * _DataTexture_TexelSize.xy);
                    float index = tex2D(_DataTexture, idxUV).r;

                    if (index < 0.01) continue;

                    float2 centerT = AxialToWorldT(neighborHex, _HexSize);

                    // Apply per-hex deterministic jitter
                    float2 jitter = (Hash22(neighborHex) * 2.0 - 1.0) * _IconJitterRangeXY;
                    centerT += jitter;

                    centerT -= _IconOffset;

                    float2 iconUV = (T - centerT) / span + 0.5;
                    if (iconUV.x < 0.0 || iconUV.x > 1.0 || iconUV.y < 0.0 || iconUV.y > 1.0)
                        continue;

                    iconUV = lerp(_IconUVPadding, 1 - _IconUVPadding, iconUV);

                    int slice = (int)(index * (_SliceCount - 1) + 0.5);

                    fixed4 icon;

                    // if slice is outside [0.._SliceCount-1], use fallback
                    if (slice < 0 || slice >= (int)_SliceCount)
                    {
                        icon = tex2D(_FallbackTex, iconUV);
                    }
                    else
                    {
                        icon = UNITY_SAMPLE_TEX2DARRAY(_ResourceArray, float3(iconUV, slice));
                    }
                    
                    if (icon.a < _AlphaCutoff) continue;

                    icon.rgb *= _BaseColor.rgb;
                    icon.a *= _BaseColor.a;

                    float z = -centerT.y;
                    if (z >= highestZ)
                    {
                        highestZ = z;
                        col = icon;
                        foundSomething = true;
                    }
                }

                ApplyExplorationFade_Hidden(
                    float3(i.worldXZ.x, 0, i.worldXZ.y),
                    _ExploredTexture,
                    _HexSize,
                    _WorldScale,
                    _WorldOffset,
                    _FloatingOriginOffset,
                    col
                );
                return foundSomething ? col : fixed4(0,0,0,0);
            }
            ENDCG
        }
    }
}
