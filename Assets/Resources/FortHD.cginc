// Lo común de los gráficos mejorados. El mapa es una cuadrícula de celdas de un metro sin rampas, así que las luces, las sombras
// y los reflejos se trazan celda a celda en la propia tarjeta gráfica: no hay mapas de sombras.
#ifndef FORT_HD
#define FORT_HD
#include "UnityCG.cginc"

Texture2D<float4> _FGrid;      // por celda: suelo, techo, ¿al raso?, superficie del agua (metros)
Texture2D<float4> _FEdge;      // tesela de la pared hacia +x, -x, +y, -y; más 128 si hay reja
Texture2D<float4> _FPics;      // tesela del suelo, del techo, y sus sombras
Texture2DArray _FSurf; SamplerState sampler_FSurf;
float4 _FSize;
struct Luz { float3 pos; float radius; float3 col; float size; };
StructuredBuffer<Luz> _FLights;
StructuredBuffer<uint> _FCells;      // nueve por celda: cuántas y cuáles
int _FDyn; float4 _FDynPos[8], _FDynCol[8];           // destellos, explosiones, cohetes
int _FAir; float4 _FAirPos[8], _FAirCol[8];           // luces cuyo resplandor se ve en el aire
float4 _FMoonDir, _FMoonCol, _FFogCol, _FAmbient, _FFill; float _FUnder, _FClock;
float4 _FFlashDir, _FFlash;                           // el relámpago: de dónde viene, su color y su fuerza
float4 _FStrike[3], _FBolt[3];                        // rumbo, altura, anchura y fuerza; semilla, fuerza del trazo, hasta dónde ha bajado y grosor
float4 _FMistP; Texture2D _FMist, _FHoles; SamplerState sampler_FMist, sampler_FHoles;      // niebla baja: ¿hay?, entre qué alturas y grosor; por celda, su suelo y cuánta
Texture2D _FClouds, _FRidge; SamplerState sampler_FClouds, sampler_FRidge;

float3 Lin(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float Hash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float VNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }

float4 Cell(int2 c) { return any(c < 0) || any(c >= (int2)_FSize.xy) ? float4(999, -999, 0, -999) : _FGrid.Load(int3(c, 0)); }
bool Solid(float4 c, float h) { return h < c.x || (c.z < 0.5 && h > c.y); }

float Bars(float q, float w)         // cuánta luz pasa entre los barrotes
{
    float d = abs(frac(q * 2) - 0.5) * 0.5; w = max(w, 0.01);
    return lerp(saturate((d - 0.066) / w + 0.5), 0.72, saturate(w * 5 - 0.3));
}

// De p a la luz (o hacia la luna si far): 1 si llega, 0 si no; S es el tamaño de la luz, que ablanda los bordes de la sombra.
float Trace(float3 p, float3 d, float S, bool far, int steps)
{
    float2 o = float2(p.x, -p.z), dd = float2(d.x, -d.z); dd = abs(dd) < 1e-5 ? 1e-5 : dd;
    float2 inv = 1 / dd, dt = abs(inv); int2 c = (int2)floor(o), st = dd > 0 ? 1 : -1;
    float2 tn = (c + (dd > 0 ? 1.0 : 0.0) - o) * inv; float vis = 1; float4 A = Cell(c);
    [loop] for (int i = 0; i < steps; i++)
    {
        bool xs = tn.x < tn.y; float t = xs ? tn.x : tn.y;
        if (!far && t >= 1) break;
        float h = p.y + d.y * t;
        if (far && A.z > 0.5 && h >= A.y) break;
        int2 n = c; if (xs) { n.x += st.x; tn.x += dt.x; } else { n.y += st.y; tn.y += dt.y; }
        float4 B = Cell(n);
        if (Solid(B, h) || h < A.x - 0.02 || (A.z < 0.5 && h > A.y + 0.02)) return 0;
        float w = S * t + 0.004;
        if (B.x > A.x + 0.02) vis = min(vis, (h - B.x) / w); else if (A.x > B.x + 0.02) vis = min(vis, (h - A.x) / w);
        if (B.z < 0.5 && B.y < A.y - 0.02) vis = min(vis, (B.y - h) / w); else if (A.z < 0.5 && A.y < B.y - 0.02) vis = min(vis, (A.y - h) / w);
        float q = xs ? o.y + dd.y * t : o.x + dd.x * t, f = frac(q); int2 s = xs ? int2(0, 1) : int2(1, 0);
        if (f < w) { if (Solid(Cell(n - s), h) || Solid(Cell(c - s), h)) vis = min(vis, f / w); }
        else if (1 - f < w) { if (Solid(Cell(n + s), h) || Solid(Cell(c + s), h)) vis = min(vis, (1 - f) / w); }
        float4 e = _FEdge.Load(int3(c, 0)); float b = xs ? (st.x > 0 ? e.x : e.y) : (st.y > 0 ? e.z : e.w);
        if (b > 0.5) vis = min(vis, Bars(q, w));
        if (vis <= 0.004) return 0;
        c = n; A = B;
    }
    return saturate(vis);
}

// Rincones: cuánto tapan las celdas de alrededor (suelo, paredes y techo) a un punto con esa normal.
float Corners(float3 p, float3 n)
{
    const float K = 0.3, R = 1.15; float3 q = p + n * K; float2 o = float2(q.x, -q.z); int2 c = (int2)floor(o); float s = 0;
    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
        {
            float4 C = Cell(c + int2(i, j)); float2 lo = c + int2(i, j), e = max(max(lo - o, o - lo - 1), 0); float xz = dot(e, e);
            float a = max(q.y - C.x, 0), b = C.z > 0.5 ? 9 : max(C.y - q.y, 0); float d = sqrt(xz + min(a * a, b * b));
            float f = saturate(1 - d / R); f *= f; s += f * f * f;
        }
    float base = saturate(1 - K / R); base *= base; base = base * base * base;
    return 1 - 0.78 * saturate(pow(max(s - base, 0), 0.36));
}

float Caustics(float2 p, float t)
{
    float v = 0; p *= 2.3;
    for (int i = 0; i < 3; i++) { p += float2(sin(p.y * 1.7 + t * (0.9 + i * 0.3)), cos(p.x * 1.6 - t * (0.8 + i * 0.25))) * 0.42; v += abs(sin(p.x * 1.3 + p.y * 0.9 + i * 2.1)); p = p * 1.35 + 1.7; }
    return pow(saturate(1.25 - v / 2.1), 3) * 3.2;
}

struct Mat { float3 albedo; float spec, gloss, wrap; };
struct Out { float3 dif, spec; };

void AddLight(inout Out o, float3 L, float r, float3 col, float size, float3 p, float3 start, float3 N, float3 Ng, float3 V, Mat m, bool shadow)
{
    float3 d = L - p; float d2 = dot(d, d); if (d2 > r * r) return;
    float k = d2 / (r * r); k = 1 - k * k; float at = k * k / (d2 + 0.45); float3 dir = d * rsqrt(max(d2, 1e-6));
    o.dif += col * at * 0.055;                                            // lo que rebota por la sala
    float nl = saturate((dot(N, dir) + m.wrap) / (1 + m.wrap)) * saturate(dot(Ng, dir) * 6 + 0.2 + m.wrap * 6); if (nl <= 0.002) return;
    float vis = shadow ? Trace(start, L - start, size, false, 18) : 1; if (vis <= 0) return;
    float3 e = col * (at * nl * vis); o.dif += e;
    if (m.spec > 0) { float3 H = normalize(dir + V); float nh = saturate(dot(N, H)), a = m.gloss; o.spec += e * m.spec * pow(nh, a) * (a + 8) * 0.04; }
}

// Toda la luz que recibe un punto. shade: la sombra (0..31) que le puso al sector quien dibujó el mapa.
Out Lights(float3 p, float3 N, float3 Ng, float3 V, float shade, float ao, Mat m, bool shadow)
{
    Out o; o.spec = 0; float2 g = float2(p.x, -p.z); int2 c = (int2)floor(g + Ng.xz * float2(0.02, -0.02)); float4 C = Cell(c);
    float dark = pow(saturate(1 - shade / 44), 1.4); float up = N.y * 0.5 + 0.5;
    o.dif = _FAmbient.rgb * dark * lerp(0.62, 1.15, up); if (C.z > 0.5) o.dif += _FMoonCol.rgb * 0.13 * up;
    float3 start = p + Ng * 0.035;
    if (all(c >= 0) && all(c < (int2)_FSize.xy))
    {
        uint at = (c.y * (uint)_FSize.x + c.x) * 9, n = _FCells[at];
        [loop] for (uint i = 0; i < n; i++) { Luz l = _FLights[_FCells[at + 1 + i]]; AddLight(o, l.pos, l.radius, l.col, l.size, p, start, N, Ng, V, m, shadow); }
    }
    [loop] for (int j = 0; j < _FDyn; j++) AddLight(o, _FDynPos[j].xyz, _FDynPos[j].w, _FDynCol[j].rgb, 0.1, p, start, N, Ng, V, m, shadow);
    if (_FMoonCol.a > 0)
    {
        float nl = saturate((dot(N, _FMoonDir.xyz) + m.wrap) / (1 + m.wrap)) * saturate(dot(Ng, _FMoonDir.xyz) * 6 + m.wrap * 6);
        if (nl > 0) { float v = shadow ? Trace(start, _FMoonDir.xyz, 0.02, true, 40) : 1; float3 e = _FMoonCol.rgb * nl * v; o.dif += e; if (m.spec > 0) o.spec += e * m.spec * pow(saturate(dot(N, normalize(_FMoonDir.xyz + V))), m.gloss) * (m.gloss + 8) * 0.04; }
    }
    if (_FFlash.a > 0)                                                    // el relámpago, con sus sombras
    {
        if (C.z > 0.5) o.dif += _FFlash.rgb * 0.3 * up;
        float nl = saturate((dot(N, _FFlashDir.xyz) + m.wrap) / (1 + m.wrap)) * saturate(dot(Ng, _FFlashDir.xyz) * 6 + m.wrap * 6);
        if (nl > 0) { float3 e = _FFlash.rgb * (1.1 * nl * (shadow ? Trace(start, _FFlashDir.xyz, 0.06, true, 30) : 1)); o.dif += e; if (m.spec > 0) o.spec += e * m.spec * pow(saturate(dot(N, normalize(_FFlashDir.xyz + V))), m.gloss) * (m.gloss + 8) * 0.04; }
    }
    float3 e = p - _WorldSpaceCameraPos; float fd = dot(e, e); o.dif += _FFill.rgb * (0.35 + 0.65 * saturate(dot(N, V))) / (1 + fd * 0.09);       // un poco de luz propia, para no andar a ciegas
    o.dif *= ao; o.spec *= ao;
    if (p.y < C.w - 0.01) { float u = C.w - p.y; o.dif *= exp(-u * float3(0.5, 0.16, 0.12)) * (0.7 + Caustics(g + p.y * 0.3, _FClock) * saturate(N.y + 0.35) * exp(-u * 0.25)); o.spec *= 0.2; }
    return o;
}

// La niebla baja, a pasos a lo largo de la mirada, más juntos cerca del ojo: lo que añade y, en w, lo que deja ver.
float4 Mist(float3 p)
{
    if (_FMistP.x < 0.5 || _FUnder > 0.5) return float4(0, 0, 0, 1);
    float3 ro = _WorldSpaceCameraPos, rd = p - ro; float len = length(rd); rd /= max(len, 1e-4); float t0 = 0, t1 = min(len, 45);
    if (ro.y > _FMistP.z) { if (rd.y > -1e-4) return float4(0, 0, 0, 1); t0 = (_FMistP.z - ro.y) / rd.y; } else if (rd.y > 1e-4) t1 = min(t1, (_FMistP.z - ro.y) / rd.y);
    if (rd.y < -1e-4) t1 = min(t1, (_FMistP.y - ro.y) / rd.y);
    if (t1 <= t0) return float4(0, 0, 0, 1);
    float4 c = mul(UNITY_MATRIX_VP, float4(p, 1)); float2 px = (c.xy / max(c.w, 1e-4) * 0.5 + 0.5) * _ScreenParams.xy; float jit = frac(52.9829189 * frac(dot(floor(px), float2(0.06711056, 0.00583715))));
    const int S = 12; float T = 1, last = 0, tm = 0, w = 0, hm = 0; float2 wind = float2(0.011, 0.006) * _FClock;
    [loop] for (int i = 0; i < S; i++)
    {
        float e = (i + 1.0) / S, n = e * e, t = t0 + (t1 - t0) * lerp(last, n, 0.25 + 0.5 * jit), dt = (t1 - t0) * (n - last), ya = ro.y + rd.y * (t0 + (t1 - t0) * last), yb = ro.y + rd.y * (t0 + (t1 - t0) * n); last = n;
        float3 q = ro + rd * t; float2 g = float2(q.x, -q.z), uv = g / _FSize.xy; float2 m = _FMist.SampleLevel(sampler_FMist, uv, 0).rg; if (m.g < 0.01) continue;
        float bank = _FClouds.SampleLevel(sampler_FClouds, g * 0.009 + wind * 0.55, 0).r, tall = _FMistP.w * (0.35 + 1.15 * bank), ua = max(1 - (ya - m.r) / tall, 0), ub = max(1 - (yb - m.r) / tall, 0); if (ua + ub <= 0) continue;      // bancos que pasan, más altos o más bajos
        float2 curl = float2(_FClouds.SampleLevel(sampler_FClouds, g * 0.021 - wind * 1.3, 0).r, _FClouds.SampleLevel(sampler_FClouds, g.yx * 0.021 + wind.yx * 1.1, 0).r) - 0.5;
        float a = _FClouds.SampleLevel(sampler_FClouds, g * 0.055 + curl * 0.16 + wind * 2.2 + float2(0, q.y * 0.05), 1).r;      // jirones que se retuercen
        float hole = _FHoles.SampleLevel(sampler_FHoles, uv, 0).r, raw = (yb - ya) / tall, up = saturate((ua + ub) * 0.5), fill = abs(raw) > 0.002 ? 0.4 * (pow(ua, 2.5) - pow(ub, 2.5)) / raw : pow(up, 1.5);      // lo que hay en el tramo, exacto en vertical: sin escalones
        float d = m.g * fill * smoothstep(0.2, 0.75, a * 0.65 + bank * 0.35 + up * 0.08) * (1 - hole) * 0.62, k = 1 - exp(-d * dt), x = T * k; T *= 1 - k; tm += t * x; hm += (1 - up) * x; w += x;
        if (T < 0.02) break;
    }
    if (w < 1e-4) return float4(0, 0, 0, 1);
    float3 z = ro + rd * (tm / w); hm /= w;
    float3 L = _FAmbient.rgb * 0.16 + _FMoonCol.rgb * (0.07 + 0.16 * pow(saturate(dot(rd, _FMoonDir.xyz) * 0.5 + 0.5), 3)) + _FFlash.rgb * 0.2; L *= 0.55 + 0.9 * hm;
    for (int j = 0; j < _FAir; j++) { float3 v = _FAirPos[j].xyz - z; L += _FAirCol[j].rgb * 26 / (dot(v, v) + 0.7); }        // las antorchas la encienden
    for (int o = 0; o < _FDyn; o++) { float3 v = _FDynPos[o].xyz - z; float r2 = dot(v, v), s = saturate(1 - r2 / (_FDynPos[o].w * _FDynPos[o].w)); L += _FDynCol[o].rgb * (0.06 * s * s / (r2 + 0.7)); }
    return float4(L * w, T);
}

// La bruma, el resplandor que dejan en ella las luces cercanas (integral exacta de una luz puntual a lo largo de la mirada) y la niebla baja. cover: cuánto tapa lo que se pinta.
float3 Air(float3 col, float3 p, float cover = 1)
{
    float3 ro = _WorldSpaceCameraPos, rd = p - ro; float len = length(rd); rd /= max(len, 1e-4); float f = exp(-len * _FFogCol.a);
    float3 haze = _FFogCol.rgb; if (_FFlash.a > 0) haze += _FFlash.rgb * 0.03 * Cell((int2)floor(float2(p.x, -p.z) - float2(rd.x, -rd.z) * 0.02)).z;
    col = lerp(haze, col, f); if (_FUnder > 0.5) return col;
    float4 m = Mist(p); col = col * m.a + m.rgb * cover;
    for (int i = 0; i < _FAir; i++)
    {
        float3 q = ro - _FAirPos[i].xyz; float b = dot(rd, q), h = rsqrt(max(dot(q, q) - b * b, 0.0025)); col += _FAirCol[i].rgb * h * (atan((len + b) * h) - atan(b * h));
    }
    return col;
}

// ---------------------------------------------------------------- reflejos
struct Hit { float3 p, n; float t; int pic; bool sky; float shade; };
Hit March(float3 p, float3 d, int steps)
{
    Hit r = (Hit)0; r.sky = false; r.pic = 0; r.n = float3(0, 1, 0); r.shade = 8; r.t = 0; r.p = p;
    float2 o = float2(p.x, -p.z), dd = float2(d.x, -d.z); dd = abs(dd) < 1e-5 ? 1e-5 : dd; float2 inv = 1 / dd, dt = abs(inv); int2 c = (int2)floor(o), st = dd > 0 ? 1 : -1; float2 tn = (c + (dd > 0 ? 1.0 : 0.0) - o) * inv; float4 A = Cell(c);
    [loop] for (int i = 0; i < steps; i++)
    {
        bool xs = tn.x < tn.y; float t = xs ? tn.x : tn.y, h = p.y + d.y * t; float4 k = _FPics.Load(int3(c, 0)) * 255;
        if (h > A.y && d.y > 0) { r.t = (A.y - p.y) / d.y; r.p = p + d * r.t; r.sky = A.z > 0.5; r.pic = (int)(k.y + 0.5); r.n = float3(0, -1, 0); r.shade = k.w; return r; }
        if (h < A.x && d.y < 0) { r.t = (A.x - p.y) / d.y; r.p = p + d * r.t; r.pic = (int)(k.x + 0.5); r.n = float3(0, 1, 0); r.shade = k.z; return r; }
        int2 n = c; if (xs) { n.x += st.x; tn.x += dt.x; } else { n.y += st.y; tn.y += dt.y; }
        float4 B = Cell(n);
        if (Solid(B, h))
        {
            float4 e = _FEdge.Load(int3(c, 0)) * 255; float b = xs ? (st.x > 0 ? e.x : e.y) : (st.y > 0 ? e.z : e.w);
            r.t = t; r.p = p + d * t; r.pic = (int)(b + 0.5) & 127; r.n = xs ? float3(-st.x, 0, 0) : float3(0, 0, st.y); r.shade = k.z; return r;
        }
        c = n; A = B;
    }
    r.sky = true; return r;
}

sampler2D _FSky;
float Zig(float x, float s) { float i = floor(x); return lerp(Hash(float2(i, s)), Hash(float2(i + 1, s)), x - i) - 0.5; }
float Path(float e, float s) { return Zig(e * 3, s) * 0.2 + Zig(e * 8, s + 3) * 0.085 + Zig(e * 21, s + 7) * 0.034 + Zig(e * 55, s + 11) * 0.014; }
float Stroke(float x, float e, float s, float slope, float wide) { float a = Path(e, s), b = (Path(e + 0.004, s) - a) / 0.004 + slope, d = abs(x - a) / sqrt(1 + b * b), c = saturate(1.5 - d / wide); return c * c * 5 + 0.00006 / (d * d + 0.00012); }

// Un rayo lejano: el tronco quebrado y unas ramas que salen de él y se apagan. x: ángulo desde su rumbo; e: altura.
float Bolt(float x, float e, float top, float4 b)
{
    float s = b.x, low = top * max(b.z, 0); if (e > top || e < low) return 0;
    x += Path(top, s); float r = Stroke(x, e, s, 0, b.w) * smoothstep(top, top - 0.08, e);
    for (int i = 0; i < 5; i++)
    {
        float h = Hash(float2(s, i + 20)), from = top * (0.3 + 0.62 * Hash(float2(i + 5, s))), run = from - e, len = 0.07 + 0.2 * h; if (run < 0 || run > len) continue;
        float slope = (i & 1 ? 1 : -1) * (0.35 + 0.9 * Hash(float2(s + 9, i))), q = s + 31 + i * 5; r += Stroke(x - Path(from, s) - slope * run + Path(from, q), e, q, -slope, b.w * 0.6) * 0.4 * (1 - run / len);
    }
    return r;
}

// El cielo pintado (estrellas, luna y montañas) y, delante de las estrellas y detrás de las montañas, nubes que corren y los relámpagos.
float3 SkyColor(float3 d)
{
    float u = frac(atan2(-d.z, d.x) / 6.2831853 + 1), e = d.y / max(length(d.xz), 1e-4), y = 0.5 + 0.625 * e;
    float3 c = Lin(tex2Dlod(_FSky, float4(u, clamp(y, 0.003, 0.985), 0, 0)).rgb); float l = dot(c, 0.333), ridge = _FRidge.SampleLevel(sampler_FRidge, float2(u, 0.5), 0).r, open = smoothstep(-0.0005, 0.0015, y - ridge);
    float3 hill = 0; for (int k = 0; k < 3; k++) { float a = (frac(u - _FStrike[k].x + 0.5) - 0.5) * 6.2831853; hill += _FStrike[k].w * exp(-a * a * 1.5); }
    hill = c * (1 + hill * float3(1.3, 1.5, 2)); if (open <= 0) return hill;
    c *= 1 + 3.2 * smoothstep(0.45, 0.8, l);                                               // la luna y las estrellas, por encima del blanco
    float2 q = d.xz / (max(d.y, 0) + 0.16), go = float2(0.0021, 0.0013) * _FClock; float2 bend = float2(_FClouds.SampleLevel(sampler_FClouds, q * 0.031 + go * 0.6, 0).r, _FClouds.SampleLevel(sampler_FClouds, q.yx * 0.027 - go * 0.5, 0).r) - 0.5;
    float lod = saturate(1 - e * 2) * 1.5, big = _FClouds.SampleLevel(sampler_FClouds, q * 0.045 + bend * 0.12 + go, lod).r, small = _FClouds.SampleLevel(sampler_FClouds, q * 0.16 + bend * 0.3 + go * 2.3, lod).r, n = big * 0.68 + small * 0.32;
    float moon = saturate(dot(d, _FMoonDir.xyz)), close = pow(moon, 24), dens = smoothstep(0.4, 0.68, n) * (1 - 0.65 * pow(moon, 90)) * smoothstep(-0.03, 0.1, e), thick = smoothstep(0.5, 0.85, n);
    float3 cloud = lerp(float3(0.021, 0.025, 0.04), float3(0.006, 0.008, 0.015), thick) + _FMoonCol.rgb * ((1 - thick) * (0.02 + 0.5 * close * close));       // el borde fino, plateado junto a la luna
    c = lerp(c, cloud, dens * 0.93);
    for (int i = 0; i < 3; i++)
    {
        float4 s = _FStrike[i]; if (s.w < 0.004) continue;
        float a = (frac(u - s.x + 0.5) - 0.5) * 6.2831853, h = (e - s.y) * 0.9 / (1 + 0.5 * e), r2 = a * a * 0.6 + h * h * 1.6, g = exp(-r2 / (s.z * s.z)), wide = exp(-r2 * 1.1);
        float body = 0.15 + 1.5 * dens * (1.25 - thick) * (0.45 + 1.1 * small); c += float3(0.5, 0.62, 1) * (s.w * (g * 0.95 + wide * 0.11) * body);      // la nube se enciende por dentro
        if (_FBolt[i].y > 0.004 && abs(a) < 0.7) c += float3(0.75, 0.85, 1.25) * (Bolt(a, e, s.y, _FBolt[i]) * _FBolt[i].y * 1.5);
    }
    return lerp(hill, c, open);
}

float3 HitColor(Hit h, float3 V)
{
    float3 r; if (h.sky) r = SkyColor(-V); else {
    float2 uv = abs(h.n.y) > 0.5 ? float2(h.p.x, h.p.z) / 4 : float2(abs(h.n.x) > 0.5 ? -h.p.z : h.p.x, h.p.y) / 4;
    float3 a = Lin(_FSurf.SampleLevel(sampler_FSurf, float3(uv, h.pic), clamp(log2(1 + h.t) * 0.6, 0, 5)).rgb); Mat m; m.albedo = a; m.spec = 0; m.gloss = 8; m.wrap = 0;
    r = a * Lights(h.p, h.n, h.n, V, h.shade, 1, m, false).dif; }
    return r;
}
#endif
