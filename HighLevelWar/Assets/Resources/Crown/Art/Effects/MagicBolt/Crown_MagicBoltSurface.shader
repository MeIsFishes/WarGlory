Shader "Crown/Effects/MagicBoltSurface"
{
    Properties
    {
        [PerRendererData] _Playback ("Age, travel or charge, opacity, seed",Vector)=(0,1,1,0)
        [PerRendererData] _Impact ("Impact progress (-1 during flight)",Float)=-1
        [Toggle] _Holy ("Holy bolt",Float)=0
        _CoreColor ("Core color",Color)=(1,.91,.57,1)
        _GlowColor ("Glow color",Color)=(1,.32,.046,1)
        _PulseRate ("Pulse speed",Float)=25.1327412
        _CoreScale ("Core width and height",Vector)=(1,1,0,0)
        _WakeScale ("Tail length and width",Vector)=(1,1,0,0)
        _WakeGrowth ("Starting tail length and growth exponent",Vector)=(.3,3,0,0)
        _ChargeShape ("Charge radius, turn speed, brightness",Vector)=(1,1,1,0)
        _ImpactShape ("Radius, turn speed, light strength, ring strength",Vector)=(1,1,1,1)
        _SparkShape ("Count, spread, drift and radius",Vector)=(10,1,1,1)
        _RayShape ("Long ray focus, short ray focus, ray balance, ring width",Vector)=(45,18,.6,.045)
        _FrostMode ("Frost surface (0 off, 1 bolt, 2 breath)",Float)=0
        _FrostShape ("Core scale, tail length, breath width, breath reach time",Vector)=(.28,.72,1,1.35)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Playback;
            float _Impact,_Holy,_PulseRate,_FrostMode;
            float4 _FrostShape;
            float4 _CoreColor,_GlowColor,_CoreScale,_WakeScale,_WakeGrowth,_ChargeShape,_ImpactShape,_SparkShape,_RayShape;
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}

    float frostNoise(float2 p)
    {
        float2 cell=floor(p),t=frac(p);
        t=t*t*(3-2*t);
        return lerp(lerp(hash(cell),hash(cell+float2(1,0)),t.x),
            lerp(hash(cell+float2(0,1)),hash(cell+1),t.x),t.y);
    }
    float frostCloud(float2 p)
    {
        return .56*frostNoise(p)+.29*frostNoise(p*2.03+8.2)+.15*frostNoise(p*4.07-3.7);
    }
    float4 frostBolt(float2 p)
    {
        float2 q=p/max(.01,_FrostShape.x);
        float crystal=1-smoothstep(.42,.58,abs(q.x+.11)*.72+abs(q.y)*2);
        float halo=exp(-4.2*dot(q*float2(.79,1.35),q*float2(.79,1.35)))*.56;
        float tail=max(.01,_FrostShape.y)*lerp(.15,1,smoothstep(0,.8,_Playback.y));
        float back=-p.x/tail;
        float curl=frostCloud(float2(back*5.8-_Playback.x*7,p.y*15));
        float taper=1-smoothstep(.015,lerp(.061,.19,saturate(back)),abs(p.y+(curl-.5)*.11));
        float wake=taper*(1-smoothstep(.22,1,back))*smoothstep(-.02,.22,back)*curl;
        float alpha=saturate(max(max(crystal,halo),wake));
        return float4(lerp(float3(.30,.75,1),float3(.87,.98,1),crystal)*alpha,alpha);
    }
    float4 frostImpact(float2 p,float phase)
    {
        float spread=lerp(.21,1,pow(phase,.36));
        float2 q=(p-float2(phase*.21,-phase*.14))*float2(1,1.23);
        float2 flow=q*4.1+float2(-phase*3.3,phase*2.9);
        float curl=frostCloud(flow+float2(frostNoise(flow+6.1),frostNoise(flow-5.3)));
        float mask=1-smoothstep(spread*.12,spread,length(q)+(curl-.5)*.36);
        float fog=mask*(.24+.76*smoothstep(.19,.73,curl))*(1-smoothstep(.31,1,phase));
        float burst=exp(-18*dot(q,q))*(1-smoothstep(0,.21,phase))*.76;
        float alpha=saturate(fog+burst);
        return float4(lerp(float3(.40,.74,.96),float3(.90,.98,1),saturate(curl+burst))*alpha,alpha);
    }
    float4 frostBreath(float2 uv)
    {
        float along=(uv.x-.10)/.90;
        float width=lerp(.059,_FrostShape.z,pow(saturate(along),.74));
        float band=(1-2*uv.y)/max(.01,width);
        float2 flow=float2(along*6.1-_Playback.x*2.3,band*2.9);
        float2 upper=float2(fmod(flow.x+8.4,3.3)-1.65,flow.y-1.67);
        float2 lower=float2(fmod(flow.x+7.8,3.6)-1.8,flow.y+1.49);
        flow+=float2(-upper.y,upper.x)*exp(-dot(upper,upper)*1.2)*1.35
            -float2(-lower.y,lower.x)*exp(-dot(lower,lower)*1.18)*1.42;
        float2 bend=float2(frostNoise(flow+7.1),frostNoise(flow-4.2))-.5;
        float billow=frostCloud(flow*1.12+bend*1.35),detail=frostCloud(flow*2.4-bend*.72+12.6);
        float side=1-smoothstep(.58,1.13,abs(band+bend.y*.46)+(detail-.5)*.24);
        float reach=.07+pow(saturate(_Playback.x/max(.05,_FrostShape.w)),.82)*.93;
        float head=reach*1.06+(billow-.55)*.17*reach;
        float ends=smoothstep(-.018,.048,along)*(1-smoothstep(head-.24*reach,head,along));
        float body=smoothstep(.19,.83,billow*.78+detail*.28);
        float ribbon=smoothstep(.62,.88,frostNoise(float2(flow.x*.61,flow.y*3.4)+bend));
        float core=exp(-12*band*band)*(1-smoothstep(.08,.56,along));
        float alpha=saturate(side*(.18+body*.65+ribbon*.19)+core*.67)*ends*smoothstep(0,.1,_Playback.x);
        float3 cold=lerp(float3(.32,.58,.82),float3(.90,.98,1),saturate(body*.73+ribbon*.38+core*.84));
        return float4(cold*alpha,alpha);
    }

    float4 holyBolt(float2 p,float phase){
      p.x-=.55;
      float pulse=.94+.06*cos(phase);
      float body=1.-smoothstep(.68,1.,length(p/(float2(.32,.13)*max(.01,_CoreScale.xy))));
      float star=exp(-abs(p.x)*12.-abs(p.y)*7.)*.8
        +exp(-abs(p.x)*7.-abs(p.y)*40.)*.50;
      float halo=exp(-dot(p*float2(2.6,4.2),p*float2(2.6,4.2))*3.)*.46;
      float back=max(0.,-p.x);
      float wake=smoothstep(.02,.19,back)*(1.-smoothstep(.24,1.95,back));
      float taper=1.+back*2.;
      float wave=sin(phase+back*10.)*back*.04;
      float thread=exp(-abs(p.y)*taper*18.)*.60
        +exp(-abs(p.y-wave)*taper*29.)*.25
        +exp(-abs(p.y+wave)*taper*29.)*.25;
      float gold=clamp(max(halo,wake*thread)*pulse,0.,1.);
      float white=clamp(max(body*.97,star)*pulse,0.,1.);
      float alpha=white+gold*(1.-white);
      return float4(_CoreColor.rgb*white+_GlowColor.rgb*gold*(1.-white),alpha);
    }
    float4 holyImpact(float2 p,float t){
      p/=max(.01,_ImpactShape.x);
      float radius=length(p);
      float angle=atan2(p.y,p.x+.00001);
      float spread=1.-pow(1.-t,2.);
      float energy=1.-smoothstep(.10,1.,t);
      float bloom=exp(-radius*radius/(.024+.075*spread))*(1.-smoothstep(.05,.48,t));
      float rayAngle=angle-.32*t*_ImpactShape.y;
      float longRays=pow(abs(cos(rayAngle*2.)),max(.01,_RayShape.x));
      float shortRays=pow(abs(sin(rayAngle*2.)),max(.01,_RayShape.y))*_RayShape.z;
      float rayReach=.19+.66*spread;
      float rays=max(longRays,shortRays)*(1.-smoothstep(rayReach*.13,rayReach,radius))*energy;
      float ringRadius=.10+.64*spread;
      float ringDistance=(radius-ringRadius)/max(.001,_RayShape.w);
      float ring=exp(-ringDistance*ringDistance)
        *(.30+.70*pow(abs(cos(angle*3.+t)),5.))*.27*energy;
      float flecks=0.;
      int count=(int)clamp(_SparkShape.x,0.,32.);
      [loop] for(int i=0;i<count;i++){
        float n=float(i);
        float seed=hash(float2(n,12.));
        float heading=(n+seed*.7)*6.2831853/count;
        float2 direction=float2(cos(heading),sin(heading));
        float distance=(.14+lerp(.37,.71,seed)*spread);
        float2 pos=direction*distance*_SparkShape.y+float2(0.,-.10*t*_SparkShape.z);
        float spark=1.-smoothstep(.009,.031,length(p-pos)/max(.01,_SparkShape.w));
        flecks=max(flecks,spark*(1.-smoothstep(.18+seed*.18,.72+seed*.24,t)));
      }
      float white=saturate(max(bloom,rays*.82)*_ImpactShape.z);
      float gold=saturate(max(max(ring*_ImpactShape.w,flecks*.83),rays*.55))*(1.-white);
      return float4(_CoreColor.rgb*white+_GlowColor.rgb*gold,white+gold);
    }
    float4 mageLight(float core,float glow){
      float inner=clamp(core,0.,1.), outer=clamp(glow,0.,1.)*(1.-inner);
      return float4(_CoreColor.rgb*inner+_GlowColor.rgb*outer,inner+outer);
    }
    float4 mageCharge(float2 p,float t){
      p/=max(.01,_ChargeShape.x);
      float radius=length(p);
      float theta=atan2(p.y,p.x+.00001);
      float strength=smoothstep(0.,.54,t)*_ChargeShape.z;
      float reach=lerp(.57,.18,t);
      float trail=sin(theta*3.+t*14.*_ChargeShape.y-radius*7.);
      float curl=exp(-abs(radius-(reach+.045*trail))*15.);
      float strands=pow(abs(cos(theta*1.5+t*7.*_ChargeShape.y+radius*5.)),5.);
      float bloom=exp(-radius*radius/(.008+.026*t));
      return mageLight(bloom*strength, (curl*strands*.70+bloom*.42)*strength);
    }
    float4 mageBolt(float2 p,float phase){
      p.x-=.55;
      float back=max(0.,-p.x);
      float pulse=.94+.06*cos(phase);
      float head=1.-smoothstep(.55,1.,length(p/(float2(.29,.19)*max(.01,_CoreScale.xy))));
      float halo=exp(-length(p*float2(4.,5.))*3.);
      float envelope=smoothstep(.02,.15,back)*(1.-smoothstep(.22,1.83,back));
      float bend=sin(phase*2.-back*12.)*back*.065;
      float ribbons=exp(-abs(p.y-bend)*(19.+back*9.))*.68
        +exp(-abs(p.y+bend*.7)*(28.+back*10.))*.44;
      return mageLight(head*pulse+envelope*exp(-abs(p.y)*45.)*.21,
        halo*.8+envelope*ribbons);
    }
    float4 mageImpact(float2 p,float t){
      p/=max(.01,_ImpactShape.x);
      float radius=length(p);
      float theta=atan2(p.y,p.x+.00001);
      float spread=1.-pow(1.-t,2.);
      float energy=1.-smoothstep(.18,1.,t);
      float reach=.20+.61*spread;
      float spiral=pow(.5+.5*cos((theta-t*3.15*_ImpactShape.y+radius*4.1)*3.),11.);
      float arms=spiral*smoothstep(.06,.23,radius)*(1.-smoothstep(reach*.49,reach,radius))*energy;
      float flash=exp(-radius*radius/(.025+.047*spread))*(1.-smoothstep(.08,.55,t));
      float rim=exp(-abs(radius-reach*.88)*34.)*energy*.21*_ImpactShape.w;
      float flecks=0.;
      int count=(int)clamp(_SparkShape.x,0.,32.);
      [loop] for(int i=0;i<count;i++){
        float n=float(i);
        float seed=hash(float2(n,18.));
        float angle=(n+seed*.62)*6.2831853/count+t*.4;
        float2 pos=float2(cos(angle),sin(angle))*(.14+(.32+.48*seed)*spread)*_SparkShape.y;
        pos.y+=t*t*.14*_SparkShape.z;
        float spark=1.-smoothstep(.008,.035,length(p-pos)/max(.01,_SparkShape.w));
        flecks=max(flecks,spark*(1.-smoothstep(.15,.85+seed*.14,t)));
      }
      return mageLight(max(flash,arms*.63)*_ImpactShape.z,arms+rim+flecks*.74);
    }

            float4 frag(v2f_img input):SV_Target
            {
                if(_FrostMode>1.5)return frostBreath(input.uv)*_Playback.z;
                if(_FrostMode>.5)
                {
                    float2 icePoint=(input.uv-.5)*float2(2,-2);
                    return (_Impact>=0?frostImpact(icePoint,_Impact):frostBolt(icePoint))*_Playback.z;
                }
                float2 p=(input.uv-.5)*float2(3.2,-2.);
                if(_Impact>=0.)return (_Holy>.5?holyImpact(p,_Impact):mageImpact(p,_Impact))*_Playback.z;
                if(_Playback.x<0.)return mageCharge(p,saturate(_Playback.y))*_Playback.z;
                float phase=_Playback.x*_PulseRate;
                // Keep the front of the bolt on the flight point as the tail stretches.
                float wake=lerp(saturate(_WakeGrowth.x),1.,1.-pow(1.-saturate(_Playback.y),max(.01,_WakeGrowth.y)));
                if(p.x<0.)p/=max(.01,float2(wake,1.)*_WakeScale.xy);
                p.x+=.55;
                return (_Holy>.5?holyBolt(p,phase):mageBolt(p,phase))*_Playback.z;
            }
            ENDCG
        }
    }
}
