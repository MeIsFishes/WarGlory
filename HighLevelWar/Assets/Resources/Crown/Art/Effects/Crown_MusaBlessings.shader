Shader "Crown/Effects/MusaBlessings"
{
    Properties
    {
        [PerRendererData] _MainTex ("Quad", 2D) = "white" {}
        [PerRendererData] _ReactionTex ("Current pose", 2D) = "white" {}
        [PerRendererData] _ReactionRect ("Pose UV", Vector) = (0,0,1,1)
        [PerRendererData] _Effect ("Layer, phase, variation, opacity", Vector) = (0,0,0,0)
        [PerRendererData] _SpellScale ("Drawn size", Vector) = (1,1,40,40)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Effect, _ReactionRect, _SpellScale;
            sampler2D _ReactionTex;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }

            float2 turn(float2 p,float a)
            {
                float s,c;
                sincos(a,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float rnd(float k)
            {
                float3 p=frac(k*float3(.1031,.11369,.13787));
                p+=dot(p,p.yzx+19.19);
                return frac((p.x+p.y)*p.z);
            }
            float ink(float d,float width,float aa)
            {
                return saturate((width-abs(d))/aa+.5)*saturate(2*width/aa);
            }
            float star(float2 p,float size)
            {
                float2 q=sqrt(abs(p)/size);
                return 1-smoothstep(.7,1.12,q.x+q.y);
            }
            float inscribed(float2 p,float aa)
            {
                float2 q=abs(turn(p,.785398));
                return ink(max(q.x,q.y)-.53,.017,aa);
            }
            // Analytic layers match CrownBoardController.Blessing. All clocks are event-local.
            float4 frag(Varyings i):SV_Target
            {
                int mode=(int)_Effect.x;
                float t=saturate(_Effect.y), variant=_Effect.z;
                float2 p=i.uv*2-1;
                float aa=max(.001,max(fwidth(p.x),fwidth(p.y)));
                float r=length(p);
                float3 gold=float3(1,.63,.16), jade=float3(.07,.88,.51), light=float3(1,.97,.71);
                float3 hue=gold;
                float fade=smoothstep(0,.1,t)*(1-smoothstep(.67,1,t));
                float body=0,shine=0;
                if(mode==0) // focus on the gem
                {
                    hue=lerp(jade,gold,variant);
                    body=exp(-r*r*9)*.85+ink(r-.22-.49*t,.019,aa)*.53;
                    shine=star(turn(p,.34*t),.96)+star(turn(p,.78),.60)+exp(-r*r*80);
                }
                else if(mode==1) // dew spreading from the selected cell
                {
                    hue=jade;
                    float dist=abs(p.x)+abs(p.y);
                    float path=min(abs(p.x),abs(p.y));
                    float wave=dist-.92*(1-pow(1-t,2));
                    body=exp(-path*17-wave*wave*18)*.72;
                    shine=ink(wave,.012,aa)*exp(-path*9)+star(abs(p)-float2(.8,0),.14)*t+star(abs(p)-float2(0,.8),.14)*t;
                }
                else if(mode==2) // reverse orrery
                {
                    float2 q=turn(p,2.7*t);
                    float ring=.72+.14*smoothstep(0,.34,t)-.36*smoothstep(.63,1,t);
                    float angle=atan2(q.y,q.x+.00001);
                    body=.65*ink(r-ring,.029,aa)+.45*ink(r-ring+.14,.019,aa)
                        +exp(-18*abs(r-ring))*.37;
                    float ticks=pow(saturate(cos(angle*24)),6)*ink(r-ring+.07,.061,aa);
                    shine=ticks+star(abs(q)-float2(ring,0),.23)+star(abs(q)-float2(0,ring),.23);
                    float2 chart=turn(p,-1.8*t)/ring;
                    shine+=.78*(inscribed(chart,aa)+inscribed(turn(chart,.785398),aa));
                }
                else if(mode==3) // echo, using the target's live silhouette
                {
                    float2 uv=float2(variant<0?1-i.uv.x:i.uv.x,i.uv.y);
                    float4 pose=tex2D(_ReactionTex,_ReactionRect.xy+uv*_ReactionRect.zw);
                    body=pose.a*.82;
                    shine=body*dot(pose.rgb,float3(.31,.53,.16));
                }
                else if(mode==4) // spring
                {
                    hue=jade;
                    float y=p.y+1;
                    body=exp(-p.x*p.x*11)*saturate(1-y*.45)*smoothstep(0,.22,y)*.68;
                    float2 streak=float2(abs(p.x)-.16,p.y+.82-t*1.56);
                    shine=star(streak*_SpellScale.zw/40.,.31)+ink(streak.x,.025,aa)*exp(-streak.y*streak.y*4)*.82;
                }
                else if(mode==5) // returning droplets
                {
                    hue=jade;
                    for(int k=0;k<5;k++)
                    {
                        float a=k*2.4+1.2*t;
                        float2 q=p-turn(float2(.80*(1-t),0),a);
                        body+=exp(-dot(q,q)*74)*.7;
                        shine+=star(q,.24);
                    }
                }
                else if(mode==6) // shield
                {
                    hue=lerp(gold,jade,variant*.48);
                    float2 q=p*(1+.24*(1-t));
                    float edge=max(abs(q.x)-.57,max(q.y-.55,-q.y-.77+.84*pow(abs(q.x)+.001,1.8)));
                    body=.21*(1-smoothstep(-aa,aa,edge))+.59*ink(edge,.037,aa);
                    shine=.63*ink(edge+.083,.016,aa)+star(q,.47);
                }
                else if(mode==7) // ward, magic seal or fatigue strike
                {
                    hue=variant==1?float3(.25,.91,.81):gold;
                    float2 q=turn(p,t*.8);
                    body=ink(r-.78,.026,aa)+.44*exp(-r*r*4);
                    shine=inscribed(q,aa)+inscribed(turn(q,.785398),aa);
                    if(variant==2)shine+=star(p,.88);
                    else
                    {
                        float eye=abs(p.y)+1.05*p.x*p.x;
                        shine+=ink(eye-.25,.029,aa)+ink(r-.11,.043,aa);
                    }
                }
                else // gathering grains, airborne wake and impact
                {
                    hue=float3(.98,.47,.058);
                    // The wake is long and narrow. Only the particle positions follow its aspect.
                    float2 grainScale=_SpellScale.zw/32.;
                    float grainAA=max(.001,fwidth(p.x)*grainScale.x);
                    [loop] for(int j=0;j<17;j++)
                    {
                        float s=rnd(j+31),u=rnd(j+11);
                        float2 q;
                        if(mode==9)
                        {
                            float x=frac(t*1.56+s);
                            q=float2(1.74*x-.87,(u-.5)*(1.25-x)+.10*sin(12*x+j));
                        }
                        else
                        {
                            float life=mode==8?1-t:1-pow(1-t,3);
                            q=turn(float2(life*(.35+.48*s),0),u*6.283+life*.46);
                            if(mode==10)q.y-=.42*t*t;
                        }
                        float2 d=(p-q)*grainScale;
                        float a=ink(length(d),.026+.051*s,grainAA);
                        body+=a;shine+=a*u;
                    }
                    if(mode==10)body+=.45*ink(r-t*.87,.035,aa)*(1-t);
                    if(mode==8)shine+=star(p,.54)*t;
                }
                float alpha=saturate(body+shine)*fade*_Effect.w;
                return float4(lerp(hue,light,saturate(shine))*alpha,alpha);
            }
            ENDCG
        }
    }
}
