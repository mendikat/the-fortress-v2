// Lo que arde, se suma a la imagen: la llama (uv2.x 0), las pavesas que suben de ella (1) las que lleva el viento por delante (2) y el halo del fuego en la bruma (3).
Shader "Fort/TitleFireHD"
{
    SubShader
    {
        Tags { "Queue"="Transparent" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortTitle.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float4 k : TEXCOORD2; };
            // n: alto y ancho, y semilla; s.x: clase
            v2f vert(float4 v : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, float2 s : TEXCOORD1)
            {
                v2f o; float3 p = v.xyz, R = UNITY_MATRIX_V[0].xyz, U = UNITY_MATRIX_V[1].xyz; float seed = n.z, t = _TTime, glow = 1; if (_TMirror > 0.5) U = -U;
                if (s.x < 0.5) { float3 side = normalize(float3(R.x, 0, R.z)); p += side * uv.x * n.y * 0.5 + float3(0, 1, 0) * (uv.y * 0.5 + 0.35) * n.x; }
                else if (s.x > 2.5) { p += (R * uv.x + U * uv.y) * n.x + UNITY_MATRIX_V[2].xyz * 0.9; }      // n.y: qué fuego es
                else
                {
                    float life = 2.4 + 2.5 * frac(seed * 7.31), a = frac(t / life + seed * 13.7), run = floor(t / life + seed * 13.7), r1 = Hash(float2(run, seed * 91)), r2 = Hash(float2(run + 5, seed * 57)); float size = 0.035 + 0.03 * r1;
                    if (s.x < 1.5) { p += float3(r1 - 0.5, 0, r2 - 0.5) * 0.6; p += float3(sin(a * 9 + r1 * 30) * 0.5 * a + a * 1.6, a * (3 + 4 * r2), cos(a * 7 + r2 * 30) * 0.5 * a + a * 0.5); }
                    else { float3 box = float3(26, 14, 30), q = v.xyz * box + float3(0.9, 0.35 + 0.3 * r2, 0.3) * t + float3(sin(t * 0.7 + seed * 40), sin(t * 0.9 + seed * 70), 0) * 0.5; q = (frac((q - _WorldSpaceCameraPos) / box + 0.5) - 0.5) * box; p = q + _WorldSpaceCameraPos + UNITY_MATRIX_V[2].xyz * -14; size *= 0.75; a = frac(seed * 31 + t * 0.21); glow = 0.6; }
                    size = max(size, 0.0011 * length(p - _WorldSpaceCameraPos)); p += (R * uv.x + U * uv.y) * size; glow *= smoothstep(0, 0.1, a) * (1 - a) * (1.3 + sin(t * 17 + seed * 300) * 0.6);
                }
                o.uv = uv; o.w = p; o.k = float4(s.x, seed, glow, s.x > 2.5 ? n.y : 0); o.pos = mul(UNITY_MATRIX_VP, float4(p, 1)); return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 c;
                if (i.k.x < 0.5)
                {
                    float2 q = float2(i.uv.x, i.uv.y * 0.5 + 0.5); float t = _TTime * 1.9 + i.k.y * 40, n = Fbm(float2(q.x * 2.2 + i.k.y * 9, q.y * 2.6 - t)) - 0.5, n2 = Fbm(float2(q.x * 5 - i.k.y * 5, q.y * 5 - t * 1.7)) - 0.5;
                    float x = q.x + (n * 1.1 + n2 * 0.35) * q.y * 1.3, w = 0.5 * pow(saturate(q.y * 5 + 0.25), 0.5) * (1 - q.y) + 0.02, d = 1 - abs(x) / w; d = saturate(d) * smoothstep(0, 0.05, q.y); float hot = saturate(d * 1.5 - q.y * 0.75 + n2 * 0.5);
                    c = lerp(float3(1, 0.13, 0.015), float3(1, 0.42, 0.07), saturate(hot * 2)); c = lerp(c, float3(1, 0.78, 0.38), smoothstep(0.55, 1.1, hot)); c *= smoothstep(0, 0.35, d) * (0.8 + 2.6 * hot * hot);
                }
                else if (i.k.x > 2.5) { float r = length(i.uv), a = saturate(1 - r); c = _TLampCol[(uint)(i.k.w + 0.5)].rgb * (0.0005 * a * a / (r + 0.03)); }
                else { float a = saturate(1 - length(i.uv)); c = float3(1, 0.36, 0.08) * (a * a * 4 * i.k.z); }
                float len = length(i.w - _WorldSpaceCameraPos); return float4(c * exp(-len * 0.0035), 0);
            }
            ENDCG
        }
    }
}
