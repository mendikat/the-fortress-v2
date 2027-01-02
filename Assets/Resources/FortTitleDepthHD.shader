// Solo la profundidad de lo que no se mueve, antes que nada, para no iluminar lo que luego queda tapado.
Shader "Fort/TitleDepthHD"
{
    SubShader
    {
        Tags { "Queue"="Geometry-10" }
        Cull Off
        Pass
        {
            ColorMask 0
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _TMirror;
            struct v2f { float4 pos : SV_POSITION; float y : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.y = v.y; o.pos = mul(UNITY_MATRIX_VP, float4(v.xyz, 1)); return o; }
            float4 frag(v2f i) : SV_Target { if (_TMirror > 0.5) clip(i.y + 0.04); return 0; }
            ENDCG
        }
    }
}
