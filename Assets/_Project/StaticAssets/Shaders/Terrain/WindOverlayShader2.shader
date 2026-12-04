Shader "Map/WindOverlay2"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _QuadSize ("Quad Size (pixels)", Vector) = (30, 200, 0, 0)
        _DesiredSize ("Desired Size", Vector) = (10, 100, 0, 0)
    }
    SubShader
    {
        Tags 
        { 
			"Queue"="Overlay"
			"IgnoreProjector"="True"
			"RenderType"="Transparent"
        }
        LOD 100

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

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float2 pivot : TEXCOORD1;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _QuadSize;
            float4 _DesiredSize;

            v2f vert (appdata v)
            {
                v2f o;
                
				float2 screenSize = _ScreenParams.xy;
				float orthoSizeH = _ProjectionParams.x / UNITY_MATRIX_P[1][1];
				float orthoSizeW = orthoSizeH / screenSize.y * screenSize.x;
				float2 orthoSize = float2(orthoSizeW, orthoSizeH);
                
                //Scale quad to constant screen size
                v.vertex.xz *= _DesiredSize * orthoSize / _QuadSize;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                return col;
            }
            ENDCG
        }
    }
}
