Shader "Crown/Effects/FrostMistShot" {
 Properties {
 [PerRendererData] _Playback ("Playback",Vector)=(0,0,1,0)
 [PerRendererData] _MistTail ("Trail length",Float)=0
 }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Cull Off ZWrite Off Blend One OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
 struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 Varyings vert(Vertex v){Varyings o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
 float4 _Playback; float _MistTail;
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
    float noise(float2 p){
      float2 i=floor(p), f=frac(p);f=f*f*(3.-2.*f);
      return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1.),f.x),f.y);
    }
    float4 frag(Varyings input):SV_Target{
      float2 pos=input.uv*2-1,flight=float2(_Playback.y,_MistTail);
      float2 p=pos-float2(.44,0.);
      float2 flow=p*float2(11.,21.)+float2(flight.x*4.,-flight.x*1.4);
      float billow=noise(flow), lace=noise(flow*2.25+billow);
      float back=max(0.,-p.x), along=back/max(.001,flight.y*2.);
      float eddy=(billow-.5)*.083+.024*sin(13.*p.x+flight.x*6.);
      float2 head=float2((p.x+.02)/.155,(p.y-eddy)/.066);
      float tuft=exp(-dot(head,head));
      float fade=(1.-smoothstep(.12,1.,along))*smoothstep(0.,.09,back);
      float width=.045+.046*min(along,1.);
      float wake=0.;
      for(int i=0;i<3;i++){
        float k=float(i);
        float curl=eddy+(.016+.042*min(along,1.))*sin(10.*p.x+k*2.1+flight.x*5.);
        float strand=(p.y-curl)/width;
        wake+=exp(-strand*strand)*fade*.32;
      }
      float density=(tuft*1.32+wake)*(.32+.91*billow+.47*lace);
      float alpha=1.-exp(-1.8*density);
      float3 tint=lerp(float3(.40,.76,.92),float3(.88,.97,1.),clamp(density*.9,0.,1.));
      return float4(tint*alpha,alpha)*_Playback.z;
    }
 ENDCG
 } } }
