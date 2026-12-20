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
            // The lit fold, side veins and edge all move in the leaf's own curved coordinates.
            float4 leaf(float2 p,float side,float growth,float aa)
            {
                p.x*=side;
                float open=smoothstep(.10,.95,growth);
                float2 q=turn(p,lerp(-1.32,-.23-.22*side,open));
                float span=(.07+.74*growth)*(1+.10*side);
                float u=saturate(q.x/span);
                float arch=4*u*(1-u);
                float rib=arch*(.10-.052*side+.026*sin(5*u))*growth;
                float v=q.y-rib;
                float veinPos=4.6*u-abs(v)*(5.4+3.1*u);
                float width=arch*growth*(.145+.068*open)*(.87+.24*u);
                float lip=width*(1+.18*side*sign(v)+.038*sin(6.283*veinPos));
                float d=max(abs(v)-lip,max(-q.x,q.x-span));
                float feather=.022+.65*aa;
                float edge=1-smoothstep(-.022-feather,feather,d);
                float fold=smoothstep(-.014,.014,v);
                float across=saturate(abs(v)/max(.004,lip));
                float sun=saturate(.16+.46*fold+.23*sin(3.14*across)+.18*u
                    -.16*across+.061*sin(6.283*veinPos)+.018*sin(66*u+23*v));
                float3 paint=lerp(float3(.13,.235,.14),float3(.49,.62,.23),sun);
                paint=lerp(paint,float3(.84,.81,.37),smoothstep(.64,1,sun)*.76);
                float ribs=ink(frac(veinPos+.5)-.5,.035,aa*5)*arch*(1-across);
                float midrib=ink(v,.012*(1-.65*u),aa);
                float rim=ink(d+.023,.009,aa)*fold;
                paint=lerp(paint,float3(.96,.84,.45),saturate(.65*midrib+.37*ribs+.62*rim));
                paint=lerp(float3(.39,.50,.26),paint,edge);
                float alpha=1-smoothstep(-feather,feather,d);
                float veil=1-smoothstep(-feather,feather*2.6,d);
                paint=lerp(float3(.85,.95,.65),paint,alpha);
                alpha=(.76*alpha+.24*veil)*smoothstep(.0,.15,growth);
                return float4(paint*alpha,alpha);
            }

            float vaporNoise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                float n=cell.x+37*cell.y;
                return lerp(lerp(rnd(n),rnd(n+1),f.x),lerp(rnd(n+37),rnd(n+38),f.x),f.y);
            }

            float4 sprout(float2 p,float t,float aa)
            {
                // The crown stays still. Only the leaf blades unfold and the air shimmers.
                float2 basePoint=float2(0,-.51);
                float2 tip=float2(-.056,.215);
                float h=saturate((p.y-basePoint.y)/(tip.y-basePoint.y));
                float mist=1-smoothstep(.10,.81,h);
                float ripple=sin(p.y*28+4*t+1.1*sin(15*p.y-6*t))+.35*sin(61*p.y-7*t);
                float distortion=.004*smoothstep(.02,.48,abs(p.x))+.021*mist*mist;
                float2 refracted=p+float2(ripple*distortion,0);
                float2 spine=lerp(basePoint,tip,h);
                spine.x+=h*(1-h)*(.36-.58*h);
                float radius=.026+.014*(1-h);
                float x=refracted.x-spine.x;
                float stem=length(refracted-spine)-radius;
                float light=saturate(1-abs(x/radius+.29));
                float3 sap=lerp(float3(.24,.34,.135),float3(.76,.78,.34),light);
                sap=lerp(sap,float3(.77,.96,.73),mist);
                float blur=.016+.56*aa+.115*mist*mist;
                float solid=(1-smoothstep(-blur,blur,stem))*smoothstep(.12,.65,h);
                solid*=1-smoothstep(-.016,.033,p.y-tip.y);
                float4 result=float4(sap*solid,solid)*smoothstep(.035,.245,t);
                float2 local=refracted-tip;
                float4 leftLeaf=leaf(local,-1,smoothstep(.08,.64,t),aa);
                float4 rightLeaf=leaf(local,1,smoothstep(.02,.57,t),aa);
                result=leftLeaf+result*(1-leftLeaf.a);
                result=rightLeaf+result*(1-rightLeaf.a);

                // A broad, translucent bank of mist and finer wisps mask the end of the stem.
                float2 air=p+float2(0,.30);
                float2 flow=air*float2(3.6,5.2)+float2(.66*t,-.94*t);
                float drift=vaporNoise(flow+8)-.5;
                float billow=vaporNoise(flow*2.2+float2(-1.3*t,drift*2.6));
                float fine=vaporNoise(flow*4.7+float2(drift*3,billow*2));
                air.y+=.15*drift+.072*(billow-.5)+.028*(fine-.5);
                float bank=exp(-dot(air*air,float2(5.6,13)));
                float wisps=exp(-dot(air*air,float2(3.4,32)))*smoothstep(.3,.98,billow+.25*fine);
                float ribbon=air.y+.075*sin(air.x*8+2*t)+.12*(fine-.5);
                float eddy=exp(-4.6*air.x*air.x-145*ribbon*ribbon);
                float fog=saturate(bank*(.53+.38*drift+.22*fine)+.33*wisps+.20*eddy);
                fog*=1-smoothstep(.72,.97,max(abs(p.x),abs(p.y)));
                float3 tint=lerp(float3(.61,.87,.79),float3(.98,1,.86),billow);
                result=lerp(result,float4(tint,1),fog);
                return result*smoothstep(0,.17,t)*(1-smoothstep(.80,1,t))*_Effect.w;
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
                else if(mode==1)return sprout(p,t,aa);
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
