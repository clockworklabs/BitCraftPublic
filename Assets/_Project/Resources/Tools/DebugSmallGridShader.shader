Shader "Debug/DebugSmallGridShader"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)

        [NoScaleOffset][SingleLineTexture] _HexHeightMap("Hex Water Height Map", 2D) = "white" {}
        [NoScaleOffset][SingleLineTexture] _HexTerrainHeightMap("Hex Terrain Height Map", 2D) = "white" {}
        _SamplingOffset("Sampling Offset", vector) = (0,0,0,0)
        _WaterPositionVerticalOffset("Water Vertical Offset", Float) = -0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull[_Cull]
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_HexHeightMap);
            TEXTURE2D(_HexTerrainHeightMap);
            SAMPLER(sampler_HexHeightMap);
            SAMPLER(sampler_HexTerrainHeightMap);
            SAMPLER(sampler_ClampPoint);

            float4 _BaseColor;
            float4 _HexHeightMap_TexelSize;
            float4 _SamplingOffset;
            float _PositionVerticalOffset;
            float3 _FloatingOriginOffset;

            #include "Assets/_Project/StaticAssets/Shaders/Lib/SampleHexHeightMap.hlsl"
            #include "Assets/_Project/StaticAssets/Shaders/Lib/HexCoordinatesUtil.hlsl"

            struct appdata
            {
                float4 pos    : POSITION;
                float3 tileCenter : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos  : SV_POSITION;
            };

            float sampleTerrainHeightMap_float(float3 samplePosition, SamplerState s) {
                float2 coordinates = positionToCoordinates(samplePosition);
                float2 offset = toOffset(coordinates);
                float2 uv = terrainMapUV(offset, _HexHeightMap_TexelSize.xy);
                half value = SAMPLE_TEXTURE2D_LOD(_HexTerrainHeightMap, s, float4(uv, 0, 0), 0).x * terrainMapValid(offset, _HexHeightMap_TexelSize.xy); // Convert unsigned to signed 2's complement
                int ivalue = value * 65535;
                return -(ivalue & 32768) + (ivalue & ~32768);
            }

            v2f vert(appdata IN)
            {
                float3 positionWS = TransformObjectToWorld(IN.pos.xyz);
                float3 samplingOffset = float3(_SamplingOffset.x, 0.0, _SamplingOffset.y);

                float2 coord = positionToSmallCoordinates(positionWS  - _FloatingOriginOffset) + samplingOffset;
                float2 center2 = smallCoordinatesToPosition(coord);
                float3 center = float3(center2.x, 0, center2.y);

                float water;
                float terrain;
                //if (isCorner(coord))
                //{
                //    ////Sample around corner to get all large tiles
                //    //float3 p1 = center + float3(0, 0, 1);
                //    //float3 p2 = center + float3(1, 0, 0);
                //    //float3 p3 = center + float3(-1, 0, 0);
                //    //water = max(sampleWaterHeightMap_float(p1, sampler_ClampPoint),
                //    //        max(sampleWaterHeightMap_float(p2, sampler_ClampPoint),
                //    //            sampleWaterHeightMap_float(p3, sampler_ClampPoint)));
                //    //terrain = max(sampleTerrainHeightMap_float(p1, sampler_ClampPoint),
                //    //          max(sampleTerrainHeightMap_float(p2, sampler_ClampPoint),
                //    //              sampleTerrainHeightMap_float(p3, sampler_ClampPoint)));
                //
                //    //Ignoring corners is much faster 
                //    water = 0;
                //    terrain = 0;
                //}
                //else
                {
                    water = sampleWaterHeightMap_float(center, sampler_ClampPoint);
                    terrain = sampleTerrainHeightMap_float(center, sampler_ClampPoint);
                }

                positionWS.y = max(water + _PositionVerticalOffset, terrain) + 0.002f; //Add a bit to avoid z fighting

                v2f OUT;
                OUT.pos = TransformWorldToHClip(positionWS);
                return OUT;
            }

            half4 frag() : SV_Target
            {
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}