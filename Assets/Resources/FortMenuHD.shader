// Los menús. El fondo, cristal esmerilado, la opción encendida, las barras, los dibujos de cada opción y el espectro del sonido.
// Menos en el fondo y las fotos, las coordenadas de la textura son las de la pantalla entera: así el cristal sabe qué tiene detrás.
Shader "Fort/MenuHD"
{
    Properties { _MainTex ("", 2D) = "black" {} _Soft ("", 2D) = "black" {} _Clouds ("", 2D) = "gray" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Soft, _Clouds;
    float4 _MainTex_TexelSize, _Crop, _Screen, _Mid, _Box, _Edge;                                   // _Box: media anchura, media altura, radio y grosor del borde
    float _Clock, _Alpha, _Glow, _Blur, _Dim, _Side, _Value, _Ticks, _On, _Icon, _Turn, _Bands[48];
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
    v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 c : COLOR) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.c = c; return o; }
    float Round(float2 p, float2 b, float r) { float2 q = abs(p) - b + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
    float Seg(float2 p, float2 a, float2 b) { p -= a; b -= a; return length(p - b * saturate(dot(p, b) / dot(b, b))); }
    float2 Local(float2 uv) { return uv * _Screen.xy - _Mid.xy; }
    float3 Fire(float h) { return float3(1, 0.20 + 0.62 * h, 0.03 + 0.5 * h * h); }
    float2 Hash(float2 p) { float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); a += dot(a, a.yzx + 33.33); return frac((a.xx + a.yz) * a.zy); }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass // 0: el fondo, más oscuro por la izquierda, con pavesas
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float3 Embers(float2 uv)
            {
                float3 sum = 0;
                for (int k = 0; k < 3; k++)
                {
                    float s = 5 + k * 3.5; float2 q = float2(uv.x * _Screen.x / _Screen.y, uv.y) * s; q.y -= _Clock * (0.35 + 0.12 * k); q.x += sin(q.y * 0.9 + k * 2 + _Clock * 0.3) * 0.25;
                    float2 id = floor(q), h = Hash(id + k * 37), f = frac(q) - 0.2 - 0.6 * h; float on = step(h.x * h.y, 0.16), r = (0.012 + 0.02 * h.y) * (1 + k * 0.35);
                    float l = exp(-dot(f, f) / (r * r)) + 0.16 * exp(-dot(f, f) / (r * r * 22)); sum += Fire(h.x * 0.7) * l * on * (0.55 + 0.45 * sin(_Clock * (2 + 4 * h.x) + h.y * 40)) * saturate(1.15 - uv.y * 1.1);
                }
                return sum;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv; float3 c = lerp(tex2D(_MainTex, uv * _Crop.xy + _Crop.zw).rgb, tex2D(_Soft, uv).rgb, _Blur);
                float left = smoothstep(_Side, _Side * 0.25, uv.x), foot = smoothstep(0.2, 0, uv.y); float2 v = uv - 0.5;
                c *= _Dim * lerp(1, 0.10, left * _Alpha) * lerp(1, 0.35, foot * _Alpha) * (1 - dot(v, v) * 0.9 * _Alpha);
                c += float3(0.05, 0.012, 0.002) * left * _Alpha * (0.4 + tex2D(_Clouds, uv * float2(1.6, 0.9) - float2(0, _Clock * 0.03)).r) * smoothstep(0.9, 0, uv.y);   // rescoldo
                c += Embers(uv) * _Alpha * (0.35 + 0.65 * left) * 0.8;
                return float4(c, 1);
            }
            ENDCG
        }
        Pass // 1: cristal. Color: el tinte y cuánto tapa
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 p = Local(i.uv); float d = Round(p, _Box.xy, _Box.z), in_ = saturate(0.5 - d), top = saturate(p.y / _Box.y * 0.5 + 0.5), u = _Screen.z;
                float n = tex2D(_Clouds, i.uv * float2(2.1, 1.3)).r; float3 back = tex2D(_Soft, i.uv).rgb; back = lerp(dot(back, float3(0.3, 0.59, 0.11)), back, 0.8);
                float3 c = lerp(back, i.c.rgb, i.c.a) * (0.82 + 0.36 * n * top) + 0.022 * top * top;
                float sheen = dot(p / u, float2(0.82, 0.57)); c += 0.012 * (smoothstep(-6, 8, sheen) - smoothstep(8, 9, sheen));
                float rim = saturate(_Box.w + 0.5 - abs(d + _Box.w * 0.5) * 2 + _Box.w * 0) * in_; c = lerp(c, _Edge.rgb * (0.35 + 0.65 * top), rim * _Edge.a);
                float o = max(d, 0), sh = exp(-o / (u * 1.1)) * 0.42 * (1 - in_) * step(0.5, _Box.w); float3 g = _Edge.rgb * _Glow * exp(-o / (u * 0.9)) * (1 - in_) * 0.5;
                return float4(c * in_ + g, in_ + sh) * _Alpha;
            }
            ENDCG
        }
        Pass // 2: la opción encendida: una hoja al rojo a la izquierda y fuego que se apaga hacia la derecha
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 p = Local(i.uv); float u = _Screen.z, x = (p.x + _Box.x) / (2 * _Box.x), d = Round(p, _Box.xy, _Box.z), in_ = saturate(0.5 - d), fade = pow(saturate(1 - x), 1.3) * step(0, x);
                float2 q = p / u; q.y += (tex2D(_Clouds, q * 0.012 + _Clock * 0.02).r - 0.5) * 5;                                                   // lenguas finas que corren hacia la derecha
                float n = tex2D(_Clouds, float2(q.x * 0.0065 - _Clock * 0.05, q.y * 0.035)).r, m = tex2D(_Clouds, float2(q.x * 0.011 - _Clock * 0.09, q.y * 0.05 + 0.4)).r, f = smoothstep(0.25, 0.8, n * 0.6 + m * 0.4);
                float3 c = Fire(0.05 + 0.3 * f) * fade * (0.26 + 0.36 * f) * in_; float y = abs(p.y);
                c += Fire(0.55) * (saturate(1 - abs(y - _Box.y + 0.7) / 0.9)) * fade * 0.55;
                float e = length(float2(p.x + _Box.x, max(y - _Box.y * 0.62, 0))); c += Fire(0.85) * saturate(u * 0.16 + 0.5 - e) + Fire(0.25) * exp(-e / (u * 0.9)) * 0.55;
                float s = frac(_Clock * 0.22) * 2.4 - 0.5; c += float3(1, 0.8, 0.5) * exp(-pow((x - s + p.y / u * 0.02) * 14, 2)) * 0.13 * in_;
                return float4(c, in_ * fade * 0.5) * _Alpha * i.c.a;
            }
            ENDCG
        }
        Pass // 3: una barra con su tirador
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 p = Local(i.uv); float u = _Screen.z, w = _Box.x, k = (_Value * 2 - 1) * w, d = Round(p, float2(w + u * 0.5, u * 0.5), u * 0.5), in_ = saturate(0.5 - d), x = (p.x + w) / (2 * w);
                float3 c = float3(0.035, 0.035, 0.045) * in_; float a = in_ * 0.85; c += float3(0.5, 0.45, 0.4) * saturate(1.2 - abs(d + 0.6)) * in_ * 0.5;
                float fill = in_ * saturate(k - p.x + 0.5), n = tex2D(_Clouds, float2(p.x / u * 0.03 - _Clock * 0.12, p.y / u * 0.1)).r; float heat = lerp(0.35, 1, _On);
                c = lerp(c, Fire(0.15 + 0.5 * saturate(x / max(_Value, 0.01)) * (0.55 + 0.9 * n)) * heat, fill * step(0.001, _Value)); c += Fire(0.2) * exp(-max(d, 0) / (u * 0.6)) * saturate((k - p.x) / u) * 0.28 * _On * (1 - in_);
                float t = (x * (_Ticks - 1)); float2 q = float2((t - clamp(round(t), 0, _Ticks - 1)) * 2 * w / (_Ticks - 1), p.y + u * 1.75); float tick = saturate(0.9 - abs(q.x) + 0.3) * saturate(u * 0.28 - abs(q.y) + 0.5); c += lerp(float3(0.32, 0.31, 0.33), Fire(0.6), step(round(t), _Value * (_Ticks - 1) + 0.01) * heat) * tick * 0.8; a = max(a, tick * 0.7);
                float r = length(p - float2(k, 0)), R = u * lerp(1.0, 1.25, _On), kn = saturate(R - r + 0.5); float3 N = float3((p - float2(k, 0)) / R, 0); N.z = sqrt(saturate(1 - dot(N.xy, N.xy)));
                float3 metal = float3(0.20, 0.17, 0.15) + float3(1, 0.86, 0.66) * pow(saturate(dot(N, normalize(float3(-0.4, 0.7, 0.6)))), 3) * 0.75; metal = lerp(metal, Fire(0.7), saturate(u * 0.42 - r + 0.5) * heat);
                c += Fire(0.3) * exp(-max(r - R, 0) / (u * 0.9)) * 0.5 * _On; c = lerp(c, metal, kn); a = max(a, kn);
                return float4(c, a) * _Alpha;
            }
            ENDCG
        }
        Pass // 4: los dibujos
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float Poly3(float2 p, float2 a, float2 b, float2 c)
            {
                float2 e0 = b - a, e1 = c - b, e2 = a - c, v0 = p - a, v1 = p - b, v2 = p - c; float s = sign(e0.x * e2.y - e0.y * e2.x);
                float m = min(min(s * (v0.x * e0.y - v0.y * e0.x), s * (v1.x * e1.y - v1.y * e1.x)), s * (v2.x * e2.y - v2.y * e2.x));
                return -sign(m) * min(min(Seg(p, a, b), Seg(p, b, c)), Seg(p, c, a));
            }
            float Draw(float2 p, int k)
            {
                float w = 0.11, a = atan2(p.y, p.x), l = length(p); float2 m = float2(abs(p.x), p.y);
                switch (k)
                {
                    case 0: return Poly3(p, float2(-0.5, 0.7), float2(0.75, 0), float2(-0.5, -0.7)) - 0.06;                                                        // adelante
                    case 1: case 2:                                                                                                                                 // cargar y guardar: una bandeja y una flecha
                    {
                        float2 q = float2(m.x, k == 1 ? p.y : 0.25 - p.y); float tray = min(Seg(m, float2(0.75, -0.1), float2(0.75, -0.7)), Seg(m, float2(0, -0.7), float2(0.75, -0.7)));
                        return min(tray, min(Seg(q, float2(0, -0.35), float2(0, 0.75)), Seg(q, float2(0, 0.78), float2(0.38, 0.38)))) - w;
                    }
                    case 3:                                                                                                                                         // altavoz
                    {
                        float s = min(Round(p + float2(0.62, 0), float2(0.2, 0.28), 0.04), Poly3(p, float2(-0.75, 0), float2(0.02, 0.72), float2(0.02, -0.72))); float2 q = p - float2(0.02, 0); float arc = min(abs(length(q) - 0.45), abs(length(q) - 0.8)); return min(s, max(arc - 0.09, abs(q.y) - q.x * 0.9));
                    }
                    case 4:                                                                                                                                         // tres mandos
                    {
                        float s = 9; for (int j = 0; j < 3; j++) { float y = 0.55 - j * 0.55, x = j == 1 ? -0.35 : 0.3; s = min(s, max(Seg(p, float2(-0.75, y), float2(0.75, y)) - 0.07, 0.3 - length(p - float2(x, y)))); s = min(s, abs(length(p - float2(x, y)) - 0.17) - 0.06); } return s;
                    }
                    case 5: return min(min(Poly3(m, float2(0, 0.7), float2(0.42, -0.35), float2(-0.42, -0.35)), Poly3(m, float2(0.85, 0.45), float2(0.68, -0.35), float2(0, -0.35))), Round(p + float2(0, 0.6), float2(0.7, 0.1), 0.03));  // corona
                    case 6:                                                                                                                                         // salir
                    {
                        float s = min(Seg(p, float2(-0.7, 0.75), float2(-0.7, -0.75)), min(Seg(m * float2(1, 1), float2(0, 9), float2(1, 9)), min(Seg(p, float2(-0.7, 0.75), float2(0.1, 0.75)), Seg(p, float2(-0.7, -0.75), float2(0.1, -0.75)))));
                        return min(s, min(Seg(p, float2(-0.2, 0), float2(0.8, 0)), Seg(float2(p.x, abs(p.y)), float2(0.82, 0), float2(0.45, 0.37)))) - w;
                    }
                    case 7: { float2 q = p - float2(0, 0.22); float s = min(length(q) - 0.52, Poly3(p, float2(-0.48, 0.05), float2(0.48, 0.05), float2(0, -0.85))); return max(s, 0.22 - length(q)); }   // un sitio
                    case 8: { float g = cos(a * 8); return max(l - 0.6 - 0.17 * smoothstep(-0.25, 0.25, g), 0.28 - l); }                                            // rueda dentada
                    case 9: return min(Seg(p, float2(-0.7, 0), float2(0.75, 0)), Seg(float2(p.x, abs(p.y)), float2(-0.72, 0), float2(-0.25, 0.47))) - w;             // volver
                    case 10: return min(abs(l - 0.72) - 0.1, min(Seg(p, 0, float2(0, 0.42)), Seg(p, 0, float2(0.3, -0.16))) - 0.08);                                // reloj
                    case 11: { float2 q = m - float2(0.36, 0.25); return min(length(q) - 0.42, Poly3(m, float2(-0.68, 0.0), float2(0.68, -0.02), float2(0, -0.78))); }  // corazón
                    case 12: return max(max(m.x - 0.62, p.y - 0.7), length(m - float2(-0.5, 0.35)) - 1.18);                                                         // escudo
                    case 13: { float s = 6.28318 / 5, t = a - 1.5708; t = abs(t - s * round(t / s)); float2 q = l * float2(cos(t), sin(t)); float2 A = float2(0.85, 0), B = float2(0.37 * cos(s / 2), 0.37 * sin(s / 2)), e = B - A; return dot(q - A, normalize(float2(-e.y, e.x)) * -1); }   // estrella
                    case 14: return min(Poly3(p, float2(0.3, 0.9), float2(-0.55, -0.1), float2(0.12, -0.05)), Poly3(p, float2(-0.3, -0.9), float2(0.55, 0.1), float2(-0.12, 0.05)));   // rayo
                    case 15: return min(Seg(float2(p.x, abs(p.y)), float2(0.3, 0), float2(-0.25, 0.55)), 9) - 0.13;                                                  // punta
                    case 16: { float2 q = float2(-p.x, p.y); float s = min(Seg(p, float2(0.72, 0.78), float2(-0.72, -0.72)), Seg(q, float2(0.72, 0.78), float2(-0.72, -0.72))) - 0.085; return min(s, Seg(m, float2(0.24, -0.6), float2(0.64, -0.2)) - 0.085); }   // espadas
                    case 17: return min(abs(length(p - float2(-0.35, 0.3)) - 0.33) - 0.11, min(Seg(p, float2(-0.1, 0.06), float2(0.7, -0.72)), min(Seg(p, float2(0.35, -0.37), float2(0.58, -0.14)), Seg(p, float2(0.62, -0.64), float2(0.82, -0.44)))) - 0.1);   // llave
                    case 18: return min(abs(l - 0.55) - 0.1, min(Seg(abs(p), float2(0.45, 0), float2(0.85, 0)), Seg(abs(p), float2(0, 0.45), float2(0, 0.85))) - 0.09); // diana
                    case 19: return min(Seg(p, float2(-0.65, 0), float2(0.65, 0)), Seg(float2(p.x, abs(p.y)), float2(0.68, 0), float2(0.22, 0.44))) - 0.12;          // flecha de tecla
                    case 20: return abs(Round(p, float2(0.62, 0.42), 0.1)) - 0.08;                                                                                  // ranura vacía
                }
                return l - 0.6;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = Local(i.uv) / _Box.x; float s = sin(_Turn), c = cos(_Turn); p = float2(p.x * c + p.y * s, p.y * c - p.x * s);
                float d = Draw(p, (int)_Icon) * _Box.x, in_ = saturate(0.5 - d); float3 g = i.c.rgb * exp(-max(d, 0) / (_Box.x * 0.35)) * _Glow * (1 - in_);
                g *= saturate((1.9 - length(p)) * 2);
                return float4(i.c.rgb * in_ + g, in_) * i.c.a;
            }
            ENDCG
        }
        Pass // 5: una foto con las esquinas redondas
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float d = Round((i.uv - 0.5) * 2 * _Box.xy, _Box.xy, _Box.z), in_ = saturate(0.5 - d), rim = saturate(1.5 - abs(d + 0.8)); float3 c = tex2D(_MainTex, i.uv).rgb * i.c.rgb; c = lerp(c, _Edge.rgb, rim * _Edge.a);
                return float4(c, 1) * in_ * i.c.a;
            }
            ENDCG
        }
        Pass // 6: lo que suena, en columnas
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 p = (Local(i.uv) + _Box.xy) / (2 * _Box.xy); float k = p.x * 48; int n = clamp((int)k, 0, 47); float x = abs(frac(k) - 0.5), y = p.y * 1.3 - 0.3, h = _Bands[n], w = 48 / (2 * _Box.x);
                float bar = saturate((0.32 - x) / w + 0.5), on = step(0, y) * saturate((h + 0.02 - y) * 60), mir = step(y, 0) * saturate((h * 0.3 + 0.01 + y) * 60) * 0.22 * (1 + y / 0.3);
                float cut = 0.55 + 0.45 * step(0.25, frac(y * 16)); return float4(Fire(saturate(y * 1.1 + 0.08)) * bar * (on * cut + mir) * 0.85 * _Alpha, 0);
            }
            ENDCG
        }
        Pass // 7: una línea que se apaga hacia la derecha o, con _Turn, hacia la izquierda
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { float x = Local(i.uv).x / _Box.x * (_Turn > 0.5 ? -0.5 : 0.5) + 0.5; return float4(i.c.rgb * i.c.a * (1 - x), 0) * _Alpha; }
            ENDCG
        }
        Pass // 8: reduce
        {
            Blend Off
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { float2 e = _MainTex_TexelSize.xy, uv = i.uv * _Crop.xy + _Crop.zw; return (tex2D(_MainTex, uv) * 4 + tex2D(_MainTex, uv + e) + tex2D(_MainTex, uv - e) + tex2D(_MainTex, uv + float2(e.x, -e.y)) + tex2D(_MainTex, uv + float2(-e.x, e.y))) / 8; }
            ENDCG
        }
        Pass // 9: amplía
        {
            Blend Off
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy, uv = i.uv; float4 c = tex2D(_MainTex, uv + float2(-2 * e.x, 0)) + tex2D(_MainTex, uv + float2(2 * e.x, 0)) + tex2D(_MainTex, uv + float2(0, 2 * e.y)) + tex2D(_MainTex, uv - float2(0, 2 * e.y));
                return (c + 2 * (tex2D(_MainTex, uv + e) + tex2D(_MainTex, uv - e) + tex2D(_MainTex, uv + float2(e.x, -e.y)) + tex2D(_MainTex, uv + float2(-e.x, e.y)))) / 12;
            }
            ENDCG
        }
    }
}
