// Texturas de 8 bits con la paleta y las 32 sombras del juego original: la oscuridad crece con la distancia.
Shader "Fort/World"
{
    Properties
    {
        _MainTex ("Tesela", 2D) = "white" {}
        _Alpha ("Alfa", Float) = 1
        _ZWrite ("ZWrite", Float) = 1
        _Dst ("Destino", Float) = 0
        _Extra ("Sombra propia", Float) = 0
        _Bias ("Hacia la cámara", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" }
        Cull Off ZWrite [_ZWrite] Blend SrcAlpha [_Dst] Offset [_Bias], [_Bias]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FortShades;
            float _Alpha, _Extra, _FortNumShades, _FortFog;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 sh : TEXCOORD1; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float2 s : TEXCOORD1)
            {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv;
                o.sh = float2(s.x + _Extra, -UnityObjectToViewPos(v.xyz).z); return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float c = floor(tex2D(_MainTex, i.uv).r * 255 + 0.5);
                clip(254.5 - c);
                float s = clamp(floor(i.sh.x + i.sh.y * _FortFog), 0, _FortNumShades - 1);
                return fixed4(tex2D(_FortShades, float2((c + 0.5) / 256, (s + 0.5) / _FortNumShades)).rgb, _Alpha);
            }
            ENDCG
        }
    }
}
