// Paredes, suelos y techos con relieve: la altura va en el alfa de la textura. Con _Cut, las rejas (el alfa es el hueco).
Shader "Fort/WorldHD"
{
    Properties
    {
        _MainTex ("Superficie", 2D) = "white" {}
        _Grain ("Grano", 2D) = "gray" {}
        _Depth ("Hondura (m)", Float) = 0.05
        _Spec ("Brillo", Float) = 0.25
        _Gloss ("Pulido", Float) = 24
        _Puddle ("Charcos", Float) = 0
        _Seal ("Sello que luce", Float) = 0
        [Toggle] _Cut ("Reja", Float) = 0
        _Mask ("Suavizado", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" }
        Cull Off AlphaToMask [_Mask]
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortHD.cginc"
            sampler2D _MainTex, _Grain; float _Depth, _Spec, _Gloss, _Puddle, _Seal, _Cut;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float shade : TEXCOORD2; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float2 s : TEXCOORD1) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = float2(uv.x, 1 - uv.y); o.w = mul(unity_ObjectToWorld, v).xyz; o.shade = s.x; return o; }

            float4 frag(v2f i) : SV_Target
            {
                float3 V = _WorldSpaceCameraPos - i.w; float dist = length(V); V /= dist; float2 gx = ddx(i.uv), gy = ddy(i.uv); float3 px = ddx(i.w), py = ddy(i.w), Ng = normalize(cross(py, px)); if (dot(Ng, V) < 0) Ng = -Ng;
                float3 a = cross(py, Ng), b = cross(Ng, px), T = a * gx.x + b * gy.x, B = a * gx.y + b * gy.y; T = T / max(length(T), 1e-9); B = B / max(length(B), 1e-9); if (dot(px, a) < 0) { T = -T; B = -B; }
                float2 uv = i.uv; float3 N = Ng; float h = 1, cover = 1; float3 col;
                if (_Cut > 0.5)
                {
                    float4 t = tex2D(_MainTex, uv); cover = saturate((t.a - 0.5) / max(fwidth(t.a), 0.0001) + 0.5); clip(cover - 0.05); col = Lin(t.rgb); N = normalize(Ng + T * (0.5 - frac(uv.x * 8)) * 2);
                }
                else
                {
                    float near = saturate((11 - dist) / 5) * saturate(dot(V, Ng) * 5 - 0.4); float3 v = float3(dot(V, T), dot(V, B), max(dot(V, Ng), 0.12));
                    if (near > 0)                                              // el ojo entra en las juntas (paralaje por pasos)
                    {
                        const int S = 20; float2 step = -v.xy / v.z * _Depth * 0.25 * near / S; float ray = 1, hh = tex2Dgrad(_MainTex, uv, gx, gy).a, last = hh; int k = 0;
                        [loop] for (; k < S && hh < ray; k++) { last = hh; ray -= 1.0 / S; uv += step; hh = tex2Dgrad(_MainTex, uv, gx, gy).a; }
                        if (k > 0) { float x = ray - hh, y = last - ray - 1.0 / S; uv -= step * saturate(x / min(x + y, -1e-4)); }
                    }
                    float4 t = tex2Dgrad(_MainTex, uv, gx, gy); h = t.a; col = Lin(t.rgb);
                    float e = max(1.0 / 512, 0.7 * max(length(gx), length(gy))); float2 s = float2(tex2Dgrad(_MainTex, uv + float2(e, 0), gx, gy).a - tex2Dgrad(_MainTex, uv - float2(e, 0), gx, gy).a, tex2Dgrad(_MainTex, uv + float2(0, e), gx, gy).a - tex2Dgrad(_MainTex, uv - float2(0, e), gx, gy).a) * _Depth * 1.5 / (8 * e);
                    float fine = saturate((7 - dist) / 5);                       // grano fino al acercarse
                    if (fine > 0) { float2 q = uv * 5; gx *= 5; gy *= 5; float d0 = tex2Dgrad(_Grain, q, gx, gy).r; col *= 1 + (d0 - 0.5) * 0.7 * fine; s += float2(tex2Dgrad(_Grain, q + float2(0.003, 0), gx, gy).r - d0, tex2Dgrad(_Grain, q + float2(0, 0.003), gx, gy).r - d0) * 1.5 * fine * (0.4 + h); }
                    s = clamp(s, -1.6, 1.6); N = normalize(Ng - T * s.x - B * s.y);
                }
                float ao = Corners(i.w, Ng) * (_Cut > 0.5 ? 1 : lerp(0.5, 1, smoothstep(0.05, 0.5, h)));
                float wet = _Puddle * smoothstep(0.012, 0.03, col.b - col.r * 0.55) ; if (wet > 0) N = normalize(lerp(N, Ng, wet));
                Mat m; m.albedo = col; m.spec = _Spec * lerp(0.35, 1, h) * (0.5 + 2 * dot(col, 0.333)) + wet; m.gloss = lerp(_Gloss, 220, wet); m.wrap = 0;
                Out o = Lights(i.w, N, Ng, V, i.shade, ao, m, true); float3 r = col * o.dif + o.spec;
                if (wet > 0.05) { float3 R = reflect(-V, normalize(Ng + float3(1, 0, 1) * (VNoise(i.w.xz * 9 + _FClock * 0.4) - 0.5) * 0.02)); float F = 0.05 + 0.95 * pow(1 - saturate(dot(Ng, V)), 5); r = lerp(r, HitColor(March(i.w + Ng * 0.02, R, 28), -R), F * wet); }
                if (_Seal > 0) r += col * 6 * smoothstep(0.12, 0.4, col.g - col.r * 1.5) * (0.85 + 0.15 * sin(_FClock * 3));
                return float4(Air(r, i.w), cover);
            }
            ENDCG
        }
    }
}
