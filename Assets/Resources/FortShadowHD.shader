// La sombra de un objeto tendida en el suelo, y la mancha oscura bajo sus pies (con _Blob).
Shader "Fort/ShadowHD"
{
    Properties { _MainTex ("Dibujo", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest+10" }
        Cull Off ZWrite Off Blend Zero OneMinusSrcAlpha Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortHD.cginc"
            sampler2D _MainTex; float _Blob, _Force;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = float2(uv.x, 1 - uv.y); o.w = mul(unity_ObjectToWorld, v).xyz; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float4 C = Cell((int2)floor(float2(i.w.x, -i.w.z))); clip(0.06 - abs(C.x - i.w.y)); float a;
                if (_Blob > 0.5) { float d = length(i.uv * 2 - 1); a = saturate(1 - d); a = a * a * (3 - 2 * a); }
                else { float b = 0.6 + i.uv.y * 4.2; a = tex2Dlod(_MainTex, float4(i.uv, 0, b)).a * (1 - i.uv.y * 0.75); a *= smoothstep(0, 0.02, i.uv.y); }
                return float4(0, 0, 0, a * _Force * Mist(i.w).a);
            }
            ENDCG
        }
    }
}
