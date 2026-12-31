// El revelado: resplandor, curva de película, viñeta y grano. Pases: 0 lo que brilla, 1 reducir, 2 ampliar y sumar, 3 final.
Shader "Fort/PostHD"
{
    Properties { _MainTex ("", 2D) = "black" {} _Bloom ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom; float4 _MainTex_TexelSize; float _FUnder, _FClock, _Hurt;
    float3 S(float2 uv) { return tex2D(_MainTex, uv).rgb; }
    float3 Box(float2 uv, float r) { float4 e = _MainTex_TexelSize.xyxy * float4(-1, -1, 1, 1) * r; return (S(uv + e.xy) + S(uv + e.zy) + S(uv + e.xw) + S(uv + e.zw)) * 0.25; }
    float4 Bright(v2f_img i) : SV_Target { float3 c = min(Box(i.uv, 1), 24); float l = max(c.r, max(c.g, c.b)); return float4(c * saturate((l - 0.55) / max(l, 1e-4)), 1); }
    float4 Down(v2f_img i) : SV_Target { return float4((S(i.uv) * 2 + Box(i.uv, 1) * 2 + Box(i.uv, 2)) * 0.2, 1); }
    float4 Up(v2f_img i) : SV_Target { return float4((Box(i.uv, 1) * 2 + Box(i.uv, 0.5)) / 3, 1); }
    float3 Film(float3 x) { return saturate(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14)); }
    float4 Final(v2f_img i) : SV_Target
    {
        float2 uv = i.uv; if (_FUnder > 0.5) uv += float2(sin(uv.y * 14 + _FClock * 2.1), cos(uv.x * 11 + _FClock * 1.7)) * 0.0035;
        float2 q = uv - 0.5; float3 c = S(uv) + tex2D(_Bloom, uv).rgb * 0.17; c *= 1 - dot(q, q) * 0.62;
        if (_FUnder > 0.5) c = c * float3(0.5, 0.95, 1.05) + float3(0.002, 0.012, 0.018);
        c = Film(c * 1.12); float l = dot(c, float3(0.3, 0.59, 0.11)); c = max(lerp(l, c, 1.1), 0); c = pow(c, 1 / 2.2);
        float n = frac(52.9829189 * frac(dot(i.pos.xy + frac(_FClock * 7) * 64, float2(0.06711056, 0.00583715)))); return float4(c + (n - 0.5) * 0.014, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Bright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Down
            ENDCG }
        Pass { Blend One One CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Up
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Final
            ENDCG }
    }
}
