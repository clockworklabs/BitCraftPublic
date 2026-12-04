
Shader "Map/TerrainGlobalMap"
{
    Properties
    {
        _DataTexture ("Hex Color Data Texture", 2D) = "white" {}
        _HexSize ("Hex Size", Float) = 10.0
        _WorldOffset ("World Offset (X, Z)", Vector) = (0, 0, 0, 0)
        _WorldScale ("World Scale (X, Y)", Vector) = (1.0, 1.0, 0, 0)
        _TextureOffset ("Texture Offset (U, V)", Vector) = (0, 0, 0, 0)
        _Alpha ("Alpha", Range(0, 1)) = 1.0

        // Outline properties:
        _OutlineThickness ("Outline Thickness (world units)", Float) = 0.5
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        
        _LandTypeTex ("Land Type Texture", 2D) = "white" {}
        
        _ExploredTexture ("Explored Texture", 2D) = "white" {}

        _UnexploredLand       ("Unexplored Land", Color) = (0.8, 0.9, 1.0, 1.0)
        _UnexploredOcean       ("Unexplored Ocean", Color) = (0.8, 0.9, 1.0, 1.0)
        
        _UnderwaterColorPower            ("Underwater Color Power",            Float) = 1.0
        _TerrainColorSoftener            ("Terrain Color Softener",            Float) = 1.0
        _ElevationLightingMultiplierMax  ("Max Elevation Lighting Multiplier", Float) = 0.4
        
        [Toggle] _UseExploration ("Use Exploration", Float) = 1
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

            sampler2D _DataTexture;
            float4 _DataTexture_TexelSize;
            float _HexSize;
            float2 _WorldOffset;
            float2 _WorldScale;
            float2 _TextureOffset;
            float _Alpha;

            // Outline uniforms:
            float _OutlineThickness;
            fixed4 _OutlineColor;
            float _OutlineFalloff;

            sampler2D _LandTypeTex;
            float4 _LandTypeTex_TexelSize;

            Texture2D _ExploredTexture;
            float3 _UnexploredLand;
            float3 _UnexploredOcean;

            float _UnderwaterColorPower;
            float _TerrainColorSoftener;
            float _ElevationLightingMultiplierMax;
            
            float _UseExploration;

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

            //-------------------------------------------------------------------------
            // frag:
            fixed4 frag(v2f i) : SV_Target
            {
                // Convert the fragment's world position to grid space (T).
                float2 T = WorldToT(i.worldXZ, _HexSize, _WorldScale, _WorldOffset, _FloatingOriginOffset);

                // Compute the current cell's axial coordinate.
                float2 hex = WorldToHex(i.worldXZ, _HexSize, _WorldScale,  _WorldOffset, _FloatingOriginOffset);
                float2 offset = HexToOffset(hex);
                float2 uv = (offset + 0.5) * _DataTexture_TexelSize.xy + _TextureOffset;
                uv = clamp(uv, 0.0, 1.0);

                // Sample the texture color.
                fixed4 texColor = tex2D(_DataTexture, uv);

                // Classify cell land type
                float2 uvLandType = clamp((offset + 0.5) * _LandTypeTex_TexelSize.xy + _TextureOffset, 0, 1);
                fixed4 landData = tex2D(_LandTypeTex, uvLandType);
                uint landType = landData.r * 255;
                float  elev01  = landData.g;
                float elevationNormalized   = elev01 * 2.0 - 1.0;       // –1…+1
                elevationNormalized         = clamp(elevationNormalized, -1.0, 1.0);
                
                bool currentIsOcean = landType == 2;
                bool currentIsLand = !currentIsOcean;

                bool currentIsValid = landType > 0;
                
                // If the cell is not valid (i.e. not water and not land), output full transparency.
                if (!currentIsValid)
                {
                    return fixed4(0, 0, 0, 0);
                }

                // For valid cells (water or land), use _Alpha for the final alpha.
                fixed4 col = texColor;
                col.a = _Alpha;

                // Compute the center of this hex in world space.
                float2 centerT = AxialToWorldT(hex, _HexSize);

                // Initialize neighbor offsets.
                float2 nbOffsets[6];
                InitNeighborOffsets(nbOffsets);

                bool explored = true;

                if (_UseExploration > 0.5)
                {
                    explored = ApplyExplorationFade_Flat(
                        float3(i.worldXZ.x, 0, i.worldXZ.y),
                        _ExploredTexture,
                        _HexSize,
                        _WorldScale,
                        _WorldOffset,
                        _FloatingOriginOffset,
                        landType,
                        _UnexploredLand,
                        _UnexploredOcean,
                        col
                    );
                }
                
                if (explored)
                {
                    //apply elevation tint on whatever col we ended up with
                    col.rgb = AdjustColorByElevation(
                        col.rgb,
                        elevationNormalized,
                        _UnderwaterColorPower,
                        _TerrainColorSoftener,
                        _ElevationLightingMultiplierMax
                    );
                }
                
                if (currentIsLand)
                {
                    // only look at water neighbors, since we want the land side of land–water borders
                    for (int j = 0; j < NUM_NEIGHBORS; j++)
                    {
                        float2 nAxial = hex + nbOffsets[j];

                        // sample & classify neighbor
                        float2 nOffset = HexToOffset(nAxial);
                        float2 nUV     = clamp((nOffset + 0.5) * _DataTexture_TexelSize.xy + _TextureOffset, 0, 1);
                        fixed4 nColor  = tex2D(_DataTexture, nUV);

                        float2 nUVType = clamp((nOffset + 0.5) * _LandTypeTex_TexelSize.xy + _TextureOffset, 0, 1);
                        fixed4 nLandTypeColor = tex2D(_LandTypeTex, nUVType);
                        uint nLandType = nLandTypeColor.r * 255;
                        bool neighborIsOcean = nLandType == 2; // Ocean

                        if (neighborIsOcean)
                        {
                            float2 nCenterT = AxialToWorldT(nAxial, _HexSize);
                            float2 edgeT    = (centerT + nCenterT) * 0.5;
                            float2 inwardN  = normalize(centerT - nCenterT);
                            float  dInside  = dot(T - edgeT, inwardN);

                            // if we're anywhere within the thickness from the edge, draw the outline
                            if (dInside > 0.0 && dInside <= _OutlineThickness)
                            {
                                fixed4 ocol = _OutlineColor;
                                if (!explored)
                                {
                                    // grayscale it:
                                    float g = dot(ocol.rgb, float3(0.299,0.587,0.114));
                                    ocol.rgb = float3(g,g,g);
                                }
                                col = ocol;
                                // once we hit one water border, we're done
                                break;
                            }
                        }
                    }
                }

                return col;
            }
            ENDCG
        }
    }
}
