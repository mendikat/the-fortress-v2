// Lo común de la presentación: luz de luna con sombra, cielo abierto, antorchas y bruma. Aquí el mundo no es una cuadrícula,
// así que la sombra y la oclusión salen de dos imágenes de profundidad que se hacen una sola vez (FortTitleBakeHD).
#ifndef FORT_TITLE
#define FORT_TITLE
#include "FortHD.cginc"

Texture2D<float> _TShadow; float4 _TMapAt, _TMapR, _TMapU;      // centro; derecha y arriba vistas desde la luz, con la escala en w
Texture3D<float> _TOpen; SamplerState sampler_TOpen; float4 _TOpenLo, _TOpenInv;      // cuánto cielo se ve desde cada sitio
float4 _TKey, _TKeyCol, _TMoon, _TMoonCol, _TSkyCol;            // de dónde viene la luz; dónde se ve la luna
float4 _TLamp[32], _TLampCol[32]; int _TLamps;
float4 _TFlashDir, _TFlash, _TStrike, _TBolt;                   // rumbo, altura, anchura y fuerza; semilla, trazo, cuánto ha bajado y grosor
float _TTime, _TMirror;

float2 MapUV(float3 p) { float3 q = p - _TMapAt.xyz; return float2(dot(q, _TMapR.xyz) * _TMapR.w, dot(q, _TMapU.xyz) * _TMapU.w) + 0.5; }
float Dither(float2 px) { return frac(52.9829189 * frac(dot(floor(px), float2(0.06711056, 0.00583715)))); }

float KeyAt(float3 p, float bias)                               // una sola muestra: para el aire
{
    float2 uv = MapUV(p); if (any(abs(uv - 0.5) > 0.499)) return 1;
    return dot(p - _TMapAt.xyz, _TKey.xyz) + bias > _TShadow.Load(int3(uv * _TMapAt.w, 0));
}
float Key(float3 p, float3 n, float2 px)                        // con el borde blando
{
    p += n * 0.12; float2 uv = MapUV(p); if (any(abs(uv - 0.5) > 0.49)) return 1;
    float d = dot(p - _TMapAt.xyz, _TKey.xyz) + 0.1, a = Dither(px) * 6.2831853, s = 0; float2 c = uv * _TMapAt.w; const int N = 10;
    [loop] for (int i = 0; i < N; i++) { float r = sqrt((i + 0.5) / N) * 2.6; s += d > _TShadow.Load(int3(c + float2(cos(a), sin(a)) * r, 0)); a += 2.3999632; }
    return s / N;
}
float Open(float3 p) { float3 q = (p - _TOpenLo.xyz) * _TOpenInv.xyz; float o = _TOpen.SampleLevel(sampler_TOpen, saturate(q), 0); float2 e = abs(q.xz - 0.5); return lerp(o, 1, smoothstep(0.42, 0.5, max(e.x, e.y))); }

struct Surf { float3 p, N, Ng, V, col; float spec, gloss, ao, wrap; float2 px; };
void Shine(inout float3 dif, inout float3 sp, Surf s, float3 L, float3 e)
{
    float nl = saturate((dot(s.N, L) + s.wrap) / (1 + s.wrap)) * saturate(dot(s.Ng, L) * 5 + 0.25 + s.wrap * 5); if (nl <= 0) return;
    dif += e * nl; float3 H = normalize(L + s.V); sp += e * nl * s.spec * pow(saturate(dot(s.N, H)), s.gloss) * (s.gloss + 8) * 0.04;
}
float3 Lit(Surf s)
{
    float open = Open(s.p + s.Ng * 1.1), up = s.N.y * 0.5 + 0.5; float3 sp = 0, dif = _TSkyCol.rgb * lerp(0.35, 1.15, up) * open * s.ao;
    dif += float3(0.35, 0.16, 0.06) * 0.05 * (1 - open) * s.ao;                                 // los patios guardan algo del fuego
    if (dot(s.Ng, _TKey.xyz) > -0.2 - s.wrap) { float k = Key(s.p, s.Ng, s.px); if (k > 0) Shine(dif, sp, s, _TKey.xyz, _TKeyCol.rgb * k * lerp(0.6, 1, s.ao)); }
    if (_TFlash.a > 0.003) { dif += _TFlash.rgb * 0.16 * up * open * s.ao; Shine(dif, sp, s, _TFlashDir.xyz, _TFlash.rgb * 0.8 * open * open); }
    [loop] for (int i = 0; i < _TLamps; i++)
    {
        float3 d = _TLamp[i].xyz - s.p; float d2 = dot(d, d), r = _TLamp[i].w; if (d2 > r * r) continue;
        float k = 1 - d2 / (r * r); k *= k; float3 e = _TLampCol[i].rgb * k / (d2 + 1.2); dif += e * 0.1 * s.ao; Shine(dif, sp, s, d * rsqrt(d2), e * lerp(0.5, 1, s.ao));
    }
    float f = pow(1 - saturate(dot(s.N, s.V)), 4); sp += _TSkyCol.rgb * f * s.spec * 0.7 * open * s.ao;
    return s.col * dif + sp;
}

// ------------------------------------------------------------------ el cielo
float Fbm(float2 p) { return VNoise(p) * 0.5 + VNoise(p * 2.03 + 7.1) * 0.27 + VNoise(p * 4.1 + 3.7) * 0.15 + VNoise(p * 8.3 + 1.9) * 0.08; }
float CloudAt(float2 q, float2 go, out float fine)
{
    float2 b = float2(_FClouds.SampleLevel(sampler_FClouds, q * 0.021 + go * 0.5, 0).r, _FClouds.SampleLevel(sampler_FClouds, q.yx * 0.019 - go * 0.4, 0).r) - 0.5;
    float big = _FClouds.SampleLevel(sampler_FClouds, q * 0.027 + b * 0.1 + go, 0).r; fine = _FClouds.SampleLevel(sampler_FClouds, q * 0.11 + b * 0.35 + go * 2.1, 0).r;
    return big * 0.64 + fine * 0.28 + _FClouds.SampleLevel(sampler_FClouds, q * 0.43 + b + go * 3.7, 0).r * 0.08;
}
float3 TSky(float3 d)
{
    float e = d.y / max(length(d.xz), 1e-4), y = saturate(e); float3 c = lerp(float3(0.030, 0.044, 0.078), float3(0.0035, 0.006, 0.017), pow(y, 0.55));
    float3 M = _TMoon.xyz; float m = dot(d, M), ang = acos(clamp(m, -1, 1)), R = _TMoon.w; float cover = 0;
    float2 g = float2(atan2(d.x, d.z) * 190, e * 190), id = floor(g); float h = Hash(id); // estrellas
    if (h > 0.955) { float2 o = g - id - 0.5 - (float2(Hash(id + 17), Hash(id + 41)) - 0.5) * 0.6; float b = (h - 0.955) / 0.045; c += float3(0.85, 0.92, 1.1) * (b * b * b * 1.5 + 0.06) * exp(-dot(o, o) * 90) * (0.75 + 0.25 * sin(_TTime * (1.5 + b * 3) + h * 900)) * smoothstep(0.02, 0.25, e); }
    c += _TMoonCol.rgb * (0.055 * exp(-ang * 7) + 0.25 * exp(-ang * 26));
    if (ang < R * 1.05)
    {
        float3 X = normalize(cross(float3(0, 1, 0), M)), Y = cross(M, X); float2 q = float2(dot(d, X), dot(d, Y)) / R; float r2 = dot(q, q), z = sqrt(saturate(1 - r2)); float2 s = q / (0.55 + 0.45 * z);
        float mare = smoothstep(0.42, 0.66, Fbm(s * 1.7 + 4.3)), rough = Fbm(s * 7 + 11), rays = 0; float2 k = s - float2(-0.25, -0.62); rays = exp(-dot(k, k) * 5) * (0.5 + 0.5 * VNoise(float2(atan2(k.y, k.x) * 5, 3))); 
        float a = (1 - 0.52 * mare) * (0.6 + 0.6 * rough) + rays * 0.35; c = lerp(c, float3(1, 0.97, 0.9) * a * (0.55 + 0.45 * z) * 1.15, smoothstep(1.02, 0.985, sqrt(r2)));
    }
    float2 q = d.xz / (max(d.y, 0) + 0.13) * 2.2, go = float2(0.0016, 0.0007) * _TTime; float fine, f2; float n = CloudAt(q, go, fine);
    float2 to = normalize(M.xz / (M.y + 0.13) * 2.2 - q + 1e-4); float n2 = CloudAt(q + to * 1.1, go, f2);      // hacia la luna hay menos nube: ese borde se enciende
    float dens = smoothstep(0.43, 0.66, n) * smoothstep(-0.02, 0.09, e), thick = smoothstep(0.5, 0.8, n), edge = saturate((n - n2) * 7 + 0.35), close = pow(saturate(m), 10), very = pow(saturate(m), 70);
    dens *= 1 - 0.55 * very;
    float3 cl = lerp(float3(0.022, 0.029, 0.048), float3(0.006, 0.0085, 0.016), thick) * (0.55 + 0.9 * edge) + _TMoonCol.rgb * ((1 - thick * 0.85) * (0.018 + 0.16 * close + 0.75 * very) * (0.25 + edge));
    c = lerp(c, cl, dens * 0.95);
    if (_TStrike.w > 0.003)
    {
        float a = atan2(sin(atan2(d.x, d.z) - _TStrike.x), cos(atan2(d.x, d.z) - _TStrike.x)), v = (e - _TStrike.y) * 0.9, r2 = a * a * 0.6 + v * v * 1.6;
        c += float3(0.5, 0.62, 1) * (_TStrike.w * (exp(-r2 / (_TStrike.z * _TStrike.z)) * 0.8 + exp(-r2 * 1.5) * 0.1) * (0.12 + 1.4 * dens * (1.2 - thick) * (0.4 + 1.1 * fine)));
        if (_TBolt.y > 0.004 && abs(a) < 0.6) c += float3(0.75, 0.85, 1.25) * (Bolt(a, e, _TStrike.y, _TBolt) * _TBolt.y * 1.4);
    }
    return c;
}

// ------------------------------------------------------------------ el aire: bruma iluminada por la luna, con las sombras del castillo dentro
float Fog(float3 q)
{
    float2 w = float2(0.35, 0.16) * _TTime; float h = max(q.y, 0);
    float a = _FClouds.SampleLevel(sampler_FClouds, (q.xz + w + q.y * 0.4) * 0.0052, 0).r, b = _FClouds.SampleLevel(sampler_FClouds, (q.xz * float2(1, 1.3) + w * 2.3 - q.y * 0.7) * 0.019, 0).r;
    return exp(-h / 5.5) * 0.019 * smoothstep(0.3, 0.75, a * 0.6 + b * 0.4) + exp(-h / 34) * 0.0019 * (0.4 + 1.2 * a) + 0.00045;
}
float3 TAir(float3 col, float3 p, float2 px, bool sky, float cover = 1)
{
    float3 ro = _WorldSpaceCameraPos, rd = p - ro; float len = length(rd); rd /= max(len, 1e-4); if (sky) len = 1400;
    float near = min(len, 330), T = 1, j = Dither(px), last = 0; float3 L = 0; int S = _TMirror > 0.5 ? 5 : 12;
    float m = dot(rd, _TMoon.xyz), ph = 0.55 + 2.4 * pow(saturate(m * 0.5 + 0.5), 6) + 2.5 * pow(saturate(m), 40); float3 amb = _TSkyCol.rgb * float3(0.115, 0.13, 0.135) + _TFlash.rgb * 0.12;
    [loop] for (int i = 0; i < S; i++)
    {
        float n = (i + 1.0) / S; n = lerp(n, n * n, 0.75) * near; float dt = n - last; float3 q = ro + rd * (last + dt * j); last = n;
        float k = 1 - exp(-Fog(q) * dt); L += T * k * (amb + _TKeyCol.rgb * ph * 0.088 * KeyAt(q, 0.4)); T *= 1 - k;
    }
    if (len > near) { float hz = exp(-max(p.y, 0) / 130), k = 1 - exp(-(len - near) * 0.0011 * (sky ? 0.25 * exp(-max(rd.y, 0) * 14) : hz)); L += T * k * (amb + _TKeyCol.rgb * ph * float3(0.029, 0.034, 0.036)); T *= 1 - k; }
    return col * T + L * cover;
}
#endif
