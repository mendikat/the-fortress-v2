// Los muebles y adornos con volumen: modelos con color por vértice (madera, piedra, hierro...) o el dibujo recortado con grosor (_UseTex).
Shader "Fort/DecorHD"
{
    Properties { _MainTex ("Dibujo", 2D) = "white" {} _UseTex ("Con dibujo", Float) = 0 _Fire ("Fuego", Float) = 0 _Warm ("Desde qué naranja", Float) = 0.3 _Metal ("Brillo", Float) = 0 _Dim ("Luz que le llega", Float) = 1 _Skin ("Con huesos", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" }
        Cull Off AlphaToMask On
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortHD.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; float _UseTex, _Fire, _Warm, _Metal, _Extra, _Dim, _Skin; float4x4 _Bones[11];
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; float3 w : TEXCOORD2; float3 n : TEXCOORD3; float3 o : TEXCOORD4; float3 r : TEXCOORD5; float3 u : TEXCOORD6; float4 c : COLOR; };
            v2f vert(float4 v : POSITION, float3 n : NORMAL, float4 c : COLOR, float2 uv : TEXCOORD0, float2 k : TEXCOORD1, float4 who : TEXCOORD2, float4 much : TEXCOORD3)
            {
                v2f o; o.o = v.xyz / 32; float3 rt = float3(-1, 0, 0), up = float3(0, 1, 0);
                if (_Skin > 0.5)      // los cuerpos articulados: cada punto sigue a sus huesos
                {
                    float4x4 B = _Bones[(int)who.x] * much.x + _Bones[(int)who.y] * much.y + _Bones[(int)who.z] * much.z + _Bones[(int)who.w] * much.w;
                    v = float4(mul(B, float4(v.xyz, 1)).xyz, 1); n = mul((float3x3)B, n); rt = mul((float3x3)B, rt); up = mul((float3x3)B, up);
                }
                o.w = mul(unity_ObjectToWorld, v).xyz;
                if (k.x > 4.5 && k.x < 5.5) { float t = _FClock * 9 + o.w.x * 13 + o.w.z * 7, h = uv.y; o.w += float3(sin(t + h * 3), 0.6 * sin(t * 1.7), cos(t * 1.3 + h * 2)) * 0.012 * h; }      // la llama baila por la punta
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); o.uv = uv; o.k = k; o.c = c;
                o.n = normalize(mul((float3x3)unity_ObjectToWorld, n)); o.r = normalize(mul((float3x3)unity_ObjectToWorld, rt)); o.u = normalize(mul((float3x3)unity_ObjectToWorld, up)); return o;
            }
            float Lum(float2 uv) { float4 t = tex2D(_MainTex, uv); return dot(t.rgb, 0.333) * t.a; }
            float N3(float3 p) { return VNoise(p.xy + p.z * 1.71 + 40) * 0.5 + VNoise(p.zy * 1.13 - p.x * 1.37 + 90) * 0.5; }

            float4 frag(v2f i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.w), Ng = normalize(i.n); int kind = (int)(i.k.x + 0.5); if (dot(Ng, V) < 0 && (kind == 4 || kind == 7 || kind == 10)) Ng = -Ng;      // telas y hierbas, por las dos caras
                float3 N = Ng, raw = i.c.rgb; float cover = 1, spec = 0.04, gloss = 14, wrap = 0.08, edge = 0; float3 q = i.o;
                if (_UseTex > 0.5)
                {
                    float4 t = kind == 8 ? tex2Dlod(_MainTex, float4(i.uv, 0, 0)) : tex2D(_MainTex, i.uv); raw = t.rgb * i.c.rgb;
                    if (kind != 8)
                    {
                        cover = saturate((t.a - 0.5) / max(fwidth(t.a), 0.0001) + 0.5); clip(cover - 0.02); float2 e = _MainTex_TexelSize.xy * 1.5;
                        float2 g = float2(Lum(i.uv + float2(e.x, 0)) - Lum(i.uv - float2(e.x, 0)), Lum(i.uv + float2(0, e.y)) - Lum(i.uv - float2(0, e.y))); N = normalize(Ng - (i.r * g.x + i.u * g.y) * 1.8);
                    }
                    spec = 0.25 * saturate(1 - (max(raw.r, max(raw.g, raw.b)) - min(raw.r, min(raw.g, raw.b))) * 4) * dot(raw, 0.333) + _Metal * dot(raw, 0.333); gloss = 30;
                }
                else if (kind == 5) { float f = saturate(dot(Ng, V)); float3 c = lerp(float3(1, 0.24, 0.03), float3(1, 0.72, 0.3), saturate(f * 1.3 - i.uv.y * 0.35)); return float4(Air(c * (2.2 + 3 * f), i.w), 1); }
                else if (kind == 9) { float f = saturate(dot(Ng, V)); return float4(Air(Lin(raw) * _Fire * (1.2 + 2.2 * f * f), i.w), 1); }      // brasas
                else if (kind == 1)
                {   // la veta corre a lo largo de cada tabla
                    float3 a = i.k.y < 0.5 ? q.xyz : i.k.y < 1.5 ? q.yzx : q.zxy; float g = VNoise(float2((a.y + a.z * 1.3) * 42 + VNoise(a.xy * 5) * 2, a.x * 3.2)), f = VNoise(float2((a.y - a.z) * 120, a.x * 7));
                    raw *= 0.62 + 0.42 * g + 0.24 * f; N = normalize(N + (g - 0.5) * 0.25 * float3(0.6, 0.2, 0.6)); spec = 0.06; gloss = 20;
                }
                else if (kind == 2) { float g = N3(q * 7) * 0.6 + N3(q * 23) * 0.4, f = N3(q * 70); raw *= 0.62 + 0.55 * g + 0.2 * f; N = normalize(N + (float3(N3(q * 20 + 3), N3(q * 20 + 17), N3(q * 20 + 31)) - 0.5) * 0.55); spec = 0.05; }
                else if (kind == 3) { float g = N3(q * 16); raw *= 0.72 + 0.5 * g; N = normalize(N + (float3(N3(q * 30 + 3), N3(q * 30 + 17), N3(q * 30 + 31)) - 0.5) * 0.18); spec = 0.55; gloss = 34; }
                else if (kind == 10)
                {   // placa pulida: picada, con arañazos, y que brilla más de refilón
                    float g = N3(q * 11), f = N3(q * 46), s = VNoise(float2((q.x + q.z) * 9, q.y * 150)); raw *= 0.66 + 0.46 * g + 0.16 * f + 0.1 * s;
                    N = normalize(N + (float3(N3(q * 24 + 3), N3(q * 24 + 17), N3(q * 24 + 31)) - 0.5) * 0.16); spec = 0.7 + 0.7 * g; gloss = 58; edge = pow(1 - saturate(dot(N, V)), 3.5);
                }
                else if (kind == 4) { raw *= 0.84 + 0.3 * N3(q * 38); wrap = 0.25; spec = 0; }
                else if (kind == 7) { raw *= 0.7 + 0.6 * VNoise(float2((q.x + q.z) * 60, q.y * 24)); wrap = 0.35; spec = 0; }
                else raw *= 0.86 + 0.28 * N3(q * 18);
                float3 col = Lin(saturate(raw)); Mat m; m.albedo = col; m.spec = spec; m.gloss = gloss; m.wrap = wrap;
                int2 cc = (int2)floor(float2(i.w.x, -i.w.z)); float4 C = Cell(cc); float up = i.w.y - C.x, ao = Corners(i.w, Ng) * lerp(0.5, 1, saturate(up * 3 + 0.15 + saturate(Ng.y)));
                Out o = Lights(i.w, N, Ng, V, _Extra, ao, m, true); float3 r = (col * o.dif + o.spec) * _Dim;
                r += o.dif * edge * 0.3;
                if (kind == 6) r += col * 0.35;
                if (_UseTex > 0.5) r += col * (_Fire * smoothstep(0.72, 0.95, raw.r) * smoothstep(_Warm, _Warm + 0.22, raw.r - raw.b));
                return float4(Air(r, i.w), cover);
            }
            ENDCG
        }
    }
}
