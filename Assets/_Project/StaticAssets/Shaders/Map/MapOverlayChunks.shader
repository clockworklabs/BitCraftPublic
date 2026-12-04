shader "Map/MapOverlayChunks"
{
	Properties
	{
		_Color ("Color", Color) = (1, 1, 1, 1)
		_LineWidthPx("Line width (pixels)", Float) = 2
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
			
			struct appdata_t
			{
				float4 vertex   : POSITION;
				float3 normal: NORMAL;
				float2 texcoord : TEXCOORD0;
			};

			struct v2f
			{
				float4 vertex   : SV_POSITION;
			};

			float4 _Color;
			float _LineWidthPx;
			
			v2f vert(appdata_t IN)
			{
				//Offset verts based on zoom level
				float2 screenSize = _ScreenParams.xy;
				float orthoSizeH = _ProjectionParams.x / UNITY_MATRIX_P[1][1];
				float3 pixelSize = (orthoSizeH / screenSize.y, 0, orthoSizeH / screenSize.y);

				v2f OUT;
				OUT.vertex = UnityObjectToClipPos(IN.vertex + IN.normal * pixelSize);
				return OUT;
			}

			fixed4 frag(v2f IN) : SV_Target
			{
				return _Color;
			}
		ENDCG
		}
	}
}