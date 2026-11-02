Shader "Hidden/Crown/AnimationDownsample"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c=tex2D(_MainTex,i.uv);
                return float4(c.rgb*c.a,c.a);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _SourceLod;
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c=tex2Dlod(_MainTex,float4(i.uv,0,_SourceLod));
                return c.a>0.00001 ? float4(saturate(c.rgb/c.a),c.a) : 0;
            }
            ENDCG
        }
    }
}
