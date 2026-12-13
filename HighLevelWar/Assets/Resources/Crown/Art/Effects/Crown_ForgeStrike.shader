Shader "Crown/Effects/ForgeStrike"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Emblem ("Moving emblem", 2D) = "white" {}
        _Playback ("Playback", Vector) = (0,0,1,0)
        _Contact ("Contact UV", Vector) = (.5,.36,0,0)
        _StrikeTime ("Seconds to strike", Float) = .3
        _Lift ("Drop height", Float) = .25
        _Angles ("Lift, impact and rebound degrees", Vector) = (-18,52,12,0)
        _EmblemSize ("Emblem size", Float) = .34
        _EmberTime ("Spark lifetime", Float) = .42
        _Spread ("Spark spread", Float) = 1
        _Gold ("Ember color", Color) = (1,.48,.055,1)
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
            sampler2D _Emblem;
            float4 _Playback, _Contact, _Angles, _Gold;
            float _StrikeTime, _Lift, _EmblemSize, _EmberTime, _Spread;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            float noise1(float x) { return frac(sin(x*73.23+1.37)*437.57); }
            fixed4 frag(Varyings i):SV_Target
            {
                float t=_Playback.x, age=t-_StrikeTime;
                float2 p=i.uv-_Contact.xy;
                float4 result=0;
                if (_EmblemSize>0)
                {
                    float drop=saturate(t/max(.001,_StrikeTime));
                    float rebound=sin(3.14159*saturate(age/.15));
                    float angle=lerp(_Angles.x,_Angles.y,drop*drop)-_Angles.z*rebound;
                    float s,c;
                    sincos(radians(angle),s,c);
                    float2 delta=p-float2(.065*(1-drop),_Lift*(1-drop*drop)+.038*rebound);
                    // Keep the striking face, rather than the centre of the icon, at the contact point.
                    float2 uv=float2(c*delta.x+s*delta.y,-s*delta.x+c*delta.y)/_EmblemSize+float2(.17,.49);
                    float4 emblem=tex2Dlod(_Emblem,float4(saturate(uv),0,0));
                    emblem.a*=saturate(t/.055);
                    result=float4(emblem.rgb*emblem.a,emblem.a);
                }
                if(age>=0 && age<_EmberTime)
                {
                    float life=age/_EmberTime;
                    // Fast core flash, then a warm patch of reflected light at the impact.
                    float hot=exp2(-length(p*float2(.65,1.25))*45-life*35);
                    float halo=exp2(-length(p)*18-life*11);
                    float3 rgb=hot*float3(2,1.6,.84)+halo*_Gold.rgb*1.5;
                    float alpha=hot+halo*.65;
                    float aa=max(fwidth(p.x),fwidth(p.y))*.65;
                    [loop] for(int k=0;k<24;k++)
                    {
                        float seed=k+1+(_EmblemSize>0?29:0);
                        float h=noise1(seed+43), speed=noise1(seed+16);
                        float flight=(life-.11*noise1(seed+12))*(1+.8*speed);
                        if(flight<=0 || flight>=1)continue;
                        float side=k%2==0?1:-1;
                        float2 velocity=float2(side*(.09+.4*noise1(seed)),.21+.71*noise1(seed+8));
                        float gravity=.48+.37*noise1(seed+22);
                        float2 head=velocity*flight-float2(0,gravity*flight*flight);
                        float2 d=p/max(_Spread,.001)-head;
                        float2 tangent=velocity-float2(0,2*gravity*flight);
                        float tail=min(flight,.012+.108*h*h);
                        float t=clamp(-dot(d,tangent)/max(dot(tangent,tangent),.0001),0,tail);
                        float dist=length(d+t*tangent+float2(0,gravity*t*t))*_Spread;
                        float taper=1-t/max(tail,.001);
                        float heat=(.55+.45*speed)*(1-smoothstep(.12,1,flight));
                        float size=(.003+.008*noise1(seed+35))*lerp(.22,1,taper)*(.48+.52*heat);
                        float core=(1-smoothstep(max(0,size-aa),size+aa,dist))*taper;
                        float glow=exp2(-dist*120)*taper;
                        float3 tint=lerp(float3(1,.135,.012),_Gold.rgb,heat);
                        rgb+=heat*(tint*(core+glow*.92)+float3(1,.92,.64)*core*taper*heat);
                        alpha+=heat*(core+glow*.36);
                    }
                    float4 sparks=float4(rgb,saturate(alpha));
                    result=sparks+result*(1-sparks.a);
                }
                return result*_Playback.z;
            }
            ENDCG
        }
    }
}
