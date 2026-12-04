
Shader "Map/ExploredGlobalMapOverlay"
{
    Properties
    {
        _HexSize ("Hex Size", Float) = 10.0
        _WorldOffset ("World Offset (X, Z)", Vector) = (0, 0, 0, 0)
        _WorldScale ("World Scale (X, Y)", Vector) = (1.0, 1.0, 0, 0)
        _TextureOffset ("Texture Offset (U, V)", Vector) = (0, 0, 0, 0)
        _Alpha ("Alpha", Range(0, 1)) = 1.0

        _ExploredTexture ("Explored Texture", 2D) = "white" {}

        _ShadowColor       ("Unexplored Shadow Color", Color) = (0.1, 0.1, 0.1, 1.0)
        _ShadowStrength ("Unexplored Shadow Strength (world)", Float) = 1.0
        _ShadowFadeDistance ("Unexplored Shadow Distance (world)", Float) = 1.0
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

            float _HexSize;
            float2 _WorldOffset;
            float2 _WorldScale;
            float2 _TextureOffset;
            float _Alpha;

            Texture2D _ExploredTexture;
            
            float4 _ShadowColor;
            float _ShadowStrength;
            float _ShadowFadeDistance;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 worldXZ : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.worldXZ = worldPos.xz;
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 outCol = fixed4(0,0,0,0);

                ApplyExplorationOverlay_float(
                    float3(i.worldXZ.x, 0, i.worldXZ.y),
                    _ExploredTexture,
                    _HexSize,
                    _WorldScale,
                    _WorldOffset,
                    _FloatingOriginOffset,
                    _ShadowColor,
                    _ShadowStrength,
                    _ShadowFadeDistance,
                    outCol
                );
                
                return outCol;
            }
            ENDCG
        }
    }
}
