Shader "Crown/Effects/Hunt"
{
    Properties
    {
        [PerRendererData] _Effect ("Layer, progress, variant, opacity", Vector) = (0,0,1,1)
        [PerRendererData] _ReactionTex ("Silhouette", 2D) = "black" {}
        [PerRendererData] _ReactionRect ("Atlas rect", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            float4 _Effect, _ReactionRect;
            sampler2D _ReactionTex;
            Varying vert(Vertex v)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }
            static const float3 ink=float3(.20,.13,.13), bone=float3(1,.96,.78),
                honey=float3(.99,.68,.27), ice=float3(.68,.89,1);
            float edge(float d) { return saturate(.5-d/max(.012,fwidth(d))); }
            float fang(float2 p)
            {
                float y=saturate((p.y+.57)*.93);
                return max(abs(abs(p.x)-(.15+.37*y+.09*sin(y*3.14)))-.215*y-.026,
                    max(-.57-p.y,p.y-.51+abs(p.x)*.19));
            }
            float4 paint(float3 c,float a)
            {
                a=saturate(a)*_Effect.w;
                return float4(c*a,a);
            }
            float4 frag(Varying i):SV_Target
            {
                float2 p=i.uv*2-1;
                float t=saturate(_Effect.y),v=_Effect.z,r=length(p);
                int mode=(int)_Effect.x;
                if(mode==0)
                {
                    float d=min(fang(p),abs(p.x)+abs(p.y-.42)*.73-.23);
                    float3 c=lerp(float3(.52,.54,.57),lerp(honey,bone,step(.03,p.y)),v);
                    return paint(lerp(ink,c,edge(d)),edge(d-.124));
                }
                if(mode==1 || mode==2 || mode==8)
                {
                    float x=i.uv.x,y=abs(p.y);
                    float width=(mode==8?.42:.26);
                    float k=y-width*(1.2-x*x);
                    float streak=edge(abs(k)-.064*x)*smoothstep(.01,.62,x)*(1-smoothstep(.8,.99,x));
                    streak+=edge(abs(y-width*1.86*(1.12-x*x*.69))-.045)*smoothstep(.09,.48,x)*(1-smoothstep(.58,.9,x));
                    float wave=0;
                    if(mode==1)
                    {
                        [unroll] for(int n=0;n<2;n++)
                        {
                            float phase=frac(t*2+n*.5);
                            float2 q=float2((x-.86+phase*.77)*3.6,p.y);
                            wave+=edge(abs(length(q)-(.22+.72*phase))-.064)*smoothstep(.02,.21,q.x)*(1-phase);
                        }
                    }
                    else if(mode==2)
                        wave=edge(abs(x+.27*y*y-.94)-.029)*(1-smoothstep(.3,.95,y));
                    else
                        streak+=edge(abs(p.y+.12-.21*x)-.08*x)*(1-smoothstep(.53,.97,x));
                    return paint(lerp(mode==1?honey:ice,bone,saturate(wave+.2)),.83*streak+wave);
                }
                if(mode==3)
                {
                    float close=smoothstep(0,.25,t);
                    float2 q=float2(abs(p.x),abs(p.y)-.75+.36*close);
                    float arc=.14-.52*q.x*q.x;
                    float jaw=abs(q.y-arc)-.052+max(0,q.x-.63);
                    float scale=saturate((q.y+.356)*2.48);
                    float d=max(abs(q.x-.31-.126*scale)-.11*scale,max(-.355-q.y,q.y-arc));
                    float incisor=max(abs(q.x-.122)-.075*saturate((q.y+.07)*5),max(-.07-q.y,q.y-arc));
                    d=min(d,min(jaw,incisor));
                    float cut=edge(abs(abs(p.y-.3*p.x)-.1)-.025)*smoothstep(.56,.72,abs(p.x))*(1-smoothstep(.74,.93,abs(p.x)))*close;
                    return paint(lerp(ink,lerp(honey,bone,close),saturate(edge(d)+cut)),(edge(d-.043)+cut)*(1-smoothstep(.39,1,t)));
                }
                // A heavy landing drives two low banks of dust out from the feet.
                if(mode==4 && v>.5)
                {
                    float spread=1-pow(1-t,4);
                    float2 q=float2(abs(p.x),p.y+.30);
                    float cloud=0,light=0,grit=0;
                    [unroll] for(int n=0;n<7;n++)
                    {
                        float f=n/6.0;
                        float seed=frac(n*.618+.13*sign(p.x)+.25);
                        float2 center=float2(.15+f*.36+spread*(.17+.11*f),
                            (.42*seed+.14*f)*spread+.24*t);
                        float2 d=q-center;
                        d.x=(d.x-.14*d.y)*2.3;
                        d.y/=1-.56*(1-spread);
                        float radius=.17+.21*seed+.13*spread;
                        float body=1-smoothstep(.14,1,length(d)/radius);
                        cloud+=body*.64;
                        light=max(light,body*saturate(.5+d.y/radius+.18*seed));
                        float lift=frac(n*n*.143+n*.45+.31*sign(p.x));
                        float2 speck=q-float2(.22+seed*.25+spread*(.22+.24*f),
                            (.11+.83*lift)*4*t*(1-t));
                        grit+=edge(length(float2(speck.x*2.7,speck.y))-(.035+.034*seed)*(1-t));
                    }
                    float skirt=(1-smoothstep(.02,.23,abs(q.y)))*(1-smoothstep(.32,.72+.23*spread,q.x))*(1-spread);
                    grit=saturate(grit)*smoothstep(0,.1,t);
                    float3 color=lerp(float3(.59,.40,.25),float3(1,.87,.65),saturate(light+.25*skirt+.14*grit));
                    float opacity=max(.64*skirt,min(.76,cloud)*smoothstep(.12,.51,q.x));
                    return paint(color,(opacity+.85*grit)*(1-smoothstep(.17,1,t)));
                }
                if(mode==4 || mode==6)
                {
                    float dust=0,glint=0;
                    [unroll] for(int n=0;n<9;n++)
                    {
                        float seed=frac(n*.618+.15);
                        float a=saturate(t*1.34-.33*frac(n*.37));
                        float2 q=p;
                        if(mode==4)
                        {
                            q-=float2((seed*2-1)*(.49+.57*a),-.26+(.15+.5*frac(n*.41))*4*a*(1-a));
                            q.x*=1.58;
                            dust+=edge(length(q)-(.11+.16*frac(n*.76))*(1-a));
                            glint+=edge(length(q+float2(.018,-.053))-.095*(1-a));
                        }
                        else
                        {
                            q-=float2((seed*2-1)*.81+.075*sin(a*5+n),-.79+a*1.55);
                            q.y*=1.24;
                            float d=max(abs(q.x),abs(q.y))+.34*min(abs(q.x),abs(q.y));
                            float h=sin(a*3.14);
                            dust+=edge(d-h*.129)*h;
                            glint+=edge(abs(q.x)+abs(q.y)-.088*h)*h;
                        }
                    }
                    float3 c=mode==4?float3(.74,.55,.35):float3(.25,.89,.46);
                    return paint(lerp(c,bone,saturate(glint)*.86),dust*(1-smoothstep(.6,1,t)));
                }
                if(mode==5)
                {
                    float2 q=p-float2(.65*t-.32,0);
                    float ray=edge(abs(q.y)+abs(q.x)*.16-.108);
                    float chip=edge(abs(abs(q.y)-.54*q.x-.16)+abs(q.x-.18)*.17-.092);
                    return paint(lerp(ice,bone,ray),(ray+chip)*(1-t));
                }
                if(mode==7)
                {
                    float2 uv=float2(v<0?1-i.uv.x:i.uv.x,i.uv.y);
                    float a=tex2D(_ReactionTex,_ReactionRect.xy+uv*_ReactionRect.zw).a;
                    if(abs(v)>1.5)a*=smoothstep(.39,.66,uv.x)*smoothstep(.21,.34,uv.y)*(1-smoothstep(.39,.59,uv.y));
                    return paint(lerp(ice,bone,uv.y*.64),a);
                }
                float ring=edge(abs(r-.27-t*.59)-.064);
                float star=edge(min(abs(p.x),abs(p.y))+.19*r-.16);
                return paint(lerp(honey,ice,v),(star+ring)*(1-t));
            }
            ENDCG
        }
    }
}
