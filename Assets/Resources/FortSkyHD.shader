Shader "Fort/SkyHD"
{
    SubShader
    {
        Tags { "Queue"="Geometry+10" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "FortHD.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = mul(unity_ObjectToWorld, v).xyz - _WorldSpaceCameraPos; return o; }
            float4 frag(v2f i) : SV_Target { return float4(SkyColor(normalize(i.d)), 1); }
            ENDCG
        }
    }
}
