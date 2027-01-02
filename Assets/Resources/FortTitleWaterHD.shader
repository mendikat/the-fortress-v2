// El lago: el reflejo de verdad (otra cámara, boca abajo), roto por las ondas, y el reguero de la luna.
Shader "Fort/TitleWaterHD"
{
    SubShader
    {
        Tags { "Queue"="Geometry+5" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortTitle.cginc"
            sampler2D _TReflect;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float4 s : TEXCOORD1; };
            v2f vert(float4 v : POSITION) { v2f o; o.w = v.xyz; o.pos = mul(UNITY_MATRIX_VP, float4(v.xyz, 1)); o.s = ComputeScreenPos(o.pos); return o; }
            float H(float2 p, float lod) { float t = _TTime; return _FClouds.SampleLevel(sampler_FClouds, p * 0.021 + float2(0.0035, 0.0021) * t, lod).r * 1.5 + _FClouds.SampleLevel(sampler_FClouds, p.yx * 0.063 + float2(-0.008, 0.011) * t, lod).r * 0.55 + _FClouds.SampleLevel(sampler_FClouds, p * 0.17 + float2(0.027, -0.019) * t, lod).r * 0.2; }
            float4 frag(v2f i) : SV_Target
            {
                float3 V = _WorldSpaceCameraPos - i.w; float dist = length(V); V /= dist; float2 p = i.w.xz; float foot = max(length(ddx(p)), length(ddy(p))), lod = max(log2(foot * 10), 0), e = max(0.25, foot);
                float h = H(p, lod); float2 g = float2(H(p + float2(e, 0), lod) - h, H(p + float2(0, e), lod) - h) / e; g *= 0.34 * lerp(0.5, 1.2, _FClouds.SampleLevel(sampler_FClouds, p * 0.004 + _TTime * 0.0006, 0).r);      // rachas
                float3 N = normalize(float3(-g.x, 1, -g.y)); float2 uv = i.s.xy / i.s.w; float F = 0.03 + 0.97 * pow(1 - saturate(dot(N, V)), 5);
                float2 o = N.xz * float2(0.55, 0.9) * saturate(9 / dist + 0.16); float3 r = tex2D(_TReflect, clamp(uv + o * float2(1, -1), 0.002, 0.998)).rgb;
                r = lerp(r, tex2D(_TReflect, clamp(uv + o * float2(0.5, -1.9), 0.002, 0.998)).rgb, 0.4);                        // los reflejos se alargan hacia abajo
                float3 c = lerp(float3(0.0018, 0.0045, 0.0065), r, saturate(F * 1.15 + 0.06)); float k = KeyAt(i.w, 0.4);
                float3 M = _TMoon.xyz, Hm = normalize(M + V); c += _TMoonCol.rgb * pow(saturate(dot(normalize(float3(-g.x * 1.6, 1, -g.y * 1.6)), Hm)), 420) * 5; c += _TKeyCol.rgb * 0.004 * k + _TFlash.rgb * 0.01;
                return float4(TAir(c, i.w, i.pos.xy, false), 1);
            }
            ENDCG
        }
    }
}
