Shader "CozyMaze/Pyramid Sunbeam"
{
    Properties { _Tint ("Sunlight", Color) = (1,0.72,0.39,1) _Opacity ("Opacity", Range(0,0.3)) = 0.075 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Tint;
            float _Opacity;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; float height : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos.xyz - world;
                o.height = v.uv.y;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float facing = abs(dot(normalize(i.normal), normalize(i.view)));
                float fade = smoothstep(0,.18,i.height) * (1-smoothstep(.86,1,i.height));
                float a = _Opacity * pow(facing, 1.4) * fade;
                return fixed4(_Tint.rgb, a);
            }
            ENDCG
        }
    }
}
