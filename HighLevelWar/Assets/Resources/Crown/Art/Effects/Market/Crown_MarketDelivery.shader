Shader "Crown/Effects/MarketDelivery"
{
    Properties
    {
        [PerRendererData] _Effect ("Layer, item, phase, rotation", Vector) = (0,0,0,0)
        [NoScaleOffset] _TableTex ("Vendor table", 2D) = "black" {}
        [NoScaleOffset] _AppleTex ("Apple", 2D) = "black" {}
        [NoScaleOffset] _BananaTex ("Banana", 2D) = "black" {}
        [NoScaleOffset] _BottleTex ("Green potion", 2D) = "black" {}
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
            sampler2D _TableTex, _AppleTex, _BananaTex, _BottleTex;
            float4 _Effect;

            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Screen { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Screen vert(Vertex v)
            {
                Screen o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv*2-1;
                return o;
            }
            float2 rotate2(float2 p,float a)
            {
                float s,c;
                sincos(a,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float fill(float d)
            {
                float w=max(.002,fwidth(d)*.62);
                return 1-smoothstep(-w,w,d);
            }
            float4 ink(float3 c,float a){return float4(c*a,a);}
            float4 over(float4 a,float4 b){return a*(1-b.a)+b;}
            float hash21(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                    lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
            }
            float3 hue(float id)
            {
                if(id<2.5)return float3(.94,.20,.085);
                if(id<3.5)return float3(1,.68,.105);
                if(id<4.5)return float3(.31,.83,.19);
                if(id<5.5)return float3(.98,.17,.14);
                return float3(.14,.64,.97);
            }

            // Preserve the glass highlights, cork and the painted dark contour in all variants.
            float4 prop(float2 p,float id,float t,float angle)
            {
                float2 q=rotate2(p,angle);
                float4 texel;
                if(id<2.5)texel=tex2D(_AppleTex,q*.58+float2(.48,.545));
                else if(id<3.5)texel=tex2D(_BananaTex,q*float2(.58,.87)+.5);
                else
                {
                    texel=tex2D(_BottleTex,q*.64+.5);
                    float3 glass=texel.rgb;
                    float chroma=max(0,glass.g-glass.b)*smoothstep(-.10,.08,glass.g-glass.r)*step(q.y,.04);
                    float dye=smoothstep(.018,.165,chroma);
                    float3 wine=float3(glass.g*1.24,glass.b*.85+glass.r*.22,glass.b*.72+glass.r*.08);
                    float3 sky=float3(glass.b*.86,glass.r*.42+glass.g*.33,glass.g*1.22);
                    if(id>4.5)texel.rgb=lerp(glass,id<5.5?wine:sky,dye);
                    float flash=saturate(1-abs(p.x+.34*p.y-.65*sin(9*t)) * 13);
                    texel.rgb+=float3(1,.94,.77)*flash*.26*smoothstep(.25,.85,glass.g);
                }
                texel.a*=step(max(abs(q.x),abs(q.y)),1);
                return ink(texel.rgb,texel.a*smoothstep(.05,.34,texel.a));
            }

            // The landing compresses two puffs below the feet. Each one curls away from the stand.
            float4 dust(float2 p,float t)
            {
                float speed=t*(2-t);
                float2 q=float2(abs(p.x)-.35-.34*speed,p.y-.23*t);
                float grain=noise(p*float2(23,17)-float2(0,t*3));
                float curl=noise(q*float2(7,6)+grain*.6);
                float cloud=length(q/float2(.15+.14*speed,.11+.23*speed))-.7*curl-.35*grain;
                float4 result=ink(lerp(float3(.47,.30,.17),float3(1,.86,.62),saturate(curl+q.y)),
                    (1-smoothstep(.14,.78,cloud))*(1-smoothstep(.07,.97,t))*.80);
                [unroll] for(int i=0;i<8;i++)
                {
                    float j=frac(.618*i+.24);
                    float2 v=float2((i&1)?1:-1,1);
                    float2 piece=p-v*float2(.32+(.21+.38*j)*speed,4*t*(1-t)*(.14+.45*frac(j*8)));
                    piece=rotate2(piece,7*j+8*t);
                    float chip=fill(length(piece*float2(.6,1.8))-.024);
                    result=over(result,ink(lerp(float3(.44,.25,.11),float3(.99,.76,.42),j),chip*(1-t)));
                }
                return result;
            }

            // Narrow, fading streaks follow the local tangent of the parabolic flight.
            float4 trail(float2 p,float3 c,float a,float angle)
            {
                float2 q=rotate2(p,-angle);
                q.y+=.1*q.x*q.x;
                float stroke=fill(length(q*float2(1.22,10))-.93);
                float mist=exp(-dot(q,q*float2(4,19)));
                return ink(lerp(c,float3(1,.92,.68),.53),a*a*(stroke*.54+mist*.25));
            }

            // Contact and the afterglow are separate so the receiver stays visible.
            float4 appleBloom(float2 p,float t)
            {
                float3 jade=float3(.13,.88,.46),sun=float3(1,.99,.67);
                float4 v=0;
                // Two ends of a broken spiral lift from the waist, opening around the face.
                [unroll] for(int i=0;i<2;i++)
                {
                    float u=saturate((t-i*.105)*1.13);
                    float h=u*(2-u);
                    float2 q=p*float2(i==0?1:-1,1);
                    q.y+=.10+i*.13-.38*h;
                    q.y-=.24*q.x;
                    q/=float2(.29+.35*h,.19+.21*h);
                    float d=length(q)-1;
                    float sweep=q.y+.36*q.x;
                    float mask=smoothstep(-.82,.58,q.x)*smoothstep(-1.05,-.30,sweep+1.13-1.85*h)
                        *(1-smoothstep(-1.1,.12,sweep-2.4*h));
                    float width=.041*mask;
                    float strength=mask*smoothstep(0,.19,u)*(1-smoothstep(.36,.93,u));
                    strength*=1-smoothstep(.22,.57,p.y-.65*abs(p.x));
                    v=over(v,ink(jade,.63*exp(-5*abs(d))*strength));
                    v=over(v,ink(lerp(jade,sun,saturate(.55-q.y*.45)),fill(abs(d)-width)*strength));
                }
                // Small tapered leaves turn edge-on as they drift upward.
                [unroll] for(int j=0;j<6;j++)
                {
                    float seed=frac(.381966*j+.31);
                    float side=(j&1)?1:-1;
                    float u=saturate((t-seed*.13)*1.14);
                    float a=u*(2-u);
                    float2 center=float2(side*(.09+(.38+.29*seed)*a+.055*sin(4.8*u+2*seed)),
                        -.22+.64*a+(.28*(j/2)-.26)*sin(3.1*u));
                    float2 leaf=rotate2(p-center,side*(.7-2.6*a+seed));
                    leaf.x/=.075+.044*seed;
                    leaf.y=(leaf.y-.024*leaf.x*leaf.x)/(.022+.026*abs(sin(6*u+4*seed)));
                    float edge=abs(leaf.y)+leaf.x*leaf.x;
                    float vis=smoothstep(0,.14,u)*(1-smoothstep(.49,.99,u));
                    float3 tint=lerp(float3(.07,.46,.19),float3(.81,1,.38),saturate(.48+.62*leaf.y-.22*leaf.x));
                    v=over(v,ink(tint,fill(edge-1)*vis));
                    v=over(v,ink(sun,.75*fill(edge-.84)*fill(abs(leaf.y)-.13)*vis));
                }
                return v;
            }

            // Two rising crescents trace the outer silhouette, followed by fine amber filaments.
            float4 goldenSurge(float2 p,float t)
            {
                float4 v=0;
                float3 amber=float3(1,.51,.06);
                float2 pulse=rotate2(p,-.15);
                [unroll] for(int i=0;i<2;i++)
                {
                    float u=saturate((t-.088*i)*1.18);
                    float k=u*(2-u);
                    float2 q=pulse*float2(i==0?1:-1,1);
                    float head=-.46+1.38*k;
                    float tail=-.59+1.02*u*u;
                    float a=saturate((q.y-tail)/(head-tail));
                    float taper=4*a*(1-a);
                    float curve=q.y-.36;
                    float d=q.x-.23-.37*k+.53*curve*curve;
                    float width=.051*taper*(1-.51*k);
                    float vis=(1-smoothstep(.43,1,u))*smoothstep(0,.19,u);
                    float glow=exp(-11*abs(d))*taper;
                    v=over(v,ink(amber,glow*.74*vis));
                    float mask=fill(abs(d)-width)*saturate(taper*6);
                    v=over(v,ink(lerp(amber,float3(1,.99,.76),saturate(.57-12*d+.36*a)),mask*vis));
                    float thread=fill(abs(d+.072*taper+.025)-.009)*taper;
                    v=over(v,ink(float3(1,.84,.32),thread*vis));
                }
                // The pulse follows the curve upwards and breaks into airborne embers.
                float h=saturate(1.38*t);
                float edge=pulse.y-.37+.96*(1-h)*(1-h)+.76*abs(pulse.x);
                float energy=exp(-3.9*abs(pulse.x)-18*abs(edge))*smoothstep(.04,.23,t)*(1-smoothstep(.36,.69,t));
                return over(v,ink(float3(1,.84,.43),energy));
            }

            float4 fruitHit(float2 p,float id,float t)
            {
                bool apple=id<2.5;
                float3 honey=float3(1,.72,.18);
                float3 tint=apple?float3(.57,1,.31):honey;
                float3 core=float3(1,.98,.78);
                float4 v;
                [branch] if(apple)v=appleBloom(p,t);
                else v=goldenSurge(p,t);
                float sides=1-smoothstep(.22,.44,p.y-abs(p.x)*.92);
                // Stagger the onset and lifetime of the rising pollen and sparks.
                [unroll] for(int i=0;i<15;i++)
                {
                    float seed=frac(.618034*i+.11);
                    float b=frac(.75488*i+.52);
                    float u=saturate((t-.22*b)*(1.02+.52*seed));
                    float h=u*(2-u);
                    float2 dir=float2((seed-.5)*1.48,.3+.51*b);
                    float2 q=p-dir*h;
                    q.y+=.19+.15*sin(i*2.4);
                    if(apple)q.x+=.075*sin(6*u+5*seed);
                    else q.x-=.17*u-.095;
                    float strength=sides*smoothstep(.02,.26,u)*(1-smoothstep(.52,1,u));
                    float rad=.012+.013*b;
                    float2 delta=apple?float2(q.x,q.y*.70):rotate2(q,.33)*float2(1.22,.31);
                    float r=length(delta);
                    v=over(v,ink(tint,.56*exp(-31*length(q))*strength));
                    v=over(v,ink(lerp(tint,core,b),fill(r-rad)*strength));
                }
                float impact=1-smoothstep(.03,.39,t);
                float flash=1-smoothstep(.015,.21,t);
                float2 ray=rotate2(p,apple?.22:-.76);
                float r=length(p);
                float ring=abs(r-.09-.42*t*(2-t));
                float3 glow=apple?lerp(float3(1,.34,.17),tint,smoothstep(.03,.28,t)):honey;
                v=over(v,ink(glow,impact*(.81*exp(-14*r*r)+.31*exp(-41*ring))));
                float strike=exp(-abs(ray.y)*60-abs(ray.x)*5)+exp(-abs(ray.x)*54-abs(ray.y)*10);
                v=over(v,ink(core,flash*saturate(strike+exp(-65*r*r))));
                return v*(1-smoothstep(.79,1,t))*(1-smoothstep(.88,.99,r));
            }
            // Low droplets spread sideways from the contact point; sharp glass tumbles above them.
            float4 splash(float2 p,float t,float3 c)
            {
                float4 v=0;
                float fade=1-smoothstep(.48,1,t);
                [unroll] for(int i=0;i<13;i++)
                {
                    float seed=frac(i*.618+.143);
                    float side=(i&1)?1:-1;
                    float k=frac(5.21*seed);
                    float u=saturate(t*(1+.24*k));
                    float2 center=float2(side*(.04+(.35+.43*seed)*u),
                        (.22+.52*k)*4*u*(1-u)+(.32*seed-.14)*u);
                    float2 q=rotate2(p-center,side*(seed+u*7));
                    if((i&1)==((i>>1)&1))
                    {
                        float edge=max(max(q.x*1.4-q.y*.6,-q.x*1.3-q.y*.6),q.y-.035)-.023;
                        float3 reflection=lerp(c*.55,float3(1,.98,.83),saturate(.52+q.x*23));
                        v=over(v,ink(reflection,fill(edge)*fade));
                    }
                    else
                    {
                        float r=length(q*float2(1,.78));
                        float3 drop=lerp(c*.76,float3(1,.96,.76),saturate(.3+q.y*16-q.x*9));
                        v=over(v,ink(drop,fill(r-.032-seed*.027)*fade));
                    }
                }
                return v;
            }

            // Broken meniscus and highlights on an irregular, spreading wet patch.
            float4 spill(float2 p,float age,float3 c)
            {
                float t=saturate(age/.61);
                float spread=1-(1-t)*(1-t);
                float fade=1-smoothstep(.63,1.08,age);
                float radius=length(p);
                float rough=noise(4.3*p+1.8)+.43*noise(10*p);
                float edge=radius-spread*(.50+.32*rough)-.06;
                float4 v=ink(float3(.12,.075,.04),fill(edge-.043)*.53);
                float wet=fill(edge);
                float swirls=noise(p*6.3+rough-age*.47);
                float3 stain=lerp(c*float3(.49,.41,.38),c*1.14,swirls);
                float rim=fill(abs(edge+.042)-.022);
                float glints=smoothstep(.49,.82,noise(float2(9,15)*p+t*.59));
                float light=rim*(.33+.44*glints);
                float front=radius-.72*saturate(age*2.25);
                light+=fill(abs(front+.07*rough)-.019)*(1-t)*.56;
                light+=fill(abs(edge+.15)-.017)*glints*.55;
                v=over(v,ink(lerp(stain,float3(1,.94,.8),saturate(light)),wet*.88));
                [unroll] for(int i=0;i<7;i++)
                {
                    float j=frac(.71*i);
                    float2 q=rotate2(p,2.41*i)-float2((.78+.105*j)*spread,0);
                    float d=length(q*float2(.8,1.16))-(.031+.038*j);
                    float3 col=lerp(c*.58,1,.72*fill(d+.027));
                    v=over(v,ink(col,fill(d)*spread));
                }
                return v*fade;
            }

            // Broad cut ends echo the dyed glass of the vendor's flasks.
            float4 emblem(float2 p,float t,float3 c,bool minus)
            {
                float2 q=abs(p);
                bool vertical=!minus && q.y>q.x;
                // Fold the vertical stroke onto the horizontal one for a shared profile.
                q=vertical?q.yx:q;
                float grain=(noise(19*p)-.5)*(1-smoothstep(.035,.08,fwidth(p.x)));
                float width=(minus?.102:.095)+.033*smoothstep(.245,.434,q.x);
                float d=max(q.y-width,q.x-.462+.48*q.y);
                if(!minus)d=min(d,(q.x+q.y-.232)*.71);
                d+=.011*grain;

                // Upper-left light, a low shadow facet and a fine warm ink contour.
                float across=vertical?-p.x:p.y;
                float along=vertical?p.y:-p.x;
                float3 glass=lerp(c,float3(.64,.49,.22),.055);
                float aa=max(.012,fwidth(p.x)*.5);
                float lit=smoothstep(-aa,aa,across+.017);
                float cap=smoothstep(.347,.412,q.x);
                lit=lerp(lit,step(0,along),cap);
                float3 face=lerp(glass*.6,lerp(glass,float3(1,.96,.76),.22),lit);
                if(!minus)
                {
                    float3 center=lerp(glass*.84,lerp(glass,1,.30),saturate(.44+3.3*(p.y-p.x)));
                    face=lerp(center,face,smoothstep(.128-aa,.128+aa,q.x+q.y));
                }
                float edge=smoothstep(-.043,-.017,d)*saturate(.43+across*3+p.y-p.x);
                face=lerp(face,float3(1,.94,.70),edge*.59)+grain*.10;
                float aura=exp(-10*max(0,d))*(1-smoothstep(.14,.38,d));
                float4 v=ink(c,aura*.33);
                v=over(v,ink(float3(.095,.055,.035),.96*fill(d-.034)));
                v=over(v,ink(face,fill(d)));
                return v*smoothstep(0,.075,t)*(1-smoothstep(.41,1,t));
            }

            float4 frag(Screen input):SV_Target
            {
                float2 p=input.uv;
                float mode=_Effect.x,id=_Effect.y,t=_Effect.z;
                float3 c=hue(id);
                if(mode<.5)
                {
                    float4 table=tex2D(_TableTex,float2(p.x*_Effect.w,p.y)*.5+.5);
                    return ink(table.rgb,table.a);
                }
                if(mode<1.5)return dust(p,t/.52);
                if(mode<2.5)return prop(p,id,t,_Effect.w);
                if(mode<3.5)return trail(p,c,t,_Effect.w);
                if(mode<4.5)return fruitHit(p,id,t);
                if(mode<5.5)return spill(p,t,c);
                if(mode<6.5)return splash(p,t,c);
                return emblem(p,t,c,id>5.5);
            }
            ENDCG
        }
    }
}
