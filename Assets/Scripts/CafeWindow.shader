Shader "CozyMaze/Rainy Cafe Window"
{
    Properties { _Warmth ("Window warmth", Range(0, 1)) = 0.35 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Warmth;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float hash(float n) { return frac(sin(n * 127.1 + 31.7) * 43758.5453); }
            float3 city(float2 uv, float scale, float seed, float baseHeight)
            {
                float cell = floor(uv.x * scale);
                float h = baseHeight + hash(cell + seed) * .22;
                float roof = step(uv.y, h);
                float3 wall = lerp(float3(.075,.13,.16), float3(.15,.23,.25), hash(cell + seed + 9));
                float2 grid = float2(uv.x * scale * 4, uv.y * 19);
                float2 f = frac(grid);
                float pane = step(.23,f.x)*step(f.x,.70)*step(.25,f.y)*step(f.y,.72);
                float lit = step(.58,hash(floor(grid.x)+floor(grid.y)*37+seed));
                wall = lerp(wall, float3(.91,.61,.29), pane * lit * _Warmth);
                return lerp(float3(-1,-1,-1), wall, roof);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float3 col = lerp(float3(.31,.43,.45), float3(.105,.22,.28), uv.y);
                float3 farCity = city(uv, 7, 11, .38);
                if (farCity.x >= 0) col = farCity * 1.24;
                float3 nearCity = city(uv, 5, 47, .22);
                if (nearCity.x >= 0) col = nearCity * .83;
                // Fine falling streaks with individual speeds and staggered starts.
                float lane = floor(uv.x * 47);
                float speed = .22 + hash(lane + 71) * .35;
                float y = frac(uv.y + _Time.y * speed + hash(lane + 19));
                float x = frac(uv.x * 47) - (.18 + .64 * hash(lane + 37));
                float streak = (1-smoothstep(.008,.045,abs(x))) *
                    smoothstep(.70,.80,y) * (1-smoothstep(.83,.99,y));
                float lane2 = floor(uv.x * 19);
                float y2 = frac(uv.y * 2 + _Time.y * (.12 + hash(lane2+3)*.10) + hash(lane2+5));
                float x2 = frac(uv.x*19)-(.2+.6*hash(lane2+23));
                float trail = (1-smoothstep(.012,.065,abs(x2))) * smoothstep(.62,.85,y2) * (1-smoothstep(.88,1,y2));
                col = lerp(col, float3(.64,.77,.77), saturate(streak*.62+trail*.28));
                float edge = smoothstep(0,.09,min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
                col *= lerp(.75,1,edge);
                fixed4 result = fixed4(col,1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }
}
