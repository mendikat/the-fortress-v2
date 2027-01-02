// Todo lo sólido de la presentación. _Kind: 0 textura del juego con relieve, 1 pizarra, 2 roca y hierba, 3 liso, 4 ventana con luz, 5 estandarte, 6 pájaro.
Shader "Fort/TitleHD"
{
    Properties
    {
        _MainTex ("Superficie", 2D) = "gray" {}
        _Moss ("Otra, para las manchas y la hierba", 2D) = "gray" {}
        _Kind ("Clase", Float) = 0
        _Size ("Metros por vuelta", Float) = 4
        _Depth ("Hondura (m)", Float) = 0.08
        _Spec ("Brillo", Float) = 0.4
        _Gloss ("Pulido", Float) = 24
        _Tint ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortTitle.cginc"
            sampler2D _MainTex, _Moss; float _Kind, _Size, _Depth, _Spec, _Gloss; float4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float4 c : COLOR; };

            // c: r fuego que le da de cerca, g variación, b cuánto se mueve, a libre
            v2f vert(float4 v : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, float2 s : TEXCOORD1, float4 c : COLOR)
            {
                v2f o; float3 p = v.xyz;
                if (_Kind > 4.5 && _Kind < 5.5)                                     // la tela: uv2 dice cuánto cuelga y su fase
                {
                    float t = _TTime * 2.1 + s.y * 9; p += n * (sin(s.x * 1.5 - t * 1.6) * 0.30 + sin(s.x * 3.1 + uv.x * 3 - t * 2.7) * 0.11) * min(s.x * 0.33, 1.2) * c.b;
                    if (c.a < 0.5) p.y += sin(s.x * 2.2 - t * 2) * 0.1 * s.x * c.b;
                }
                else if (_Kind > 5.5)                                               // vuelan en corro alrededor de la torre; s: fase y ala
                {
                    float id = s.x, a = id * 2.399 + _TTime * (0.16 + 0.05 * frac(id * 0.618)) + id, r = 15 + 17 * frac(id * 0.381), y = 66 + 15 * frac(id * 0.733) + sin(_TTime * 0.5 + id) * 2; float2 cs; sincos(a, cs.y, cs.x);
                    float flap = sin(_TTime * (7 + 3 * frac(id * 0.27)) + id * 5) * smoothstep(-0.5, 0.4, sin(_TTime * 0.7 + id * 3)) + 0.25;
                    float3 f = float3(-cs.y, 0, cs.x), side = float3(cs.x, 0.25, cs.y); p = float3(14 + cs.x * r, y, 18 + cs.y * r) + f * v.z + side * v.x + float3(0, 1, 0) * abs(v.x) * flap * 0.9; n = float3(0, 1, 0);
                }
                o.w = p; o.pos = mul(UNITY_MATRIX_VP, float4(p, 1)); o.uv = uv; o.n = n; o.c = c; return o;
            }

            float4 Tri(sampler2D t, float3 p, float3 w) { return tex2D(t, p.zy) * w.x + tex2D(t, p.xz) * w.y + tex2D(t, p.xy) * w.z; }
            float Crag(float3 p, float3 w, float lod)                               // la altura de la roca: la textura a dos tamaños y unas lajas
            {
                float3 a = p / 7, b = p / 31 + 0.37, c = p / 90; float l2 = max(lod - 2.1, 0);
                float h = (tex2Dlod(_MainTex, float4(a.zy, 0, lod)).a * w.x + tex2Dlod(_MainTex, float4(a.xz, 0, lod)).a * w.y + tex2Dlod(_MainTex, float4(a.xy, 0, lod)).a * w.z) * 0.5;
                h += (tex2Dlod(_MainTex, float4(b.zy, 0, l2)).a * w.x + tex2Dlod(_MainTex, float4(b.xz, 0, l2)).a * w.y + tex2Dlod(_MainTex, float4(b.xy, 0, l2)).a * w.z) * 2;
                return h + (_FClouds.SampleLevel(sampler_FClouds, c.zy * float2(1, 2.2), l2).r * w.x + _FClouds.SampleLevel(sampler_FClouds, c.xz, l2).r * w.y + _FClouds.SampleLevel(sampler_FClouds, c.xy * float2(1, 2.2), l2).r * w.z) * 5;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_TMirror > 0.5) clip(i.w.y + 0.04);
                float3 V = _WorldSpaceCameraPos - i.w; float dist = length(V); V /= dist; Surf s; s.p = i.w; s.V = V; s.px = i.pos.xy; s.Ng = normalize(i.n); s.wrap = 0; s.spec = _Spec; s.gloss = _Gloss; s.ao = 1;
                if (_Kind > 4.5 && _Kind < 5.5) s.Ng = normalize(cross(ddy(i.w), ddx(i.w))); if (_Kind > 4.5 && dot(s.Ng, V) < 0) s.Ng = -s.Ng;
                s.N = s.Ng; float3 own = 0; float2 uv = i.uv / _Size;
                float big = _FClouds.Sample(sampler_FClouds, float2(i.w.x + i.w.z * 0.7, i.w.y * 0.8 + i.w.z * 0.3) * 0.011).r;
                if (_Kind < 0.5)
                {
                    float2 gx = ddx(uv), gy = ddy(uv); float3 px = ddx(i.w), py = ddy(i.w), N = s.Ng, a = cross(py, N), b = cross(N, px), T = a * gx.x + b * gy.x, B = a * gx.y + b * gy.y; T /= max(length(T), 1e-9); B /= max(length(B), 1e-9); if (dot(px, a) < 0) { T = -T; B = -B; }
                    float near = saturate((40 - dist) / 15); float3 v = float3(dot(V, T), dot(V, B), max(dot(V, N), 0.15));
                    if (near > 0)
                    {
                        const int S = 16; float2 st = -v.xy / v.z * _Depth / _Size * near / S; float ray = 1, h = tex2Dgrad(_MainTex, uv, gx, gy).a, last = h; int k = 0;
                        [loop] for (; k < S && h < ray; k++) { last = h; ray -= 1.0 / S; uv += st; h = tex2Dgrad(_MainTex, uv, gx, gy).a; }
                        if (k > 0) { float x = ray - h, y = last - ray - 1.0 / S; uv -= st * saturate(x / min(x + y, -1e-4)); }
                    }
                    float4 t = tex2Dgrad(_MainTex, uv, gx, gy); float e = max(1.0 / 512, 0.7 * max(length(gx), length(gy)));
                    float2 g = float2(tex2Dgrad(_MainTex, uv + float2(e, 0), gx, gy).a - tex2Dgrad(_MainTex, uv - float2(e, 0), gx, gy).a, tex2Dgrad(_MainTex, uv + float2(0, e), gx, gy).a - tex2Dgrad(_MainTex, uv - float2(0, e), gx, gy).a) * _Depth * 1.5 / (2 * _Size * e);
                    g = clamp(g, -1.5, 1.5); s.N = normalize(N - T * g.x - B * g.y); s.col = Lin(t.rgb) * _Tint.rgb; s.ao = lerp(0.35, 1, smoothstep(0.05, 0.55, t.a));
                    // chorretones de lluvia y verdín en lo bajo, para que los muros no se repitan
                    float across = dot(i.w.xz, abs(N.x) > abs(N.z) ? float2(0, 1) : float2(1, 0)), run = VNoise(float2(across * 1.3, i.w.y * 0.07)) * 0.6 + VNoise(float2(across * 3.7, i.w.y * 0.11 + 5)) * 0.4;
                    s.col *= lerp(0.5, 1.25, smoothstep(0.25, 0.75, big)) * lerp(0.62, 1.08, smoothstep(0.3, 0.62, run)) * (0.85 + 0.3 * i.c.g);
                    float moss = smoothstep(0.52, 0.75, big + 0.25 * exp(-max(i.w.y - 12, 0) * 0.13) - 0.25 * t.a + 0.12 * s.Ng.y); s.col = lerp(s.col, float3(0.055, 0.075, 0.03), moss * 0.6);
                    s.spec *= lerp(0.5, 1.6, smoothstep(0.35, 0.7, run)) * lerp(0.3, 1, t.a);
                }
                else if (_Kind < 1.5)                                               // tejas de pizarra: u a lo largo del alero, v hacia la cumbre
                {
                    float2 q = float2(i.uv.x / 0.42, i.uv.y / 0.36); float row = floor(q.y); q.x += 0.5 * frac(row * 0.5) * 2 + Hash(float2(row, 3)) * 0.3; float2 id = float2(floor(q.x), row), f = frac(q); float w = max(fwidth(q.y), fwidth(q.x)), fade = saturate(1.4 - w * 1.6), r = Hash(id);
                    float gap = smoothstep(0, 0.06 + w, min(f.x, 1 - f.x)), low = smoothstep(0, 0.14 + w, f.y); float3 al = normalize(cross(float3(0, 1, 0.001), s.Ng)), up = cross(s.Ng, al);
                    s.N = normalize(s.Ng + (al * (r - 0.5) * 0.35 + up * (Hash(id + 9) - 0.5) * 0.3 - up * (1 - low) * 0.9) * fade); s.ao = lerp(0.75, gap * (0.45 + 0.55 * low), fade);
                    s.col = float3(0.060, 0.070, 0.092) * lerp(1, 0.6 + 0.8 * r, fade) * (0.55 + 0.9 * big) * _Tint.rgb; s.col = lerp(s.col, float3(0.05, 0.065, 0.03), smoothstep(0.55, 0.72, big) * 0.5); s.spec = 0.75; s.gloss = 20 + 30 * r;
                }
                else if (_Kind < 2.5)
                {
                    float3 w = pow(abs(s.Ng), 4); w /= w.x + w.y + w.z; float4 a = Tri(_MainTex, i.w / 7, w), b = Tri(_MainTex, i.w / 31 + 0.37, w); float crag = VNoise(i.w.xz * 0.21 + i.w.y * 0.13) * 0.5 + VNoise(i.w.xy * 0.63 + i.w.z * 0.4) * 0.3 + VNoise(i.w.zy * 1.7 + i.w.x) * 0.2;
                    float h = a.a * 0.45 + b.a * 1.7 + crag * 1.1, foot = max(length(ddx(i.w)), length(ddy(i.w))), e = max(0.05, foot), lod = max(log2(foot * 512 / 7), 0); float3 X = normalize(cross(s.Ng, float3(0.12, 0.3, 1))), Y = cross(s.Ng, X);
                    float h0 = Crag(i.w, w, lod); float2 g2 = clamp(float2(Crag(i.w + X * e, w, lod) - h0, Crag(i.w + Y * e, w, lod) - h0) / e * lerp(0.5, 2.5, smoothstep(200, 700, dist)), -1.6, 1.6); s.N = normalize(s.Ng - X * g2.x - Y * g2.y); s.ao = lerp(0.35, 1, smoothstep(0.2, 0.9, a.a * 0.5 + b.a * 0.3 + crag * 0.4));
                    float gray = dot(a.rgb * 0.6 + b.rgb * 0.5, 0.333); s.col = Lin(lerp(gray.xxx, a.rgb, 0.3)) * float3(0.44, 0.45, 0.48) * (0.5 + 0.8 * big); s.spec = 0.16; s.gloss = 11;
                    float flat = smoothstep(0.72, 0.9, s.Ng.y + (crag - 0.5) * 0.25) * (i.w.y < 90); float4 g = tex2D(_Moss, i.w.xz / 3.1); s.col = lerp(s.col, Lin(g.rgb) * float3(0.30, 0.42, 0.26) * (0.45 + big), flat); s.spec *= 1 - flat * 0.8;
                    float snow = smoothstep(95, 190, i.w.y + crag * 70) * smoothstep(0.35, 0.72, s.N.y); s.col = lerp(s.col, float3(0.62, 0.68, 0.78), snow); float wet = smoothstep(1.6, 0.1, i.w.y); s.col *= 1 - 0.55 * wet; s.spec += wet * 0.7; s.gloss += wet * 30;
                }
                else if (_Kind < 3.5) { s.col = _Tint.rgb * (0.6 + 0.8 * i.c.g); s.wrap = i.c.a < 0.5 ? 0.35 : 0; }
                else if (_Kind < 4.5)                                               // cristales emplomados con la sala encendida detrás
                {
                    float2 q = i.uv; float fire = 0.8 + 0.2 * VNoise(float2(_TTime * 2.3, i.c.g * 97)), f = frac(i.c.g * 7.3); float2 d = abs(frac(float2(q.x + q.y, q.x - q.y) * 1.7) - 0.5); float w = fwidth(q.x + q.y) * 1.7, lead = smoothstep(0.03 + w, 0.0, min(d.x, d.y)) * saturate(1.3 - w * 3);
                    float2 id = floor(float2(q.x + q.y, q.x - q.y) * 1.7); own = lerp(float3(1.0, 0.36, 0.085), float3(1.0, 0.52, 0.17), f) * (1.5 * i.c.r * fire) * (0.7 + 0.5 * Hash(id + i.c.g * 50)) * (1 - 0.85 * lead) * lerp(1.25, 0.6, saturate(i.c.b)); s.col = 0.01; s.spec = 1; s.gloss = 60;
                    if (q.x > 50)                                                    // el patio, al otro lado del portón: hogueras y humo
                    {
                        float2 c = i.w.xy - float2(0, 14.5); float smoke = Fbm(c * float2(0.8, 0.5) - float2(0, _TTime * 0.5)), fl = 0.85 + 0.3 * VNoise(float2(_TTime * 3, 1)); float2 l = c - float2(-1.5, 0), r = c - float2(1.7, 0.4);
                        own = float3(1, 0.34, 0.07) * (0.10 + 1.5 * exp(-dot(l, l) * 0.55) * fl + 1.1 * exp(-dot(r, r) * 0.7) + 0.35 * exp(-c.y * 0.35)) * (0.35 + 1.1 * smoke);
                    }
                }
                else if (_Kind < 5.5) { float4 t = tex2D(_MainTex, i.uv); clip(t.a - 0.5); s.col = Lin(t.rgb) * _Tint.rgb; s.wrap = 0.5; s.ao = 0.9; }
                else { s.col = 0.006; s.spec = 0; }
                float3 r = Lit(s) + own; if (_Kind < 3.5) r += s.col * float3(1, 0.42, 0.12) * i.c.r * i.c.r * 2.6;
                return float4(TAir(r, i.w, i.pos.xy, false), 1);
            }
            ENDCG
        }
    }
}
