Shader "Map/EmpireGlobalMap"
{
    Properties
    {
        _DataTexture ("Data Texture", 2D) = "white" {}
        _SecondaryDataTexture ("Secondary Data Texture", 2D) = "white" {}
        _EmpireIndexTex ("Empire Index Texture", 2D) = "white" {}
        _EmpireIDLowTex  ("Empire ID Low Texture", 2D) = "white" {}
        _EmpireIDHighTex ("Empire ID High Texture", 2D) = "white" {}
        _LandTypeTex    ("Land Type Texture",    2D) = "white" {}
        _HexSize        ("Hex Size",             Float) = 10.0
        _WorldOffset    ("World Offset (X, Z)",  Vector) = (0, 0, 0, 0)
        _WorldScale     ("World Scale (X, Y)",   Vector) = (1.0, 1.0, 0, 0)
        _TextureOffset  ("Texture Offset (U, V)",Vector) = (0, 0, 0, 0)
        _Alpha          ("Alpha",                Range(0, 1)) = 1.0
        _FillOpacity    ("Empire Area Fill Opacity", Range(0,1)) = 0.0
        _UseIndexedEmpireTextures ("Use Indexed Empire Textures", Float) = 0.0
        _EmpireLUTCount ("Empire LUT Count", Float) = 1.0

        // Outline properties:
        _OutlineThickness_Primary   ("Primary Outline Thickness",   Float) = 0.5
        _OutlineThickness_Secondary ("Secondary Outline Thickness", Float) = 0.25

        // Contested parameters:
        _ContestedThreshold                 ("Contested Alpha Threshold", Range(0,0.5)) = 0.05
        _ContestedOutlineColor              ("Contested Outline Color", Color) = (1,0,0,1)
        _ContestedOutlineThickness_Primary   ("Contested Primary Outline Thickness",   Float) = 0.5
        _ContestedOutlineThickness_Secondary ("Contested Secondary Outline Thickness", Float) = 0.25
        _ContestedOutlineColorSecondary     ("Contested Secondary Outline Color", Color) = (1,0,0,0.5)

        _StripeSpacing   ("Stripe Spacing", Float) = 5.0
        _StripeThickness ("Stripe Thickness", Float) = 1.0
        _StripeColor     ("Stripe Color", Color) = (1,0,0,1)
    }

    SubShader
    {
        CGINCLUDE
        #include "Assets/_Project/StaticAssets/Shaders/Lib/GlobalWorldMapUtils.cginc"
        ENDCG

        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off

        Pass
        {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"

        float3 _FloatingOriginOffset;

        sampler2D _DataTexture;            float4 _DataTexture_TexelSize;
        sampler2D _SecondaryDataTexture;   float4 _SecondaryDataTexture_TexelSize;
        sampler2D _EmpireIndexTex;         float4 _EmpireIndexTex_TexelSize;
        sampler2D _EmpireIDLowTex;         float4 _EmpireIDLowTex_TexelSize;
        sampler2D _EmpireIDHighTex;        float4 _EmpireIDHighTex_TexelSize;
        sampler2D _LandTypeTex;            float4 _LandTypeTex_TexelSize;

        float   _HexSize;
        float2  _WorldOffset;
        float2  _WorldScale;
        float2  _TextureOffset;
        float   _Alpha;
        float   _UseIndexedEmpireTextures;
        float   _EmpireLUTCount;

        float _OutlineThickness_Primary;
        float _OutlineThickness_Secondary;
        float   _FillOpacity;

        float _ContestedThreshold;
        fixed4 _ContestedOutlineColor;
        float _ContestedOutlineThickness_Primary;
        float _ContestedOutlineThickness_Secondary;
        fixed4 _ContestedOutlineColorSecondary;

        float _StripeSpacing;
        float _StripeThickness;
        fixed4 _StripeColor;

        struct appdata { float4 vertex : POSITION; };
        struct v2f {
            float4 vertex : SV_POSITION;
            float2 worldXZ : TEXCOORD0;
        };

        v2f vert(appdata v) {
            v2f o;
            float4 wp = mul(unity_ObjectToWorld, v.vertex);
            o.worldXZ = wp.xz;
            o.vertex  = UnityObjectToClipPos(v.vertex);
            return o;
        }

        uint DecodeRGBA8(fixed4 c) {
            return (uint)(c.r * 255)
                 | ((uint)(c.g * 255) << 8)
                 | ((uint)(c.b * 255) << 16)
                 | ((uint)(c.a * 255) << 24);
        }

        uint DecodeRG16Index(fixed4 c) {
            uint low  = (uint)round(saturate(c.r) * 255.0);
            uint high = (uint)round(saturate(c.g) * 255.0);
            return low | (high << 8);
        }

        float2 EmpireIndexToLutUV(uint empireIndex) {
            float lutCount = max(_EmpireLUTCount, 1.0);
            float maxIndex = lutCount - 1.0;
            float idx = min((float)empireIndex, maxIndex);
            return float2((idx + 0.5) / lutCount, 0.5);
        }

        fixed4 frag(v2f i) : SV_Target {
            // — Compute hex coords & T —
            float2 hexf = WorldToHex(i.worldXZ, _HexSize, _WorldScale, _WorldOffset, _FloatingOriginOffset);
            int2   hexI = int2(floor(hexf.x + 0.5), floor(hexf.y + 0.5));
            float2 T    = WorldToT(i.worldXZ, _HexSize, _WorldScale, _WorldOffset, _FloatingOriginOffset);
            float2 off  = HexToOffset(hexI);

            // — Land-type lookup —
            float2 uvL     = clamp((off + 0.5) * _LandTypeTex_TexelSize.xy + _TextureOffset, 0,1);
            fixed4 landCol = tex2D(_LandTypeTex, uvL);
            uint   landType= (uint)(landCol.r * 255);

            bool isLand      = (landType==1||landType==4||landType==5||landType==6);
            bool isWater     = (landType==2);
            bool isContested = (landType==3);

            if (!isLand && !isWater && !isContested)
                return fixed4(0,0,0,0);

            // —— Contested hexes: red outline + stripes only ——
            if (isContested) {
                float2 centerT = AxialToWorldT(hexI, _HexSize);
                int2 neighbors[6] = {
                    int2( 1,  0), int2( 0,  1), int2(-1,  1),
                    int2(-1,  0), int2( 0, -1), int2( 1, -1)
                };
                float minD = 1e6;
                float totalC = _ContestedOutlineThickness_Primary + _ContestedOutlineThickness_Secondary;

                for (int j = 0; j < 6; j++) {
                    int2 nH = hexI + neighbors[j];
                    float2 nOff = HexToOffset(nH);
                    float2 nUVL = clamp((nOff+0.5)*_LandTypeTex_TexelSize.xy + _TextureOffset, 0,1);
                    fixed4 nLC = tex2D(_LandTypeTex, nUVL);
                    uint   nT  = (uint)(nLC.r * 255);

                    // only outline contested vs non-contested
                    if (nT != 3) {
                        float2 nC = AxialToWorldT(nH, _HexSize);
                        float2 edge = (centerT + nC)*0.5;
                        float2 inN  = normalize(centerT - nC);
                        float  d    = dot(T - edge, inN);
                        if (d>0 && d<=totalC) minD = min(minD, d);
                    }
                }

                fixed4 result = fixed4(0,0,0,0);
                fixed4 cP = fixed4(_ContestedOutlineColor.rgb,           _ContestedOutlineColor.a           * _Alpha);
                fixed4 cS = fixed4(_ContestedOutlineColorSecondary.rgb, _ContestedOutlineColorSecondary.a * _Alpha);
                if      (minD <= _ContestedOutlineThickness_Primary) result = cP;
                else if (minD <= totalC)                             result = cS;

                // interior stripes
                float st = clamp(_StripeThickness, 0, _StripeSpacing);
                float diag = dot(i.worldXZ, float2(1,-1)) / _HexSize;
                float f    = frac(diag / _StripeSpacing);
                fixed4 sC  = fixed4(_StripeColor.rgb, _StripeColor.a * _Alpha);
                if (minD > totalC && f < st/_StripeSpacing)
                    result = sC;

                return result;
            }

            // —— Empire hexes: fill + outline (including against contested) ——
            float2 uv2 = uvL;
            bool useIndexedEmpire = (_UseIndexedEmpireTextures > 0.5);
            fixed4 texP;
            fixed4 fillC;
            uint myEmpireIndex = 0;
            uint myLo = 0;
            uint myHi = 0;

            if (useIndexedEmpire) {
                fixed4 idxC = tex2D(_EmpireIndexTex, uv2);
                myEmpireIndex = DecodeRG16Index(idxC);
                float2 lutUV = EmpireIndexToLutUV(myEmpireIndex);
                texP = tex2D(_DataTexture, lutUV);
                fillC = tex2D(_SecondaryDataTexture, lutUV);
            } else {
                float2 uv1 = clamp((off + 0.5) * _DataTexture_TexelSize.xy + _TextureOffset, 0,1);
                texP = tex2D(_DataTexture, uv1);
                fillC = tex2D(_SecondaryDataTexture, uv2);

                fixed4 lowC  = tex2D(_EmpireIDLowTex,  uv2);
                fixed4 highC = tex2D(_EmpireIDHighTex, uv2);
                myLo = DecodeRGBA8(lowC);
                myHi = DecodeRGBA8(highC);
            }

            fillC.a      = _FillOpacity * _Alpha;

            fixed4 outCol = fixed4(0,0,0,0);

            bool hasEmpire = useIndexedEmpire ? (myEmpireIndex != 0) : (myLo != 0 || myHi != 0);
            if (isLand && hasEmpire) {
                outCol = fillC;
                float totalO = _OutlineThickness_Primary + _OutlineThickness_Secondary;
                float minD2  = 1e6;
                float2 center= AxialToWorldT(hexI, _HexSize);

                int2 nbrs[6] = {
                    int2( 1,  0), int2( 0,  1), int2(-1,  1),
                    int2(-1,  0), int2( 0, -1), int2( 1, -1)
                };

                for (int j = 0; j < 6; j++) {
                    int2 nH = hexI + nbrs[j];
                    float2 nOff = HexToOffset(nH);

                    // neighbor land-type
                    float2 nUVL  = clamp((nOff+0.5)*_LandTypeTex_TexelSize.xy + _TextureOffset, 0,1);
                    fixed4 nLand = tex2D(_LandTypeTex, nUVL);
                    uint   nT    = (uint)(nLand.r * 255);
                    bool   nWater= (nT == 2);
                    bool   nContested = (nT == 3);

                    bool idBnd;
                    if (useIndexedEmpire) {
                        float2 nUVI = clamp((nOff+0.5)*_EmpireIndexTex_TexelSize.xy + _TextureOffset, 0,1);
                        fixed4 nIdxC = tex2D(_EmpireIndexTex, nUVI);
                        uint nEmpireIndex = DecodeRG16Index(nIdxC);
                        idBnd = (nEmpireIndex != myEmpireIndex);
                    } else {
                        float2 eUV = clamp((nOff+0.5)*_SecondaryDataTexture_TexelSize.xy + _TextureOffset, 0,1);
                        fixed4 nLow = tex2D(_EmpireIDLowTex,  eUV);
                        fixed4 nHigh= tex2D(_EmpireIDHighTex, eUV);
                        uint   nLo  = DecodeRGBA8(nLow);
                        uint   nHi  = DecodeRGBA8(nHigh);
                        idBnd = (nLo != myLo) || (nHi != myHi);
                    }

                    // treat contested neighbor as boundary too
                    if (nWater || nContested || idBnd) {
                        float2 nCen = AxialToWorldT(nH, _HexSize);
                        float2 edge = (center + nCen)*0.5;
                        float2 inN  = normalize(center - nCen);
                        float  d    = dot(T - edge, inN);
                        if (d>0 && d<=totalO) minD2 = min(minD2, d);
                    }
                }

                fixed4 pO = texP; pO.a = _Alpha;
                fixed4 sO = fillC; sO.a = _Alpha;
                if      (minD2 <= _OutlineThickness_Primary) outCol = pO;
                else if (minD2 <= totalO)                   outCol = sO;
            }

            return outCol;
        }
        ENDCG
        }
    }
}
