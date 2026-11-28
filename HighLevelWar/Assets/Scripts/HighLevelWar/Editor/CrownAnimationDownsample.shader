Shader "Hidden/Crown/AnimationDownsample"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _CanvasTransform ("Canvas offset and scale", Vector) = (0,0,1,0)
    }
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
            float4 _CanvasTransform;
            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv=i.uv;
                if(any(_CanvasTransform.xyz!=float3(0,0,1)))
                {
                    uv=(uv-0.5-_CanvasTransform.xy)/_CanvasTransform.z+0.5;
                    if(any(uv<0) || any(uv>1))return 0;
                }
                float4 c=tex2Dlod(_MainTex,float4(uv,0,_SourceLod));
                return c.a>0.00001 ? float4(saturate(c.rgb/c.a),c.a) : 0;
            }
            ENDCG
        }
    }
}
