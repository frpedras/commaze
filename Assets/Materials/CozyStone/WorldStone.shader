Shader "CozyMaze/World Stone"
{
    Properties
    {
        _StoneMap ("Stone color (RGB) / height (A)", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _WorldSize ("Texture size in world units", Float) = 4
        _Relief ("Surface relief", Range(0,0.12)) = 0.035
        _Smoothness ("Smoothness", Range(0,1)) = 0.16
        _Variation ("Broad color variation", Range(0,0.2)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #pragma multi_compile_instancing

        sampler2D _StoneMap;
        fixed4 _Tint;
        float _WorldSize;
        float _Relief;
        half _Smoothness;
        half _Variation;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // Project in world space so adjacent maze tiles share the same pattern.
            float3 n = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
            float3 weights = pow(abs(n), 8);
            weights /= max(weights.x + weights.y + weights.z, 0.0001);
            float3 p = IN.worldPos / max(_WorldSize, 0.01);
            float4 stone = tex2D(_StoneMap, p.zy) * weights.x
                         + tex2D(_StoneMap, p.xz) * weights.y
                         + tex2D(_StoneMap, p.xy) * weights.z;

            // Derive a shallow, world-space bump from the height channel.
            float3 dx = ddx(IN.worldPos);
            float3 dy = ddy(IN.worldPos);
            float3 r1 = cross(dy, n);
            float3 r2 = cross(n, dx);
            float determinant = dot(dx, r1);
            float3 bumped = normalize(n * max(abs(determinant), 0.000001)
                - sign(determinant) * _Relief * (ddx(stone.a) * r1 + ddy(stone.a) * r2));
            float3 tangent = WorldNormalVector(IN, float3(1, 0, 0));
            float3 bitangent = WorldNormalVector(IN, float3(0, 1, 0));
            o.Normal = normalize(float3(dot(bumped, tangent), dot(bumped, bitangent), dot(bumped, n)));
            // Gentle mineral color changes break up repetition over long corridors.
            float broad = sin(dot(IN.worldPos, float3(0.47, 0.19, 0.31)))
                        * sin(dot(IN.worldPos, float3(-0.23, 0.37, 0.52)));
            o.Albedo = stone.rgb * _Tint.rgb * (1 + broad * _Variation);
            o.Metallic = 0;
            o.Smoothness = _Smoothness;
            o.Occlusion = 1;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
