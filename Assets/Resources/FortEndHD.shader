// La escena final: la noche, el mar con su estela de luna y lo que hay en él. Pases: 0 cielo, 1 modelos, 2 mar, 3 sombras de la luna.
// Lo dibuja EndingScene sin cámara de Unity: la vista llega en las variables _E.
Shader "Fort/EndHD"
{
    Properties { _EShadow ("", 2D) = "white" {} _EMirror ("", 2D) = "black" {} }
    CGINCLUDE
    #pragma target 5.0
    #include "UnityCG.cginc"
    float4x4 _EVP, _ELight; float4 _EEye, _ERight, _EUp, _EFwd, _ESize, _EMoon, _EBoat, _ELamp[2], _ELampCol[2], _EDip[8];
    float _EFlip, _EUnit, _FClock; sampler2D _EShadow, _EMirror;
    static const float3 MoonCol = float3(0.62, 0.74, 1.0);

    float3 Lin(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
    float Hash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
    float Hash3(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
    float VNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
    float N3(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + 1), f.x), f.y), f.z); }
    float Fbm(float2 p, int n) { float s = 0, a = 0.5; for (int i = 0; i < n; i++) { s += a * VNoise(p); p = float2(p.x * 1.62 - p.y * 1.21, p.x * 1.21 + p.y * 1.62) + 7.3; a *= 0.5; } return s / (1 - a * 2); }

    // ------------------------------------------------------------ el cielo
    float3 Haze(float3 d)                      // el aire junto al horizonte, encendido hacia la luna
    {
        float mu = saturate(dot(normalize(float3(d.x, d.y * 0.6, d.z)), _EMoon.xyz)); return float3(0.011, 0.0175, 0.036) + MoonCol * (0.022 * pow(mu, 5) + 0.05 * pow(mu, 40));
    }
    float3 Base(float3 d)
    {
        float e = saturate(d.y), mu = saturate(dot(d, _EMoon.xyz)); float3 c = lerp(float3(0.0125, 0.0195, 0.043), float3(0.0018, 0.0032, 0.0105), 1 - exp(-e * 4.2));
        c = lerp(c, Haze(d), exp(-e * 11)); return c + MoonCol * (0.016 * pow(mu, 12) + 0.07 * pow(mu, 160));
    }
    float4 Clouds(float3 d, int n)             // color y cuánto tapan
    {
        float2 q = d.xz / (max(d.y, 0) + 0.14), go = float2(0.011, 0.004) * _FClock; float warp = Fbm(q * 0.55 + go, 3) - 0.5;
        float big = Fbm(q * float2(0.5, 0.8) + warp * 0.9 + go, n), mu = saturate(dot(d, _EMoon.xyz)), edge = pow(mu, 70);
        float a = smoothstep(0.47, 0.72, big) * smoothstep(0.015, 0.16, d.y) * (1 - 0.72 * edge), thick = smoothstep(0.52, 0.86, big);
        float up = Fbm(q * float2(0.5, 0.8) + warp * 0.9 + go + _EMoon.xz * 0.16, max(n - 1, 2)), lit = saturate((big - up) * 3.2 + 0.35);      // el lado que da a la luna
        float3 c = lerp(float3(0.017, 0.024, 0.045), float3(0.005, 0.0075, 0.017), thick) + MoonCol * (lit * (1 - thick * 0.75) * (0.016 + 0.11 * pow(mu, 9) + 0.5 * pow(mu, 90))); return float4(c, a * 0.94);
    }
    float3 Stars(float3 d)
    {
        float3 s = 0; for (int k = 0; k < 2; k++)
        {
            float z = k ? 95 : 210; float3 p = d * z, c = floor(p); float h = Hash3(c + k * 57); if (h < (k ? 0.975 : 0.93)) continue;
            float3 o = float3(Hash3(c + 11), Hash3(c + 23), Hash3(c + 37)) * 0.6 + 0.2; float r = length(p - c - o) / z, w = _ESize.w * (k ? 1.15 : 0.9); float m = pow(Hash3(c + 71), 5);
            float tw = 1 + 0.35 * sin(_FClock * (2 + 5 * m) + h * 900); s += lerp(float3(1, 0.82, 0.62), float3(0.66, 0.8, 1), Hash3(c + 91)) * (exp(-r * r / (w * w)) * (k ? 0.55 + 1.9 * m : 0.1 + 0.6 * m) * tw);
        }
        float band = dot(d, normalize(float3(0.62, 0.55, -0.56))), g = exp(-band * band * 16); float n = Fbm(d.xy * 5 + d.z * 3, 5); s += g * float3(0.011, 0.012, 0.02) * smoothstep(0.3, 0.8, n) * 1.4; return s;      // la Vía Láctea
    }
    float3 MoonDisc(float3 d, out float on)
    {
        const float R = 0.033; float3 M = _EMoon.xyz, x = normalize(cross(float3(0, 1, 0), M)), y = cross(M, x); float2 p = float2(dot(d, x), dot(d, y)) / R; float r = length(p); on = smoothstep(1, 1 - 2.2 * _ESize.w / R, r) * step(0, dot(d, M)); if (on <= 0) return 0;
        float3 n = float3(p, sqrt(saturate(1 - r * r))); float sea = smoothstep(0.43, 0.62, Fbm(p * 1.55 + 3.1, 5)), fine = Fbm(p * 7 + 9, 4), c = 0;
        for (int i = 0; i < 9; i++) { float2 q = float2(Hash(float2(i, 3)), Hash(float2(i, 8))) * 1.7 - 0.85; float w = 0.04 + 0.1 * Hash(float2(i, 5)) * Hash(float2(i, 6)), t = length(p - q) / w; c += smoothstep(1.35, 1, t) * smoothstep(0.6, 1, t) * 0.28 - smoothstep(0.95, 0.5, t) * 0.12 + 0.1 * exp(-t * 0.5) * step(7, i); }
        return float3(1, 0.965, 0.88) * (1.05 * (0.66 + 0.34 * n.z) * (1 - 0.58 * sea) * (0.8 + 0.4 * fine) * (1 + c));
    }
    float Ridge(float u, float s, float h) { return h * (0.35 + 0.9 * Fbm(float2(u * 5 + s, s), 2)) + h * 0.28 * Fbm(float2(u * 26, s + 4), 4); }
    float3 Lamps(float3 d, float len)          // lo que encienden los faroles en el aire
    {
        float3 c = 0; for (int i = 0; i < 2; i++) { float3 q = _EEye.xyz - _ELamp[i].xyz * float3(1, _EFlip, 1); float b = dot(d, q), h = rsqrt(max(dot(q, q) - b * b, 0.0016)); c += _ELampCol[i].rgb * (0.003 * (1 + length(q) * 0.07) * h * (atan((len + b) * h) - atan(b * h))); } return c;
    }
    float3 Sky(float3 d)
    {
        float3 dd = normalize(float3(d.x, max(d.y, 0.0005), d.z)), c = Base(dd); float on; float3 disc = MoonDisc(dd, on); float e = dd.y;
        c += Stars(dd) * (1 - on) * smoothstep(0.02, 0.2, e) * (1 - 0.75 * pow(saturate(dot(dd, _EMoon.xyz)), 30)); c = lerp(c, disc, on);
        float4 k = Clouds(dd, 6); c = lerp(c, k.rgb, k.a);
        {   // una estrella fugaz de vez en cuando
            float n = floor(_FClock / 23), t = frac(_FClock / 23) * 23 - 9; float3 a = normalize(float3(-0.35 + 0.5 * Hash(float2(n, 1)), 0.3 + 0.06 * Hash(float2(n, 2)), 1)), v = normalize(float3(Hash(float2(n, 3)) - 0.3, -0.35, 0)); float3 q = dd - a - v * (t * 0.42); float along = dot(q, v), off = length(q - v * along);
            if (t > 0 && t < 0.9) c += float3(0.8, 0.9, 1) * (1.6 * sin(t / 0.9 * 3.14159) * exp(-off * off / (_ESize.w * _ESize.w * 1.5)) * step(along, 0) * exp(along * 16));
        }
        float u = atan2(dd.x, dd.z), m = atan2(_EMoon.x, _EMoon.z), open = smoothstep(0.12, 0.6, abs(u - m + 0.06));      // montes lejanos; hacia la luna, mar abierto
        for (int i = 0; i < 3; i++) { float h = Ridge(u, i * 9.7, 0.062 - i * 0.017) * open - 0.006; c = lerp(c, lerp(Haze(dd) * 0.95, float3(0.0035, 0.0052, 0.011), 0.22 + i * 0.25), smoothstep(-_ESize.w, _ESize.w, h - d.y)); }
        return c;
    }
    float3 Fog(float3 c, float3 p)
    {
        float3 v = p - _EEye.xyz; float len = length(v); v /= len; float y = 0.5 * (abs(_EEye.y) + abs(p.y)), f = exp(-len * (0.0007 + 0.0019 * exp(-y / 9))); return lerp(Haze(v), c, f) + Lamps(v, len);
    }

    // ------------------------------------------------------------ el mar: la misma suma de olas que EndingScene.Sea
    float Waves(float2 p, int n, float foot, out float2 g, out float lost)
    {
        float h = 0, f = 0.5, w = 0.1; g = 0; lost = 0;
        for (int i = 0; i < n; i++)
        {
            float a = 2.75 + 1.15 * sin(i * 12.9); float2 d = float2(sin(a), cos(a)); float q = dot(p, d) * f + sqrt(9.8 * f) * 0.8 * _FClock + i * 1.7, e = exp(sin(q) - 1), keep = smoothstep(2.6, 0.9, f * foot);
            h += w * keep * (e - 0.466); g += d * (w * keep * f * e * cos(q)); lost += (1 - keep) * w * w * f * f * 0.1; f *= 1.21; w *= 0.805;
        }
        return h;
    }
    float HalfBeam(float z) { float s = saturate((z + 1.9) / 4.15); return 0.75 * (s < 0.45 ? lerp(0.78, 1, smoothstep(0, 0.45, s)) : pow(max(1 - pow((s - 0.45) / 0.55, 2.2), 0), 0.8)); }
    float2 InBoat(float2 p) { p -= _EBoat.xy; return float2(p.x * _EBoat.z - p.y * _EBoat.w, p.x * _EBoat.w + p.y * _EBoat.z); }

    float Shade(float3 p, float3 n)
    {
        float3 q = mul(_ELight, float4(p + n * 0.03, 1)).xyz; if (any(abs(q.xy) > 0.98) || q.z > 0.99) return 1; float s = 0; float2 uv = q.xy * 0.5 + 0.5;
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) s += tex2Dlod(_EShadow, float4(uv + float2(i, j) * 0.0008, 0, 0)).r > q.z - 0.0012; return s / 25;
    }
    ENDCG
    SubShader
    {
        Cull Off
        Pass
        {
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 v : POSITION) : SV_POSITION
            {
                #if defined(UNITY_REVERSED_Z)
                return float4(v.xy, 0, 1);
                #else
                return float4(v.xy, 1, 1);
                #endif
            }      // al fondo del todo: solo donde no hay nada
            float4 frag(float4 pos : SV_POSITION) : SV_Target
            {
                float2 q = pos.xy / _ESize.xy * 2 - 1; float3 d = normalize(_EFwd.xyz + _ERight.xyz * q.x + _EUp.xyz * q.y); return float4(Sky(d) + Lamps(d, 9000), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float2 k : TEXCOORD3; float2 uv : TEXCOORD4; float4 c : COLOR; };
            v2f vert(float4 v : POSITION, float3 n : NORMAL, float4 c : COLOR, float2 uv : TEXCOORD0, float2 k : TEXCOORD1)
            {
                v2f o; o.o = v.xyz * _EUnit; o.w = mul(unity_ObjectToWorld, float4(v.xyz, 1)).xyz; if (k.x > 4.5 && k.x < 5.5) { float t = _FClock * 9 + o.w.x * 13; o.w.xz += float2(sin(t), cos(t * 1.3)) * 0.008 * uv.y; }
                o.pos = mul(_EVP, float4(o.w, 1)); o.n = mul((float3x3)unity_ObjectToWorld, n); o.k = k; o.uv = uv; o.c = c; return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                clip(_EFlip > 0 ? 1 : i.w.y + 0.03); float3 eye = _EEye.xyz * float3(1, _EFlip, 1), V = eye - i.w; float dist = length(V); V /= dist;
                float3 Ng = normalize(cross(ddx(i.w), ddy(i.w))); if (dot(Ng, V) < 0) Ng = -Ng; float3 N = normalize(i.n); if (dot(N, Ng) < 0) N = -N;
                int kind = (int)(i.k.x + 0.5); float3 raw = i.c.rgb, q = i.o; float spec = 0.05, gloss = 16, wrap = 0.06, wet = 0, ao = 1;
                if (kind == 5) { float f = saturate(dot(N, V)); return float4(Fog(lerp(float3(1, 0.3, 0.05), float3(1, 0.74, 0.34), f) * (5 + 6 * f), i.w * float3(1, _EFlip, 1)), 1); }
                if (kind == 6) { float h = Hash3(floor(i.w * 0.25) + 5), t = _FClock * (3 + 4 * h) + h * 40; return float4(Fog(Lin(raw) * (2.3 + 1.6 * h) * (0.85 + 0.15 * sin(t) * sin(t * 0.37)), i.w * float3(1, _EFlip, 1)), 1); }      // ventanas y cristales con lumbre detrás
                if (kind == 1)
                {
                    float3 a = i.k.y < 0.5 ? q.xyz : i.k.y < 1.5 ? q.yzx : q.zxy; float g = VNoise(float2((a.y + a.z * 1.3) * 42 + VNoise(a.xy * 5) * 2, a.x * 3.2)), f = VNoise(float2((a.y - a.z) * 130, a.x * 7)), crack = smoothstep(0.16, 0.05, VNoise(float2((a.y + a.z) * 30 + 7, a.x * 1.3)));
                    raw *= (0.6 + 0.44 * g + 0.26 * f) * (1 - 0.45 * crack); N = normalize(N + float3(0.5, 0.3, 0.5) * ((g - 0.5) * 0.28 + (f - 0.5) * 0.14)); spec = 0.16; gloss = 24; wet = smoothstep(0.5, 0, i.w.y);
                }
                else if (kind == 2 || kind == 12)          // roca; 12, el monte: hierba donde es llano
                {
                    float s = kind == 2 ? 1 : 0.09; float3 p = (kind == 2 ? q * 2.2 : i.w * s) ; p.y *= 1.5; float a = N3(p * 2), b = N3(p * 5.3 + 4), c = N3(p * 14 + 9), e = 0.12;
                    float3 gr = float3(N3(p * 2 + float3(e, 0, 0)) - a, N3(p * 2 + float3(0, e, 0)) - a, N3(p * 2 + float3(0, 0, e)) - a) / e * 0.55 + float3(N3(p * 5.3 + 4 + float3(e, 0, 0)) - b, N3(p * 5.3 + 4 + float3(0, e, 0)) - b, N3(p * 5.3 + 4 + float3(0, 0, e)) - b) / e * 0.4;
                    N = normalize(N - gr); raw *= 0.5 + 0.5 * a + 0.35 * b + 0.3 * c; ao = 0.55 + 0.6 * a; if (kind == 12) raw = lerp(raw, float3(0.2, 0.26, 0.19) * (0.7 + 0.6 * b), smoothstep(0.7, 0.9, Ng.y + (c - 0.5) * 0.3)); wet = smoothstep(kind == 2 ? 0.5 : 3.5, 0, i.w.y - b * (kind == 2 ? 0.2 : 1.5)); spec = 0.12;
                }
                else if (kind == 11)                       // sillares
                {
                    float y = q.y / 0.85, row = floor(y), w = fwidth(y), j = abs(frac(y) - 0.5) * 2; float3 c = floor(float3(q.xz / 1.55 + row * 0.5, row).xzy); float h = Hash3(c + 90), dirt = N3(q * 0.16), run = N3(q * float3(0.5, 0.06, 0.5));
                    raw *= (0.68 + 0.42 * h) * (0.6 + 0.5 * dirt + 0.35 * run) * (1 - 0.45 * smoothstep(1 - 0.16 - w, 1, j)); N = normalize(N + (float3(Hash3(c + 3), Hash3(c + 7), Hash3(c + 13)) - 0.5) * 0.18); spec = 0.04;
                }
                else if (kind == 3 || kind == 10) { float g = N3(q * 30); raw *= 0.7 + 0.5 * g; N = normalize(N + (float3(N3(q * 60 + 3), N3(q * 60 + 17), N3(q * 60 + 31)) - 0.5) * 0.2); spec = 0.7; gloss = 40; }
                else if (kind == 4)
                {
                    float weave = VNoise(float2(q.x + q.z, q.y) * 260) * 0.5 + 0.5 * VNoise(float2(q.x - q.z, q.y) * 170), g = N3(q * 9); raw *= (0.7 + 0.35 * weave) * (0.75 + 0.5 * g); N = normalize(N + (float3(N3(q * 16 + 3), N3(q * 16 + 17), N3(q * 16 + 31)) - 0.5) * 0.35); wrap = 0.28; spec = 0.015;
                }
                else raw *= 0.84 + 0.3 * N3(q * 40);
                raw *= 1 - 0.55 * wet; spec += wet * 0.5; gloss = lerp(gloss, 60, wet);
                float3 col = Lin(saturate(raw)); float up = N.y * 0.5 + 0.5, skyward = dot(N, normalize(float3(_EMoon.x, 0.5, _EMoon.z))) * 0.5 + 0.5; float3 amb = lerp(float3(0.02, 0.028, 0.045), float3(0.06, 0.08, 0.13), up) + MoonCol * (0.05 * skyward * skyward); amb *= ao * lerp(0.4, 1, smoothstep(-0.1, 1.05, i.w.y + Ng.y * 0.6));
                float3 dif = amb, sp = 0, L = _EMoon.xyz; float nl = saturate((dot(N, L) + wrap) / (1 + wrap)) * saturate(dot(Ng, L) * 5 + wrap * 5);
                if (nl > 0) { float s = Shade(i.w, Ng); float3 e = MoonCol * (1.15 * nl * s); dif += e; sp += e * spec * pow(saturate(dot(N, normalize(L + V))), gloss) * (gloss + 8) * 0.04; }
                sp += MoonCol * (pow(1 - saturate(dot(N, V)), 4) * (0.035 + spec * 0.2) * skyward * ao);
                for (int m = 0; m < 2; m++)
                {
                    float3 d = _ELamp[m].xyz - i.w; float d2 = dot(d, d); d *= rsqrt(d2); float a = 1 / (d2 + 0.3), n = saturate((dot(N, d) + wrap) / (1 + wrap)) * saturate(dot(Ng, d) * 5 + wrap * 5 + 0.1); float3 e = _ELampCol[m].rgb * a;
                    dif += e * (n + 0.05); sp += e * n * spec * pow(saturate(dot(N, normalize(d + V))), gloss) * (gloss + 8) * 0.04;
                }
                return float4(Fog(col * dif + sp, i.w * float3(1, _EFlip, 1)), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(float4 v : POSITION)
            {
                v2f o; float2 f = normalize(_EFwd.xz), r = float2(f.y, -f.x), g; float l, s, c; sincos(v.x, s, c); o.w.xz = _EEye.xz + (f * c + r * s) * v.y; o.w.y = Waves(o.w.xz, 12, v.y * 0.03, g, l); o.pos = mul(_EVP, float4(o.w, 1)); return o;
            }
            float Lobe(float2 g, float3 L, float3 V, float s2) { float3 H = normalize(L + V); float2 d = H.xz / max(H.y, 0.02) + g; return exp(-dot(d, d) / (2 * s2)) / (6.2831853 * s2); }
            float4 frag(v2f i) : SV_Target
            {
                float2 b = InBoat(i.w.xz); clip(abs(b.x) < HalfBeam(b.y) * 0.9 && b.y > -1.86 && b.y < 2.1 ? -1 : 1);      // dentro de la barca no hay agua
                float3 V = _EEye.xyz - i.w; float dist = length(V); V /= dist; float foot = max(length(ddx(i.w.xz)), length(ddy(i.w.xz))); float2 g; float lost; float h = Waves(i.w.xz, 24, foot * 1.1, g, lost), foam = 0;
                // rizos que levanta la brisa a rachas
                float gust = smoothstep(0.35, 0.7, Fbm(i.w.xz * 0.02 + _FClock * 0.03, 3)); g *= 0.72 + 0.5 * gust; lost += 0.0006 * gust;
                for (int k = 0; k < 8; k++)                // los golpes de remo: anillos que se abren
                {
                    float2 d = i.w.xz - _EDip[k].xy; float age = _EDip[k].z, r = length(d); if (age < 0 || age > 5 || r > 4) continue;
                    float x = r - 0.62 * age, a = exp(-x * x * 7) * exp(-age * 0.75) * smoothstep(0, 0.12, age) * saturate(1.3 - foot * 7); g += d / max(r, 0.02) * (a * 0.55 * sin(x * 17)); foam += exp(-r * r * 16) * exp(-age * 1.1) * VNoise(i.w.xz * 26) * 0.9;
                }
                float back = -b.y - 1.7; if (back > 0 && back < 26) // la estela
                {
                    float side = abs(b.x), arm = side - 0.3 - back * 0.28, k = _EBoat.w * b.x, fade = exp(-back * 0.11) * smoothstep(0, 1.2, back) * _ESize.z; float v = exp(-arm * arm * 5) * fade * saturate(1.3 - foot * 5); g += normalize(float2(sign(b.x), -0.35)) * (v * 0.22 * sin(back * 4.2 + side * 6 - _FClock * 1.2));
                    float mid = exp(-side * side / (0.07 + back * 0.02)) * fade; foam += mid * smoothstep(0.42, 0.8, VNoise(i.w.xz * 9 + _FClock * 0.3)) * 0.5; g *= 1 - mid * 0.35;
                }
                { float side = abs(abs(b.x) - HalfBeam(b.y)); if (b.y > -1.9 && b.y < 2.2) foam += exp(-side * 22) * 0.35 * VNoise(i.w.xz * 14 + _FClock); }
                float3 N = normalize(float3(-g.x, 1, -g.y)); float nv = max(dot(N, V), 0.02), s2 = 0.00035 + lost, F = 0.02 + 0.98 * pow(1 - max(nv, sqrt(s2) * 0.9), 5);
                float3 R = reflect(-V, N); R.y = abs(R.y) + sqrt(lost) * 0.9; R = normalize(R); float4 cl = Clouds(R, 3); float3 ref = lerp(Base(R), cl.rgb, cl.a * 0.9);
                // lo que hay sobre el mar, del revés
                float2 uv = i.pos.xy / _ESize.xy, f = normalize(_EFwd.xz); uv += float2(dot(N.xz, float2(f.y, -f.x)) * 0.1, dot(N.xz, f) * 0.5); float4 m = 0; float blur = sqrt(lost) * 0.55, j = Hash(i.pos.xy + 3) - 0.5;
                for (int t = -2; t <= 2; t++) m += tex2Dlod(_EMirror, float4(uv.x, clamp(uv.y + (t + j) * blur * 0.5 - blur * 0.4, 0.002, 0.998), 0, 0)); m *= 0.2; ref = ref * (1 - m.a) + m.rgb;
                float crest = saturate(h * 3 + 0.35); float3 body = float3(0.0012, 0.0052, 0.0085) * (0.6 + 1.6 * crest) + float3(0.003, 0.012, 0.013) * crest * crest * pow(saturate(dot(-V.xz, _EMoon.xz)), 3);
                float3 L = _EMoon.xyz, c = body * (1 - F) + ref * F; float Fl = 0.02 + 0.98 * pow(1 - saturate(dot(normalize(L + V), V)), 5); c += MoonCol * min(0.2 * Fl * Lobe(g, L, V, s2) / (4 * max(nv, 0.07)), 1.5);
                for (int n = 0; n < 2; n++)
                {
                    float3 d = _ELamp[n].xyz - i.w; float d2 = dot(d, d); d *= rsqrt(d2); float Fm = 0.02 + 0.98 * pow(1 - saturate(dot(normalize(d + V), V)), 5); c += _ELampCol[n].rgb * (min(0.5 * Fm * Lobe(g, d, V, s2 + 0.0012) / (4 * max(nv, 0.07)), 12) / (d2 + 0.3) + (0.006 + foam * 0.25) / (d2 + 0.3));
                }
                c += saturate(foam) * float3(0.07, 0.09, 0.13); return float4(Fog(c, i.w), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float z : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; float3 q = mul(_ELight, float4(mul(unity_ObjectToWorld, float4(v.xyz, 1)).xyz, 1)).xyz; o.z = q.z; o.pos = float4(q.x, -q.y, 1 - q.z, 1); return o; }
            float4 frag(v2f i) : SV_Target { return i.z; }
            ENDCG
        }
    }
}
