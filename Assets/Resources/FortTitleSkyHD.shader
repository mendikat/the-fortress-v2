Shader "Fort/TitleSkyHD"
{
    SubShader
    {
        Tags { "Queue"="Geometry+10" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortTitle.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 v : POSITION)
            {
                v2f o; o.d = v.xyz; o.pos = mul(UNITY_MATRIX_VP, float4(v.xyz * 1000 + _WorldSpaceCameraPos, 1));
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = 1e-7 * o.pos.w;
                #else
                o.pos.z = o.pos.w * 0.9999999;
                #endif
                return o;
            }
            float4 frag(v2f i) : SV_Target { float3 d = normalize(i.d); return float4(TAir(TSky(d), _WorldSpaceCameraPos + d * 1400, i.pos.xy, true), 1); }
            ENDCG
        }
    }
}
