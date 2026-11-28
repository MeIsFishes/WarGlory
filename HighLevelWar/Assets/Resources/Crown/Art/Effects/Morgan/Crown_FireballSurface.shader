Shader "Crown/Effects/FireballSurface"
{
    Properties
    {
        [PerRendererData] _Playback ("Age, travel, opacity, seed",Vector)=(0,1,1,0)
        [PerRendererData] _Impact ("Contact progress (-1 during travel)",Float)=-1
        [PerRendererData] _ImpactAge ("Seconds since contact",Float)=-1
        _Ember ("Ember", Color)=(.32,.064,.026,1)
        _Flame ("Flame", Color)=(.82,.275,.065,1)
        _Hot ("Hot core", Color)=(.99,.66,.24,1)
        _Brightness ("Brightness",Range(.25,1.5))=.92
        _Rate ("Flame phase radians/second",Float)=15
        _Departure ("Departure transition seconds",Float)=.11
        _ContactBlend ("Contact blend / afterglow duration",Range(.05,.85))=.35
        _BurstSeconds ("Burst cloud duration",Float)=.22
        _SparkShape ("Count, velocity, gravity, radius",Vector)=(24,1,1,1)
        _SparkTiming ("Delay, fade start, lifetime, drag",Vector)=(.065,.5,1,1.45)
        _SparkSize ("Spread",Float)=.71
        _SparkCool ("Spark outer color",Color)=(1,.17,.025,1)
        _SparkHot ("Spark core color",Color)=(1,.91,.60,1)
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
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(Input v) { Varyings o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            float4 _Playback;
            float _Impact,_ImpactAge,_BurstSeconds,_SparkSize;
            float4 _SparkShape,_SparkTiming,_SparkCool,_SparkHot;
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
                float noise(float2 p){
                  float2 i=floor(p), f=frac(p); f=f*f*(3.-2.*f);
                  return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                             lerp(hash(i+float2(0,1)),hash(i+float2(1,1)),f.x),f.y);
                }
                float2 sparkPoint(float2 velocity,float t){
                  float drag=max(.001,_SparkTiming.w);
                  return velocity*_SparkShape.y*(1.-exp(-drag*t))/drag+float2(0.,.33*t*t*_SparkShape.z);
                }
                float4 impactSparks(float2 p,float progress){
                  float4 sparks=float4(0.,0.,0.,0.);
                  int count=int(clamp(_SparkShape.x,0.,48.));
                  [loop] for(int i=0;i<count;i++){
                    float n=float(i);
                    float spread=hash(float2(n,2.));
                    float angle=(n+spread*.8)*6.2831853/count;
                    float2 direction=float2(cos(angle),sin(angle));
                    float2 velocity=direction*(.90+1.15*hash(float2(n,4.)))+float2(.22,-.14);
                    float life=lerp(.48,1.,hash(float2(n,6.)))*max(.01,_SparkTiming.z);
                    float delay=spread*_SparkTiming.x;
                    float age=max(0.,progress-delay);
                    float visibility=step(delay,progress)*smoothstep(0.,.075,age)
                      *(1.-smoothstep(life*min(.99,_SparkTiming.y),life,age));
                    float2 head=sparkPoint(velocity,age);
                    float2 tail=sparkPoint(velocity,max(0.,age-lerp(.065,.15,spread)*(1.-age*.62)));
                    float2 trail=head-tail;
                    float along=clamp(dot(p-tail,trail)/max(dot(trail,trail),.00001),0.,1.);
                    float distance=length(p-tail-trail*along);
                    float radius=lerp(.008,.017,hash(float2(n,8.)))*lerp(.38,1.,along)*max(.01,_SparkShape.w);
                    float core=1.-smoothstep(radius*.34,radius,distance);
                    float halo=(1.-smoothstep(radius,radius*3.,distance))*.32;
                    float heat=(1.-smoothstep(.17,life,age))*lerp(.22,1.,along);
                    float4 tint=lerp(_SparkCool,_SparkHot,heat);
                    float alpha=min(1.,(core+halo)*visibility*tint.a);
                    sparks=float4(tint.rgb*alpha,alpha)+sparks*(1.-alpha);
                  }
                  return sparks*(1.-smoothstep(.91,1.,abs(p.y)));
                }
                float4 _Ember, _Flame, _Hot;
                float _Brightness, _Rate, _Departure, _ContactBlend;
                float4 frag(Varyings input):SV_Target {
                  float2 local=(input.uv-.5)*float2(4.,-2.);
                  float growth=lerp(.32,1.,smoothstep(0.,max(.001,_Departure),_Playback.x));
                  float burstProgress=saturate(_ImpactAge>=0.?_ImpactAge/max(.001,_BurstSeconds):_Impact);
                  float contact=smoothstep(0.,_ContactBlend,burstProgress);
                  float2 p=local/growth;
                  // Shorten the trail at release and fold it into the impact.
                  float wake=lerp(.14,1.,smoothstep(0.,.4,_Playback.y))*(1.-.8*contact);
                  if(p.x<0.)p.x/=wake;
                  float a=_Playback.x*_Rate+_Playback.w;
                  float2 drift=float2(cos(a),sin(a));
                  float grain=.65*noise(p*8.+drift)+.35*noise(p*19.-drift);
                  float heat, alpha;
                  {
                    float radius=length(p);
                    float sphere=1.-smoothstep(.25,.36,radius+.085*(grain-.5));
                    float back=clamp(-p.x/1.86,0.,1.);
                    float plume=max(.014,.32*pow(1.-back,.72));
                    float bend=sin(back*13.-a*2.)*back*.15+sin(back*28.-a*3.)*back*.06;
                    float crossSection=abs(p.y-bend)/plume;
                    float tongue=(1.-smoothstep(.35,1.07,crossSection+.65*(grain-.5)))
                      *smoothstep(-.07,.14,-p.x)*(1.-smoothstep(1.55,1.91,-p.x));
                    float hotFace=1.-smoothstep(.03,.35,length(p-float2(.09,-.045)));
                    heat=clamp(max(sphere*(.35+.48*hotFace+.33*grain),
                                   tongue*(.42+.38*grain)*(1.-back*.75)),0.,1.);
                    alpha=clamp(max(sphere,tongue)+.13*exp(-radius*radius*15.),0.,1.);
                  }
                  if(_Impact>=0.){
                    p=local;
                    float progress=burstProgress;
                    float angle=atan2(p.y,p.x+.00001);
                    float lobes=.73+.14*sin(angle*5.+.6)+.09*cos(angle*7.);
                    float reach=(.21+.67*sqrt(progress))*lobes;
                    float d=length(p);
                    float cloud=1.-smoothstep(reach-.12,reach+.08,d+.13*(grain-.5));
                    float rim=exp(-pow(abs(d-reach+.07)/.10,2.));
                    float spark=0.;
                    for(int i=0;i<12;i++){
                      float n=float(i), dir=n*2.4+.3;
                      float2 pos=float2(cos(dir),sin(dir))*(.15+(.60+.20*sin(n))*progress);
                      pos.y+=progress*progress*.14;
                      spark=max(spark,1.-smoothstep(.004,.038,length(p-pos)));
                    }
                    float burstHeat=clamp(max(spark*(.86-.42*progress),.24+.42*(1.-progress)+.48*(grain-.45)-rim*.18),0.,1.);
                    float burstAlpha=max(cloud*(1.-smoothstep(.12,1.,progress)),spark*(1.-progress));
                    heat=lerp(heat,burstHeat,contact);
                    alpha=lerp(alpha,burstAlpha,contact);
                  }
                  float3 fire=lerp(_Ember.rgb,_Flame.rgb,smoothstep(.06,.62,heat));
                  fire=lerp(fire,_Hot.rgb,smoothstep(.68,.99,heat));
                  float4 burst=float4(fire*alpha*_Brightness,alpha);
                  if(_Impact>=0.) {
                    float4 flecks=impactSparks(local*max(.01,_SparkSize),saturate(_Impact));
                    burst=flecks+burst*(1.-flecks.a);
                  }
                  return burst*_Playback.z;
                }
                
            ENDCG
        }
    }
}
