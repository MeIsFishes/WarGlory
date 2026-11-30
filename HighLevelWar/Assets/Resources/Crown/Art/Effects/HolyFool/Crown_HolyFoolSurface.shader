Shader "Crown/Effects/HolyFoolLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Progress ("Progress", Range(0,1)) = 0
        _Flash ("Flash intensity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Progress, _Flash;
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o; o.position=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o;
            }
            float bar(float2 p,float2 halfSize)
            {
                float2 q=abs(p)-halfSize;
                return length(max(q,0))+min(max(q.x,q.y),0);
            }
            fixed4 frag(Varyings input):SV_Target
            {
                float t=saturate(_Progress);
                float2 p=input.uv-float2(.5,.33);
                float veil=smoothstep(0,.09,t)*(1-smoothstep(.16,.74,t));
                float pulse=exp(-dot(p*float2(5.8,4.6),p*float2(5.8,4.6)));
                float light=veil*pulse*(.30+.25*saturate(_Flash));
                float rim=length(p*float2(1,2.8))-(.06+.23*smoothstep(0,.55,t));
                light+=.36*veil*exp(-abs(rim)*100);
                // A three-bar Orthodox cross rises from the chest and clears the head before fading.
                float rise=1-pow(1-t,1.65);
                float2 c=p-float2(0,.02+.46*rise);
                float d=bar(c,float2(.012,.093));
                d=min(d,bar(c-float2(0,.069),float2(.035,.009)));
                d=min(d,bar(c-float2(0,.033),float2(.062,.011)));
                float2 foot=c-float2(0,-.041);
                foot.y+=foot.x*.42;
                d=min(d,bar(foot,float2(.041,.010)));
                float visible=smoothstep(.025,.16,t)*(1-smoothstep(.72,1,t));
                float aa=max(.0015,fwidth(d)*.6);
                float cross=visible*(1-smoothstep(-aa,aa,d));
                light+=.47*visible*exp(-max(d,0)*53);
                float motes=0;
                [unroll] for(int i=0;i<7;i++)
                {
                    float phase=frac(i*.38197);
                    float age=saturate((t-phase*.22)*1.4);
                    float2 motePosition=float2((phase-.44)*.52,.015+.31*age+frac(i*.613)*.08);
                    float2 delta=abs(p-motePosition);
                    float star=delta.x*1.8+delta.y*.7;
                    motes+=sin(age*3.14159)*exp(-star*250);
                }
                float alpha=saturate(light+cross+motes*.82);
                float3 rgb=lerp(float3(1,.66,.12),float3(1,.98,.77),saturate(cross+.6*motes));
                return float4(rgb*alpha,alpha);
            }
            ENDCG
        }
    }
}