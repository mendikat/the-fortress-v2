// Lo que la presentación calcula una sola vez. Pases: 0 profundidad desde una dirección; 1 cuánto cielo se ve, por capas de altura.
Shader "Fort/TitleBakeHD"
{
    SubShader
    {
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _BAt, _BR, _BU, _BDir;
            struct v2f { float4 pos : SV_POSITION; float d : TEXCOORD0; };
            v2f vert(float4 v : POSITION)
            {
                v2f o; float3 q = v.xyz - _BAt.xyz; float d = dot(q, _BDir.xyz), z = saturate(d * _BDir.w + 0.5);
                #if !defined(UNITY_REVERSED_Z)
                z = 1 - z;
                #endif
                o.pos = float4(dot(q, _BR.xyz) * _BR.w * 2, -dot(q, _BU.xyz) * _BU.w * 2, z, 1); o.d = d; return o;
            }
            float frag(v2f i) : SV_Target { return i.d; }
            ENDCG
        }
        Pass
        {
            ZTest Always ZWrite Off
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            Texture2D<float> _BTop; float4 _BAt, _BR, _TOpenLo, _TOpenInv; float _BSlice, _BSize;
            float Top(float2 xz) { float2 uv = (xz - _BAt.xz) * _BR.w + 0.5; return _BTop.Load(int3(saturate(uv) * (_BSize - 1), 0)) + _BAt.y; }
            float frag(v2f_img i) : SV_Target
            {
                float3 p = _TOpenLo.xyz + float3(i.uv.x, _BSlice, i.uv.y) / _TOpenInv.xyz; float s = 0; const int A = 20, N = 13;
                for (int a = 0; a < A; a++)
                {
                    float2 d; sincos((a + 0.5) * 6.2831853 / A, d.y, d.x); float top = 0, r = 0.5;
                    for (int k = 0; k < N; k++) { top = max(top, (Top(p.xz + d * r) - p.y) / r); r *= 1.42; }
                    s += 1 / (1 + top * top);
                }
                return s / A * (Top(p.xz) > p.y + 1.5 ? 0.45 : 1);
            }
            ENDCG
        }
    }
}
