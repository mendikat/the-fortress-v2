// El rótulo (pase 0): hierro tallado a bisel, con la luna por un lado, el fuego por debajo y un destello que lo recorre. Pase 1: los textos.
// La textura lleva la distancia al borde de la letra: 0.5 es el borde.
Shader "Fort/LogoHD"
{
    Properties { _MainTex ("", 2D) = "black" {} _Clouds ("", 2D) = "gray" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Clouds; float4 _MainTex_TexelSize; float _Span, _TTime, _Heat, _Glint, _Flare;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
    v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 c : COLOR) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.c = c; return o; }
    float D(float2 uv) { return (tex2D(_MainTex, uv).r - 0.5) * 2 * _Span; }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float3 Env(float3 r, float2 q)                                          // lo que refleja el metal: noche arriba, una franja de luna, fuego abajo
            {
                float n = tex2D(_Clouds, q * 0.35 + r.xy * 0.22).r; float3 c = lerp(float3(0.035, 0.03, 0.03), float3(0.10, 0.14, 0.22), smoothstep(-0.25, 0.8, r.y));
                c += float3(0.75, 0.9, 1.2) * smoothstep(0.30, 0.62, r.y + r.x * 0.45 + (n - 0.5) * 0.7) * 0.75; c += float3(1, 0.33, 0.07) * smoothstep(0.15, 0.85, -r.y + (n - 0.5) * 0.6) * (0.26 + _Heat); return c;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy * 1.25, uv = i.uv, size = _MainTex_TexelSize.zw; float d = D(uv), w = max(fwidth(d), 1e-3), in_ = saturate(d / w + 0.5); float2 q = uv * size / 256;
                float2 g = float2(D(uv + float2(e.x, 0)) - D(uv - float2(e.x, 0)), D(uv + float2(0, e.y)) - D(uv - float2(0, e.y))) / 2.5;
                float rim = smoothstep(2.2, 3.4, d), a = tex2D(_Clouds, q * 1.1).r, b = tex2D(_Clouds, q * 3.7 + 0.3).r; float2 dent = float2(tex2D(_Clouds, q * 2.3 + float2(0.006, 0)).r - tex2D(_Clouds, q * 2.3).r, tex2D(_Clouds, q * 2.3 + float2(0, 0.006)).r - tex2D(_Clouds, q * 2.3).r);
                float3 N = normalize(float3(-g * lerp(1.9, 0.95, rim) + dent * 3.2, 1)); float3 V = normalize(float3((0.5 - uv.x) * 0.7, 0.05, 1)), R = reflect(-V, N);
                float3 metal = lerp(float3(0.62, 0.60, 0.60), float3(0.42, 0.33, 0.27), smoothstep(0.45, 0.75, a)) * (0.65 + 0.6 * b); float3 L = normalize(float3(0.55, 0.65, 0.55)), L2 = normalize(float3(-0.2, -0.85, 0.35));
                float3 c = metal * (Env(R, q) * 1.15 + float3(0.55, 0.68, 0.95) * pow(saturate(dot(N, L)), 2) * 0.75 + float3(1, 0.36, 0.09) * saturate(dot(N, L2)) * (0.16 + _Heat)); c += float3(0.9, 0.97, 1.1) * pow(saturate(dot(N, normalize(L + V))), 46) * 0.9;
                float sweep = uv.x * size.x / size.y + uv.y * 0.6 - _Glint * (size.x / size.y + 2) + 1; c += float3(1, 0.96, 0.88) * exp(-sweep * sweep * 16) * (0.25 + 1.3 * saturate(N.x * 0.7 + N.y * 0.7 + 0.15)); c *= lerp(0.5, 1, smoothstep(0, 2.6, d)); c += float3(0.7, 0.82, 1.1) * _Flare * (0.15 + 0.6 * saturate(N.y));
                c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14)); c = pow(c, 1 / 2.2);
                float sh = saturate(0.5 + D(uv + float2(-0.0022, 0.022)) / 26); sh = sh * sh * 0.9; float halo = exp(min(d, 0) * 0.17) * (1 - in_) * (0.10 + 0.25 * _Heat) * smoothstep(-28, -18, d); float A = in_ + (1 - in_) * sh;
                return float4(c * in_ + float3(1, 0.3, 0.06) * halo, A) * i.c.a;
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 x = ddx(i.uv), y = ddy(i.uv); float in_ = 0, w = max(length(x), length(y)) * _MainTex_TexelSize.z;                   // letra pequeña: varias muestras por punto, sin reducir la textura
                for (uint k = 0; k < 9; k++) { float d = (tex2Dlod(_MainTex, float4(i.uv + x * ((k % 3) / 3.0 - 0.333) + y * ((k / 3) / 3.0 - 0.333), 0, 0)).r - 0.5) * 2 * _Span; in_ += saturate(d / (w * 0.34) + 0.5 + 0.35 * saturate(w * 0.3)); }
                in_ /= 9; float sh = smoothstep(-6, 1, D(i.uv + _MainTex_TexelSize.xy * float2(-1.5, 2.5))) * 0.8;
                return float4(i.c.rgb * in_, in_ + (1 - in_) * sh) * i.c.a;
            }
            ENDCG
        }
    }
}
