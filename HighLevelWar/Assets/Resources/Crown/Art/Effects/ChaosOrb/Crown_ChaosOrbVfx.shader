Shader "Crown/ChaosOrb VFX"
{
    Properties
    {
        [PerRendererData] _MainTex ("Carrier", 2D) = "white" {}
        _OrbTex ("Orb", 2D) = "white" {}
        _NextTex ("Next orb", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _OrbTex, _NextTex;
            float4 _OrbRect, _NextRect, _Effect, _A, _B, _C, _D;
            float2 _Quad;
            static const float PI = 3.14159265;

            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Pixel { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                return o;
            }

            float2 Turn(float2 p, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }

            float4 Surface(sampler2D tex, float4 rect, float2 p)
            {
                float2 uv = float2(p.x, -p.y) * .5 + .5;
                float4 color = tex2D(tex, rect.xy + saturate(uv) * rect.zw);
                color.a *= 1-smoothstep(.98,1.02,max(abs(p.x),abs(p.y)));
                color.rgb *= color.a;
                return color;
            }

            float4 Emit(float3 color,float alpha)
            {
                alpha=saturate(alpha);
                return float4(color*alpha,alpha);
            }

            float2 Orbit(float longitude,float meridian,float radius,float age)
            {
                float across=2*sin((longitude-meridian)*.5)*radius;
                float trail=smoothstep(-.027,.025,age)*(1-smoothstep(.15,.55,age));
                return float2(exp(-across*across*37)*trail,exp(-age*age*890-across*across*24));
            }

            float4 Injection(float2 p)
            {
                float time=_Effect.y,growth=_Effect.z;
                float pressure=smoothstep(0,.19,time)*(1-smoothstep(.26,.61,time));
                float crown=1-smoothstep(-.74,.14,p.y);
                float dent=.27*pressure*exp(-p.x*p.x*10)*crown;
                float2 shell=float2(p.x/(1+.08*pressure*crown),p.y-dent);
                float r=length(shell);
                float2 globe=shell/max(1,r);
                float depth=sqrt(max(0,1-dot(globe,globe)));
                float latitude=acos(clamp(-globe.y,-1,1))/PI;
                float radius=sin(latitude*PI),meridian=4*PI*latitude-.18;
                float longitude=atan2(globe.x,depth+.0001);
                float2 orbit=max(Orbit(longitude,meridian,radius,growth-latitude),
                    Orbit(atan2(globe.x,-depth-.0001),meridian,radius,growth-latitude)*lerp(.60,.33,depth));
                float release=smoothstep(.12,.28,time)*(1-smoothstep(.91,1,time));
                float distance=latitude+.031*sin(longitude-meridian)*radius-lerp(-.052,1.052,growth);
                float fused=1-smoothstep(-.050,.050,distance);
                float seam=exp(-abs(distance)*18)*release;
                float2 flow=Turn(shell,release*(.55-.22*r)*sin(r*3.4-growth*6.2));
                float4 orb=lerp(
                    Surface(_OrbTex,_OrbRect,Turn(flow,.31*seam)/(1+.12*seam*sin(r*8-growth*11))),
                    Surface(_NextTex,_NextRect,Turn(flow,-.25*seam)*lerp(1,.91,seam)),fused);

                float2 hotspot=(p-float2(0,-.91+.23*pressure))/float2(.24,.11);
                float contact=exp(-dot(hotspot,hotspot))*smoothstep(0,.12,time)*(1-smoothstep(.20,.51,time));
                float2 arc=orbit*release;
                float energy=min(.96,.82*contact+.78*arc.x+.88*arc.y+.13*fused*release+.18*seam)
                    *(1-smoothstep(.92,1.04,r));
                float3 violet=lerp(float3(.63,.13,1),float3(1,.70,1),saturate(contact+.84*arc.y+.29*arc.x));
                return lerp(orb,float4(violet,1),energy)*_Effect.w;
            }

            float4 Burst(float2 p)
            {
                float progress=_Effect.y;
                float pull=smoothstep(.32,.53,progress)*(1-smoothstep(.66,.94,progress));
                p.y/=1+.70*pull*exp(-p.x*p.x*2.5)*step(p.y,0);
                float r=length(p),angle=atan2(p.y,p.x+.0001);
                float time=max(0,progress-.22);
                float opening=smoothstep(0,.035,time)*(1-smoothstep(.43,.78,time));
                float wave=sin(r*(11+_A.z*2.9)-time*31+angle*2);
                float twist=_A.y*opening*r*sin(r*4.1-time*10);
                float4 orb=Surface(_OrbTex,_OrbRect,Turn(p,twist)*(1+opening*wave*.073));
                float skin=1-smoothstep(.78,1.03,r);
                float threads=max(0,cos(angle*_A.x+_A.y*4*sin(r*4.9+time*9)+r*9));
                float cracks=pow(threads,12)*skin*smoothstep(.13,.49,r);
                float band=exp(-abs(r-lerp(.17,.94,smoothstep(0,.58,time)))*19)*skin;
                float flash=smoothstep(0,.036,time)*(1-smoothstep(.081,.28,time))*exp(-r*r*6.4);
                float light=saturate(opening*(1.14*cracks+.46*band+.22*pow(max(0,wave),8)*skin)+flash);
                return lerp(orb,float4(lerp(float3(.69,.28,1),float3(1,.91,1),flash),1),light)*_Effect.w;
            }

            float4 Tongue(float2 position)
            {
                float phase=_Effect.y;
                float trim=smoothstep(.32,1,phase);
                float nearest=1e7, along=0, side=0;
                float2 start=_A.xy;
                // Sample the cubic as a short chain so the textured tail stays round as it retracts.
                [unroll] for(int i=1;i<=8;i++)
                {
                    float t=i/8.0,k=1-t;
                    float2 end=k*k*k*_A.xy+3*k*k*t*_B.xy+3*k*t*t*_C.xy+t*t*t*_D.xy;
                    float2 segment=end-start;
                    float u=saturate(dot(position-start,segment)/max(dot(segment,segment),.0001));
                    float2 delta=position-(start+segment*u);
                    float distance=dot(delta,delta);
                    if(distance<nearest)
                    {
                        nearest=distance;
                        along=(i-1+u)/8.0;
                        side=sign(segment.x*delta.y-segment.y*delta.x);
                    }
                    start=end;
                }
                float pull=smoothstep(0,.38,phase);
                float u=lerp(trim,1,along);
                float shoulder=lerp(1,lerp(.36,.075,smoothstep(.30,.98,u)),pull);
                float cap=sqrt(max(0,1-pow(1-saturate(along/.20),2)));
                float width=max(.06,_A.z*shoulder*(1-trim)*lerp(1,cap,pull));
                float crossWidth=sqrt(nearest)/width;
                float4 orb=Surface(_OrbTex,_OrbRect,float2(side*crossWidth,1-2*u));
                float fill=(1-smoothstep(.67,1.0,crossWidth))*smoothstep(0,.13,along);
                float liquid=smoothstep(.07,.38,phase)*fill*.83;
                float gleam=1-smoothstep(.05,.48,abs(side*crossWidth+.22));
                float3 violet=lerp(float3(.40,.10,.79),float3(.96,.62,1),.26+.48*gleam);
                return lerp(orb,float4(violet,1),liquid)*_Effect.w*(1-smoothstep(.87,1.05,crossWidth));
            }

            float4 Drop(float2 p)
            {
                float along=p.y*.5+.5;
                float width=lerp(.16,.88,smoothstep(.02,.80,along));
                float tear=(1-smoothstep(.10,1.2,abs(p.x)/width))*along*(1-smoothstep(.89,1,along));
                float lobe=1-smoothstep(.54,1,length(float2(p.x,p.y*.87-.02)));
                float alpha=lerp(lobe,tear,_Effect.y)*_Effect.w;
                return Emit(lerp(float3(.58,.18,.94),float3(.93,.66,1),lobe*.58+tear*.22),alpha);
            }

            float4 Splash(float2 p)
            {
                float t=_Effect.y;
                float ground=length(p*float2(1,2.7));
                float ring=1-smoothstep(.045,.145,abs(ground-lerp(.30,.84,t)));
                float inner=(1-smoothstep(.03,.12,abs(ground-.46)))*smoothstep(.20,.57,t)*.52;
                float r=length(p*float2(1,.88));
                float rays=smoothstep(.44,.93,cos(atan2(-p.y,p.x+.0001)*12+_Effect.z*2.4));
                float jets=rays*smoothstep(.05,.22,r)*(1-smoothstep(.50,.91,r))
                    *smoothstep(.02,.21,-p.y)*(1-smoothstep(.14,.59,t));
                float alpha=max(max(ring*.88,inner),jets)*_Effect.w;
                return Emit(lerp(float3(.58,.18,.94),float3(.97,.63,1),max(.44*ring,jets)),alpha);
            }

            float4 BlastOver(float4 front,float4 back)
            {
                return front+back*(1-front.a);
            }

            float4 ChainBlast(float2 uv)
            {
                float t=_Effect.y;
                float fade=1-smoothstep(.32,1,t);
                float growth=1-pow(1-t,2.5);
                float2 samplePoint=uv+float2(0,.24);
                float radius=length(samplePoint*float2(1,1.85));
                float shock=1-smoothstep(.018,.088,abs(radius-lerp(.11,.94,growth)));
                float4 result=Emit(float3(1,.58,.24),shock*fade*.6);
                [unroll] for(int i=0;i<7;i++)
                {
                    float noise=frac(sin(dot(float2(i+_Effect.z*29,i*.73+_Effect.z*41),float2(13.41,29.63)))*713.9);
                    float angle=i*.898+noise*.55;
                    float2 direction=float2(cos(angle),sin(angle));
                    float2 drift=direction*(.08+growth*(.12+noise*.16))+float2(0,.08+t*.30);
                    float2 p=(samplePoint-drift)/(.10+growth*(.18+noise*.09));
                    float edge=length(p)+.13*sin(atan2(p.y,p.x)*5+noise*5);
                    float puff=(1-smoothstep(.80,1.06,edge))*fade;
                    float3 ember=lerp(float3(.98,.31,.065),float3(1,.76,.28),1-smoothstep(.13,.82,edge));
                    float3 smoke=lerp(float3(.14,.11,.105),float3(.40,.24,.17),noise);
                    result=BlastOver(Emit(lerp(ember,smoke,smoothstep(.18,.65,t)),puff),result);
                    float2 spark=samplePoint-direction*(.12+(.48+noise*.20)*t)-float2(0,t*(.22-t*.26));
                    float dash=length(float2(dot(spark,direction)*.37,dot(spark,float2(-direction.y,direction.x))));
                    result=BlastOver(Emit(float3(1,.72,.31),(1-smoothstep(.009,.026,dash))*fade),result);
                }
                float core=1-smoothstep(.06,.36,length(samplePoint-float2(0,.08)));
                result=BlastOver(Emit(float3(1,.91,.65),core*(1-smoothstep(0,.28,t))),result);
                return result*(1-smoothstep(.87,1,max(abs(uv.x),abs(uv.y))));
            }

            float4 frag(Pixel input):SV_Target
            {
                float2 p=float2(2*input.uv.x-1,1-2*input.uv.y);
                if(_Effect.x<.5)return Injection(p*_Quad);
                if(_Effect.x<1.5)return Burst(p*_Quad);
                if(_Effect.x<2.5)return Tongue(float2(p.x,-p.y)*_Quad);
                if(_Effect.x<3.5)return Drop(p);
                if(_Effect.x<4.5)return Splash(p);
                return ChainBlast(p);
            }
            ENDCG
        }
    }
}
