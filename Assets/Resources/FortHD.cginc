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
    float3 e = p - _WorldSpaceCameraPos; float fd = dot(e, e); o.dif += _FFill.rgb * (0.35 + 0.65 * saturate(dot(N, V))) / (1 + fd * 0.09);       // un poco de luz propia, para no andar a ciegas
    o.dif *= ao; o.spec *= ao;
    if (p.y < C.w - 0.01) { float u = C.w - p.y; o.dif *= exp(-u * float3(0.5, 0.16, 0.12)) * (0.7 + Caustics(g + p.y * 0.3, _FClock) * saturate(N.y + 0.35) * exp(-u * 0.25)); o.spec *= 0.2; }
    return o;
}

// La bruma, y el resplandor que dejan en ella las luces cercanas (integral exacta de una luz puntual a lo largo de la mirada).
float3 Air(float3 col, float3 p)
{
    float3 ro = _WorldSpaceCameraPos, rd = p - ro; float len = length(rd); rd /= max(len, 1e-4); float f = exp(-len * _FFogCol.a);
    col = lerp(_FFogCol.rgb, col, f); if (_FUnder > 0.5) return col;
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
float3 SkyColor(float3 d)
{
    float u = frac(atan2(-d.z, d.x) / 6.2831853 + 1), e = d.y / max(length(d.xz), 1e-4), y = 0.5 + 0.625 * e;
    float3 c = Lin(tex2Dlod(_FSky, float4(u, clamp(y, 0.003, 0.985), 0, 0)).rgb); float l = dot(c, 0.333);
    c *= 1 + 3.2 * smoothstep(0.45, 0.8, l);                                               // la luna y las estrellas, por encima del blanco
    float2 q = d.xz / max(d.y + 0.12, 0.05); float n = VNoise(q * 1.1 + _FClock * 0.012) * 0.5 + VNoise(q * 2.7 - _FClock * 0.009) * 0.3 + VNoise(q * 6.1) * 0.2;
    return lerp(c, _FFogCol.rgb * 1.7 + 0.006, smoothstep(0.5, 0.85, n) * 0.55 * saturate(d.y * 5) * (1 - smoothstep(0.45, 0.8, l)));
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
