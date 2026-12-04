Shader "Map/ChunkGridWorldOverlay"
{
    Properties
    {
        [Header(Grid Appearance)]
        _GridColor ("Grid Color", Color) = (1, 1, 1, 0.5)
        _GridWidth ("Grid Line Width (world units)", Range(1, 100)) = 20
        
        [Header(Hex Settings)]
        _HexSize ("Hex Size", Float) = 10.0
        _WorldOffset ("World Offset (X, Z)", Vector) = (0, 0, 0, 0)
        _WorldScale ("World Scale (X, Y)", Vector) = (1.0, 1.0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Assets/_Project/StaticAssets/Shaders/Lib/GlobalWorldMapUtils.cginc"

            float3 _FloatingOriginOffset;
            
            float4 _GridColor;
            float _GridWidth;
            
            float _HexSize;
            float2 _WorldOffset;
            float2 _WorldScale;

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
                // Calculate chunk size in world units (matching GlobalWorldMapUtils.cginc)
                // innerRadius = hexSize * 0.866025404 (sqrt(3)/2)
                // outerRadius = hexSize
                float innerRadius = _HexSize * 0.866025404;
                float outerRadius = _HexSize;
                
                // Chunk dimensions: 32 large hexes per chunk
                // X direction: 32 * 2 * innerRadius
                // Z direction: 32 * 0.75 * 2 * outerRadius (hex stagger pattern)
                float2 chunkSizeWorld = float2(32.0 * 2.0 * innerRadius, 32.0 * 0.75 * 2.0 * outerRadius);
                
                // Convert world position to chunk-relative position
                // Apply the same offset adjustment as in GlobalWorldMapUtils
                float2 offsetPos = i.worldXZ - _FloatingOriginOffset.xz - _WorldOffset;
                float2 chunkPos = offsetPos / chunkSizeWorld + float2(0.5, 0.5);
                
                // Get fractional position within chunk (0-1 range)
                float2 fracPos = frac(chunkPos);
                
                // Calculate distance to nearest chunk boundary
                // Boundaries are at fracPos = 0 or 1
                float2 distToMin = fracPos * chunkSizeWorld;
                float2 distToMax = (1.0 - fracPos) * chunkSizeWorld;
                float2 minDist = min(distToMin, distToMax);
                float edgeDist = min(minDist.x, minDist.y);
                
                // Draw line if within width
                float halfWidth = _GridWidth * 0.5;
                if (edgeDist <= halfWidth)
                {
                    // Soft edge falloff for anti-aliasing
                    float alpha = 1.0 - smoothstep(halfWidth * 0.5, halfWidth, edgeDist);
                    return fixed4(_GridColor.rgb, _GridColor.a * alpha);
                }
                
                return fixed4(0, 0, 0, 0);
            }
            ENDCG
        }
    }

    Fallback Off
}
