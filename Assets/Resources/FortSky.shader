Shader "Fort/Sky"
{
    Properties { _MainTex ("Cielo", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FortShades; float4 _MainTex_TexelSize; float _FortNumShades;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = mul(unity_ObjectToWorld, v).xyz - _WorldSpaceCameraPos; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float u = frac(atan2(-i.d.z, i.d.x) / 6.2831853 + 1);
                float y = 0.5 - 160 * i.d.y / max(length(i.d.xz), 1e-4) * _MainTex_TexelSize.y;
                float c = floor(tex2Dlod(_MainTex, float4(u, clamp(y, 0.002, 0.998), 0, 0)).r * 255 + 0.5);
                return tex2D(_FortShades, float2((c + 0.5) / 256, 0.5 / _FortNumShades));
            }
            ENDCG
        }
    }
}
