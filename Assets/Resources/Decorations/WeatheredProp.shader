Shader "Maze/Weathered Prop"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _WearTex ("Surface wear", 2D) = "white" {}
        _WearScale ("Wear tiling", Float) = 2.4
        _Glossiness ("Smoothness", Range(0,1)) = 0.25
        _Metallic ("Metallic", Range(0,1)) = 0
        _EmissionColor ("Emission", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _WearTex;
        fixed4 _Color;
        half4 _EmissionColor;
        half _Glossiness, _Metallic;
        float _WearScale;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 weights = pow(abs(normalize(IN.worldNormal)), 4);
            weights /= max(dot(weights, float3(1,1,1)), 0.0001);
            float3 p = IN.worldPos * _WearScale;
            float3 wear = tex2D(_WearTex, p.yz).rgb * weights.x
                        + tex2D(_WearTex, p.xz).rgb * weights.y
                        + tex2D(_WearTex, p.xy).rgb * weights.z;
            float scratches = smoothstep(0.61, 0.82, wear.b);
            float flecks = smoothstep(0.79, 0.98, wear.g);
            float variation = lerp(0.78, 1.13, wear.r) - scratches * 0.09 - flecks * 0.045;
            o.Albedo = _Color.rgb * variation;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(_Glossiness * (0.65 + wear.r * 0.5) - scratches * 0.07);
            o.Emission = _EmissionColor.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
