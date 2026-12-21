Shader "Skybox/Cozy Daylight"
{
    Properties
    {
        _ZenithColor ("High sky", Color) = (0.28, 0.53, 0.76, 1)
        _HorizonColor ("Horizon haze", Color) = (0.88, 0.81, 0.68, 1)
        _GroundColor ("Below horizon", Color) = (0.62, 0.63, 0.59, 1)
        _CloudColor ("Sunlit clouds", Color) = (1, 0.94, 0.82, 1)
        _CloudShade ("Cloud shade", Color) = (0.67, 0.72, 0.76, 1)
        _CloudScale ("Cloud scale", Range(0.3, 3)) = 1.05
        _CloudCover ("Cloud coverage", Range(0, 1)) = 0.35
        _CloudSpeed ("Cloud drift", Range(0, 0.03)) = 0.004
        _SunDirection ("Direction toward sun", Vector) = (-0.08682, 0.98481, 0.15038, 0)
        _SunColor ("Sun color", Color) = (1, 0.89, 0.68, 1)
        _SunRadius ("Sun radius (degrees)", Range(0.2, 4)) = 1.15
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _ZenithColor, _HorizonColor, _GroundColor, _CloudColor, _CloudShade, _SunColor;
            float4 _SunDirection;
            float _CloudScale, _CloudCover, _CloudSpeed, _SunRadius;

            struct appdata
            {
                float4 vertex : POSITION;
            };
            struct v2f
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float noise21(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(cell), hash21(cell + float2(1, 0)), f.x),
                            lerp(hash21(cell + float2(0, 1)), hash21(cell + 1), f.x), f.y);
            }

            float cloudNoise(float2 p)
            {
                // Rotate each octave to avoid a visible grid in the cloud edges.
                const float2x2 turn = float2x2(0.8, -0.6, 0.6, 0.8);
                float n = 0.5 * noise21(p);
                p = mul(turn, p) * 2.03 + 17.1;
                n += 0.25 * noise21(p);
                p = mul(turn, p) * 2.01 + 9.2;
                n += 0.125 * noise21(p);
                p = mul(turn, p) * 2.04 + 13.7;
                n += 0.0625 * noise21(p);
                return n * 1.0666667;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.direction);
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));
                float altitude = saturate(dir.y);
                float3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(altitude, 0.45));
                sky = lerp(sky, _GroundColor.rgb, smoothstep(0, 0.4, -dir.y));

                // A broad warm halo and a softly edged solar disc.
                sky += _SunColor.rgb * (0.10 * pow(sunDot, 12) + 0.22 * pow(sunDot, 128));
                float sunDistance = length(dir - sunDir);
                float radius = radians(_SunRadius);
                float aa = max(fwidth(sunDistance), 0.0004);
                float disc = 1 - smoothstep(radius - aa, radius + aa, sunDistance);
                sky = lerp(sky, _SunColor.rgb * 1.35, disc);

                // Project the cloud layer onto the sky. Fade it into the horizon haze.
                float horizonFade = smoothstep(0.035, 0.23, dir.y);
                float2 p = dir.xz / max(dir.y, 0.065) * _CloudScale;
                p += _Time.y * _CloudSpeed * float2(0.8, 0.3);
                p += float2(8.4, 3.1);
                float n = cloudNoise(p);
                float threshold = lerp(0.68, 0.43, _CloudCover);
                float clouds = smoothstep(threshold, threshold + 0.15, n) * horizonFade;
                float body = smoothstep(threshold + 0.025, threshold + 0.20, n);
                float warmth = saturate(0.42 + body * 0.50 + pow(sunDot, 8) * 0.18);
                float3 cloudColor = lerp(_CloudShade.rgb, _CloudColor.rgb, warmth);
                cloudColor += _SunColor.rgb * pow(sunDot, 32) * 0.12;
                return half4(lerp(sky, cloudColor, clouds), 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
