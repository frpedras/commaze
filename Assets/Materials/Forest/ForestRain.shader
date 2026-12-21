Shader "CozyMaze/Forest Rain"
{
    Properties
    {
        _Ring ("Ground ripple", Float) = 0
        _Splash ("Splash droplet", Float) = 0
        _ImpactRadius ("Impact radius", Float) = 5
        _ImpactCenter ("Impact center", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Ring, _Splash, _ImpactRadius;
            float4 _ImpactCenter;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float eyeDepth : TEXCOORD1; float2 worldXZ : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.eyeDepth = -UnityObjectToViewPos(v.vertex).z;
                o.worldXZ = mul(unity_ObjectToWorld, v.vertex).xz;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float streak = (1 - smoothstep(.08, .68, abs(p.x)))
                             * (1 - smoothstep(.45, 1, abs(p.y)));
                float ring = 1 - smoothstep(.035, .14, abs(length(p) - .72));
                float droplet = 1 - smoothstep(.25, .95, length(p));
                // Close streaks can stretch across the screen as the camera moves.
                float nearFade = lerp(smoothstep(1.0, 3.0, i.eyeDepth), 1.0, max(_Ring, _Splash));
                float opacity = lerp(lerp(streak, ring, _Ring), droplet, _Splash);
                float distanceToPlayer = distance(i.worldXZ, _ImpactCenter.xz);
                float rangeFade = 1 - smoothstep(max(0, _ImpactRadius - .5), _ImpactRadius, distanceToPlayer);
                float impactFade = lerp(1, rangeFade, max(_Ring, _Splash));
                return fixed4(i.color.rgb, i.color.a * opacity * nearFade * impactFade);
            }
            ENDCG
        }
    }
}
