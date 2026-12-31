// Los objetos planos: enemigos, muebles, humo y fuego. La luz los toma por su eje y con el cuerpo redondeado.
Shader "Fort/SpriteHD"
{
    Properties
    {
        _MainTex ("Dibujo", 2D) = "white" {}
        _Fire ("Fuego", Float) = 0
        _Warm ("Desde qué naranja", Float) = 0.1
        _Eyes ("Ascuas", Float) = 0
        _All ("Luce todo", Float) = 0
        _Round ("Redondez", Float) = 1
        _Soft ("Mezclar", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
        _Src ("Origen", Float) = 1
        _Dst ("Destino", Float) = 0
        _Mask ("Suavizado", Float) = 1
        _Alpha ("Alfa", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" }
        Cull Off ZWrite [_ZWrite] Blend [_Src] [_Dst] AlphaToMask [_Mask]
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortHD.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; float _Warm, _Fire, _Eyes, _All, _Round, _Soft, _Alpha, _Extra, _Plane; float4 _Pivot;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 r : TEXCOORD2; float3 u : TEXCOORD3; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = float2(uv.x, 1 - uv.y); o.w = mul(unity_ObjectToWorld, v).xyz; o.r = normalize(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0))); o.u = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0))); return o;
            }
            float Lum(float2 uv) { float4 t = tex2D(_MainTex, uv); return dot(t.rgb, 0.333) * t.a; }

            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv); float a = _Soft > 0.5 ? t.a * _Alpha : saturate((t.a - 0.5) / max(fwidth(t.a), 0.0001) + 0.5); clip(a - 0.02);
                float3 V = normalize(_WorldSpaceCameraPos - i.w), F = normalize(cross(i.u, i.r)); if (dot(F, V) < 0) F = -F; float3 raw = t.rgb, col = Lin(raw);
                // relieve: el borde del dibujo se curva hacia fuera, y las luces y sombras pintadas dan los pliegues
                float2 e = _MainTex_TexelSize.xy * 1.5, w = _MainTex_TexelSize.xy * 9; float2 g = float2(Lum(i.uv + float2(e.x, 0)) - Lum(i.uv - float2(e.x, 0)), Lum(i.uv + float2(0, e.y)) - Lum(i.uv - float2(0, e.y)));
                float2 rim = float2(tex2D(_MainTex, i.uv - float2(w.x, 0)).a - tex2D(_MainTex, i.uv + float2(w.x, 0)).a, tex2D(_MainTex, i.uv - float2(0, w.y)).a - tex2D(_MainTex, i.uv + float2(0, w.y)).a);
                float2 s = (float2((i.uv.x - 0.5) * 1.3, 0.12) + rim * 0.75) * _Round - g * 1.6; float3 N = normalize(F + i.r * s.x + i.u * s.y);
                float3 p = _Plane > 0.5 ? i.w : float3(_Pivot.x, i.w.y, _Pivot.z), Ng = _Plane > 0.5 ? F : float3(0, 0, 0); p.y = max(p.y, _Pivot.y + 0.06);
                Mat m; m.albedo = col; m.spec = _Soft > 0.5 ? 0 : 0.25 * saturate(1 - (max(raw.r, max(raw.g, raw.b)) - min(raw.r, min(raw.g, raw.b))) * 4) * dot(raw, 0.333); m.gloss = 26; m.wrap = _Soft > 0.5 ? 1 : _Plane > 0.5 ? 0 : 0.35;
                float ao = _Plane > 0.5 ? Corners(i.w, F) : lerp(0.62, 1, saturate((i.w.y - _Pivot.y) * 2.2)); Out o = Lights(p, N, Ng, V, _Extra, ao, m, true); float3 r = col * o.dif + o.spec;
                float hot = smoothstep(0.72, 0.95, raw.r) * smoothstep(_Warm, _Warm + 0.22, raw.r - raw.b), eye = smoothstep(0.5, 0.72, raw.r) * smoothstep(0.24, 0.42, raw.r - max(raw.g, raw.b));
                r += col * (hot * _Fire + eye * _Eyes + _All); a *= lerp(1, saturate(_All + 0.6), _Soft * 0);
                r = Air(r, i.w); return float4(_Soft > 0.5 ? r * a : r, a);
            }
            ENDCG
        }
    }
}
