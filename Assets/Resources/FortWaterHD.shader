// El agua: olas, reflejo trazado de las paredes y del cielo, chispas de las antorchas y más opaca cuanto más honda.
Shader "Fort/WaterHD"
{
    SubShader
    {
        Tags { "Queue"="Transparent-100" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortHD.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz; return o; }
            float Wave(float2 p)
            {
                float t = _FClock; return 0.45 * VNoise(p * 1.6 + float2(t * 0.35, t * 0.22)) + 0.3 * VNoise(p * 3.7 - float2(t * 0.42, -t * 0.3)) + 0.16 * VNoise(p * 8.3 + float2(-t * 0.7, t * 0.5)) + 0.09 * VNoise(p * 17 + t);
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 V = _WorldSpaceCameraPos - i.w; float dist = length(V); V /= dist; float2 g = float2(i.w.x, -i.w.z); const float E = 0.035; float h = Wave(g), k = 0.085 / (1 + dist * 0.06);
                float3 N = normalize(float3((h - Wave(g + float2(E, 0))) / E * k, 1, -(h - Wave(g + float2(0, E))) / E * k)); bool under = V.y < 0; if (under) N = -N;
                float4 C = Cell((int2)floor(g)); float deep = max(i.w.y - C.x, 0.05), F = 0.03 + 0.97 * pow(1 - saturate(dot(N, V)), 5); float3 R = reflect(-V, N);
                if (under)                                                    // desde abajo: un espejo ondulado con una ventana de claridad
                {
                    float win = smoothstep(0.62, 0.8, saturate(dot(N, V))); float3 c = lerp(float3(0.006, 0.03, 0.045), float3(0.08, 0.2, 0.25), win) * (0.7 + 0.8 * Caustics(g, _FClock)); return float4(Air(c, i.w) , 0.8);
                }
                R.y = max(R.y, 0.02); Hit q = March(i.w + float3(0, 0.01, 0), normalize(R), 36); float3 ref = HitColor(q, -normalize(R));
                Mat m; m.albedo = 1; m.spec = 1.4; m.gloss = 260; m.wrap = 0.2; Out o = Lights(i.w, N, float3(0, 1, 0), V, 4, 1, m, true);
                // la orilla: espuma tenue donde el agua toca la pared
                float2 f = frac(g); float edge = 9; if (Cell((int2)floor(g) + int2(-1, 0)).x > i.w.y) edge = min(edge, f.x); if (Cell((int2)floor(g) + int2(1, 0)).x > i.w.y) edge = min(edge, 1 - f.x); if (Cell((int2)floor(g) + int2(0, -1)).x > i.w.y) edge = min(edge, f.y); if (Cell((int2)floor(g) + int2(0, 1)).x > i.w.y) edge = min(edge, 1 - f.y);
                float foam = smoothstep(0.09 + 0.05 * sin(_FClock * 1.3 + g.x * 2 + g.y * 2), 0, edge + (h - 0.5) * 0.16) * 0.35;
                float a = 1 - exp(-deep / max(V.y, 0.16) * 0.42); float3 body = float3(0.012, 0.05, 0.055) * (0.4 + o.dif * 1.6);
                float3 c = body * a * (1 - F) + ref * F + o.spec + foam * o.dif * 0.5; a = saturate(a * (1 - F) + F + foam); return float4(Air(c, i.w, a) , a);
            }
            ENDCG
        }
    }
}
