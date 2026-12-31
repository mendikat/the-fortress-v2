// El arma en la mano (la tiñe la luz que hay donde está el jugador) y los rayos del tesla (con _Add).
Shader "Fort/HudHD"
{
    Properties { _MainTex ("", 2D) = "white" {} _Tint ("", Color) = (1,1,1,1) _Own ("Fuego propio", Float) = 0 _Dst ("", Float) = 10 }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha [_Dst]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Tint; float _Own;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 c : COLOR) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.c = c; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv); float hot = smoothstep(0.8, 1, t.r) * smoothstep(0.55, 0.8, t.g) * _Own;
                t.rgb = pow(saturate(pow(t.rgb, 2.2) * lerp(_Tint.rgb, 1.6, hot)), 1 / 2.2); return t * i.c;
            }
            ENDCG
        }
    }
}
