Shader "CozyMaze/Warm Village Window"
{
    Properties { _Glow ("Window glow", Color) = (1, 0.63, 0.25, 1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Glow;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float glow = 1 - .30 * length(i.uv - .5);
                return fixed4(_Glow.rgb * glow, 1);
            }
            ENDCG
        }
    }
}
