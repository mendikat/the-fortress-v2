// Chispas y pavesas: color por vértice, se suma.
Shader "Fort/GlowHD"
{
    SubShader
    {
        Tags { "Queue"="Transparent+50" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 c : COLOR) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.c = c; return o; }
            float4 frag(v2f i) : SV_Target { float a = saturate(1 - length(i.uv * 2 - 1)); return float4(i.c.rgb * a * a, 0); }
            ENDCG
        }
    }
}
