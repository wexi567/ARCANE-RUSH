Shader "ArcaneRush/GLTF Vertex Color Lit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _UseVertexColor ("Use Vertex Colors", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _BaseMap;
        fixed4 _BaseColor;
        half _UseVertexColor;

        struct Input
        {
            float2 uv_BaseMap;
            fixed4 color : COLOR;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 texel = tex2D(_BaseMap, IN.uv_BaseMap);
            fixed3 vertexTint = lerp(fixed3(1,1,1), IN.color.rgb, saturate(_UseVertexColor));
            fixed4 albedo = texel * _BaseColor;
            o.Albedo = albedo.rgb * vertexTint;
            o.Alpha = albedo.a;
        }
        ENDCG
    }

    FallBack "Standard"
}
