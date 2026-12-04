shader "Map/MapOverlayEmpires"
{
	Properties
	{
		_MapTexture ("Empire Overlay Texture", 2D) = "white" {}
		_ExploredChunksTexture ("Explored Chunks Texture", 2D) = "white" {}
		_DefaultOpacity ("Default Opacity", Range(0, 1)) = 0.5

		[Header(Mouse Over)]
		_MouseOverOpacity ("MouseOver Opacity", Range(0, 1)) = 0.75
		_MouseOverAnimationDuration ("MouseOver Animation Duration", Float) = 0.3

		[Header(Zoom)]
		_ZoomInOrthoSize("Zoomed In Ortho Size", Float) = 300
		_ZoomOutOrthoSize("Zoomed Out Ortho Size", Float) = 800
		_ZoomInOpacity("Zoomed In Opacity", Range(0, 1)) = 0.1
		_ZoomOutOpacity("Zoomed Out Opacity", Range(0, 1)) = 1

		[Header(Fade)]
		_FadeSizeZoomInPx("Zoomed In Fade Size (Px)", Float) = 30
		_FadeSizeZoomOutPx("Zoomed Out Fade Size (Px)", Float) = 60
		_FadeOrthoSizeZoomIn("Zoomed In Fade Ortho Size", Float) = 300
		_FadeOrthoSizeZoomOut("Zoomed Out Fade Ortho Size", Float) = 2000
		_FadeBorderSizePx("Fade Border Size (Px with 'Fill Opacity')", Float) = 2
		_FadeInternalOpacity("Fill Opacity", Range(0, 1)) = 0
		_FadeBorderOpacity("Perimiter Opacity", Range(0, 1)) = 1
	}

	SubShader
	{
		Tags
		{ 
			"Queue"="Overlay" 
			"IgnoreProjector"="True" 
			"RenderType"="Transparent" 
			"PreviewType"="Plane"
			"CanUseSpriteAtlas"="True"
		}

		Cull Off
		Lighting Off
		ZWrite Off
        ZTest Off
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
		CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			#include "Assets/_Project/StaticAssets/Shaders/Lib/HexCoordinatesUtil.hlsl"
			
			struct appdata_t
			{
				float4 vertex   : POSITION;
				float2 texcoord : TEXCOORD0;
			};

			struct v2f
			{
				float4 vertex   : SV_POSITION;
				float2 texcoord  : TEXCOORD0;
				float3 worldPos : TEXCOORD1;
			};
			
			v2f vert(appdata_t IN)
			{
				v2f OUT;
				OUT.vertex = UnityObjectToClipPos(IN.vertex);
				OUT.texcoord = IN.texcoord;
				OUT.worldPos = mul(unity_ObjectToWorld, IN.vertex.xyz);

				return OUT;
			}

			Texture2D _MapTexture;
			Texture2D _ExploredChunksTexture;
			float4 _MapTexture_TexelSize;

			float _DefaultOpacity;
			float _MouseOverOpacity;
			float _MouseOverAnimationDuration;

			float _ZoomInOrthoSize;
			float _ZoomOutOrthoSize;
			float _ZoomInOpacity;
			float _ZoomOutOpacity;

			float _FadeSizeZoomInPx;
			float _FadeSizeZoomOutPx;
			float _FadeOrthoSizeZoomIn;
			float _FadeOrthoSizeZoomOut;
			float _FadeBorderSizePx;
			float _FadeInternalOpacity;
			float _FadeBorderOpacity;

			float4 _ColorLookupArray[1024];
			float _MouseOverTimestamps[1024]; //Positive value == timestamp when mouse entered empire, negative value == timestamp when mouse left empire
			float3 _FloatingOriginOffset;

			uint GetEmpireIndex(float2 chunkXY)
			{
				uint2 empireIndex2 = _MapTexture.Load(int3(chunkXY, 0)).rg * uint2(255, 255);
				uint empireIndex = (empireIndex2.y << 8) + empireIndex2.x;
				return empireIndex;
			}

			int IsChunkExplored(float2 chunkXY)
			{
				int isExplored = _ExploredChunksTexture.Load(int3(chunkXY, 0)).r * 255;
				return isExplored;
			}

			fixed4 frag(v2f IN) : SV_Target
			{
				float2 screenSize = _ScreenParams.xy;
				float orthoSizeH = _ProjectionParams.x / UNITY_MATRIX_P[1][1];
				float orthoSizeW = orthoSizeH / screenSize.y * screenSize.x;
				float2 orthoSize = float2(orthoSizeW, orthoSizeH);
				float3 worldPos = IN.worldPos - _FloatingOriginOffset;


				//Zoom-based opacity
				float zoomT = clamp((orthoSizeH - _ZoomInOrthoSize) / (_ZoomOutOrthoSize - _ZoomInOrthoSize), 0, 1);
				float zoomOpacity = lerp(_ZoomInOpacity, _ZoomOutOpacity, zoomT);


				//Check if pixel is inside world bounds
				float2 hexCoordinates = positionToCoordinates(worldPos);
				float2 offset = toOffset(hexCoordinates);
				int2 xy = offset;

				uint2 empireIndex2 = _MapTexture.Load(int3(xy, 0)).rg * uint2(255, 255);
				uint empireIndex = (empireIndex2.y << 8) + empireIndex2.x;
				
				int2 insideBorder2_00 = step(float2(0,0), xy);
				int2 insideBorder2_wh = int2(1,1) - step(_MapTexture_TexelSize.zw * float2(32, 32), xy);
				int2 insideBorder2 = min(insideBorder2_00, insideBorder2_wh);
				int insideWorldOpacityMul = min(insideBorder2.x, insideBorder2.y); //0 if outside world bounds, 1 if inside
				
				
				//#region Fade
				//TODO do we need fade at edges of the map?
				float2 chunkSizeWorld = float2(32 * 2 * innerRadius, 32 * 0.75 * 2 * outerRadius);
				float2 chunk = worldPos.xz / chunkSizeWorld + float2(0.25 / 32, 0.5 / 32); //Offset makes overlay chunks align better with real chunks;

				uint index = GetEmpireIndex(chunk);
				//Direct neighbors
				uint indYn = GetEmpireIndex(chunk - float2(0, 1));
				uint indXn = GetEmpireIndex(chunk - float2(1, 0));
				uint indXp = GetEmpireIndex(chunk + float2(1, 0));
				uint indYp = GetEmpireIndex(chunk + float2(0, 1));
				//Diagonal neighbors
				uint indXnYn = GetEmpireIndex(chunk + float2(-1, -1));
				uint indXpYn = GetEmpireIndex(chunk + float2(1, -1));
				uint indXnYp = GetEmpireIndex(chunk + float2(-1, 1));
				uint indXpYp = GetEmpireIndex(chunk + float2(1, 1));

				float fadeSizeT = clamp((orthoSizeH - _FadeOrthoSizeZoomIn) / (_FadeOrthoSizeZoomOut - _FadeOrthoSizeZoomIn), 0, 1);
				float fadeSize = lerp(_FadeSizeZoomInPx, _FadeSizeZoomOutPx, fadeSizeT);
				float4 fadeSizePx4 = float4(fadeSize, fadeSize, fadeSize, fadeSize);
				float4 fadeBorderSizePx4 = float4(_FadeBorderSizePx, _FadeBorderSizePx, _FadeBorderSizePx, _FadeBorderSizePx);

				//Offset from chunk edge [0..1]
				float2 chunkModP = chunk % float2(1, 1);
				float2 chunkModN = float2(1, 1) - chunkModP;
				float4 chunkMod = 1 - float4(chunkModP, chunkModN);
				float4 chunkModDiag = 1 - float4(min(chunkModN.x, chunkModN.y), min(chunkModP.x, chunkModN.y), min(chunkModN.x, chunkModP.y), min(chunkModP.x, chunkModP.y));

				//Offset from chunk edge (px)
				float2 chunksOnScreen = orthoSize * float2(2, 2) / chunkSizeWorld;
				float2 chunkSizeScreen = screenSize / chunksOnScreen;
				float4 chunkModScreen = chunkMod * float4(chunkSizeScreen, chunkSizeScreen);
				chunkModScreen = 1 - clamp((chunkModScreen - fadeBorderSizePx4) / fadeSizePx4, 0, 1);
				float4 chunkModDiagScreen = chunkModDiag * float4(chunkSizeScreen, chunkSizeScreen);
				chunkModDiagScreen = 1 - clamp((chunkModDiagScreen - fadeBorderSizePx4) / fadeSizePx4, 0, 1);
				
				//Calculate border opacity. Vectorized version of
				//float aXn = chunkModN.x * clamp(abs(index - indXn), 0, 1);
				//float aYn = chunkModN.y * clamp(abs(index - indYn), 0, 1);
				//float aXp = chunkModP.x * clamp(abs(index - indXp), 0, 1);
				//float aYp = chunkModP.y * clamp(abs(index - indYp), 0, 1);
				int4 ind4Diff = int4(indXp, indYp, indXn, indYn) - index; //Order must match with chunkMod
				float4 borderAlphaStraight4 = chunkModScreen * clamp(abs(ind4Diff), 0, 1);
				int4 indDiag4Diff = int4(indXnYn, indXpYn, indXnYp, indXpYp) - index; //Order must match with chunkModDiag
				float4 borderAlphaDiag4 = chunkModDiagScreen * clamp(abs(indDiag4Diff), 0, 1);

				float4 borderT4 = max(borderAlphaStraight4, borderAlphaDiag4);
				float borderT = max(borderT4.x, max(borderT4.y, max(borderT4.z, borderT4.w)));
				float borderOpacityMul = lerp(_FadeInternalOpacity, _FadeBorderOpacity, borderT);
				//#endregion Fade


				//Check if chunk is explored
				insideWorldOpacityMul *= IsChunkExplored(chunk);


				//Mouse over opacity
				float mouseTime = _MouseOverTimestamps[index];
				float t = clamp(_Time.y - abs(mouseTime), 0, _MouseOverAnimationDuration) / _MouseOverAnimationDuration;
				t = (t - 0.5) * sign(mouseTime) + 0.5;
				float mouseOverOpacityMul = lerp(_DefaultOpacity, _MouseOverOpacity, t);
				

				float4 color = _ColorLookupArray[index];
				color.a *= borderOpacityMul * mouseOverOpacityMul * zoomOpacity * insideWorldOpacityMul;
				return color;
			}
		ENDCG
		}
	}
}



/* Old tile-based shader
shader "Map/MapOverlayEmpires"
{
	Properties
	{
		_MapTexture ("Empire Overlay Texture", 2D) = "white" {}
		_DefaultOpacity ("Default Opacity", Float) = 0.5
		_MouseOverOpacity ("MouseOver Opacity", Float) = 0.75
		_MouseOverAnimationDuration ("MouseOver Animation Duration", Float) = 0.3
	}

	SubShader
	{
		Tags
		{ 
			"Queue"="Overlay" 
			"IgnoreProjector"="True" 
			"RenderType"="Transparent" 
			"PreviewType"="Plane"
			"CanUseSpriteAtlas"="True"
		}

		Cull Off
		Lighting Off
		ZWrite Off
        ZTest Off
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
		CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			#include "Assets/_Project/StaticAssets/Shaders/Lib/HexCoordinatesUtil.hlsl"
			
			struct appdata_t
			{
				float4 vertex   : POSITION;
				float2 texcoord : TEXCOORD0;
			};

			struct v2f
			{
				float4 vertex   : SV_POSITION;
				float2 texcoord  : TEXCOORD0;
				float3 worldPos : TEXCOORD1;
			};
			
			v2f vert(appdata_t IN)
			{
				v2f OUT;
				OUT.vertex = UnityObjectToClipPos(IN.vertex);
				OUT.texcoord = IN.texcoord;
				OUT.worldPos = mul(unity_ObjectToWorld, IN.vertex.xyz);

				return OUT;
			}

			Texture2D _MapTexture;
			float4 _MapTexture_TexelSize;

			float _DefaultOpacity;
			float _MouseOverOpacity;
			float _MouseOverAnimationDuration;

			float4 _ColorLookupArray[1024];
			float _MouseOverTimestamps[1024]; //Positive value == timestamp when mouse entered empire, negative value == timestamp when mouse left empire

			uint Map_uint_RG16(float3 worldPos) //Similar to Map_float in Map.hlsl
			{
				float2 hexCoordinates = positionToCoordinates(worldPos);
				float2 offset = toOffset(hexCoordinates);

				int2 xy = round(offset);
				uint2 empireIndex2 = _MapTexture.Load(int3(xy, 0)).rg * uint2(255, 255);
				uint empireIndex = (empireIndex2.y << 8) + empireIndex2.x;
				
				int2 insideBorder2_00 = step(float2(0,0), xy);
				int2 insideBorder2_wh = int2(1,1) - step(_MapTexture_TexelSize.zw, xy);
				int2 insideBorder2 = min(insideBorder2_00, insideBorder2_wh);
				int insideBorder = min(insideBorder2.x, insideBorder2.y); //0 if outside, 1 if inside
				
				return empireIndex * insideBorder;
			}

			fixed4 frag(v2f IN) : SV_Target
			{
				//Get empire color
				uint index = Map_uint_RG16(worldPos);
				float4 color = _ColorLookupArray[index];
				
				//Determine opacity
				float mouseTime = _MouseOverTimestamps[index];
				float t = clamp(_Time.y - abs(mouseTime), 0, _MouseOverAnimationDuration) / _MouseOverAnimationDuration;
				t = (t - 0.5) * sign(mouseTime) + 0.5;
				float opacityMul = lerp(_DefaultOpacity, _MouseOverOpacity, t);
				color.a *= opacityMul;

				return color;
			}
		ENDCG
		}
	}
}
//*/