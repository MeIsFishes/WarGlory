Shader "Crown/Effects/Northern Ritual Ring" {
 Properties { [PerRendererData] _MainTex("Carrier",2D)="white"{} }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _Effect; // seconds, front half, opacity, interruption age (-1 while emitting)
   struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   Varying vert(appdata_base v) { Varying o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o; }
   float hash(float n){return frac(sin(n*78.233)*43758.5453);}
   float4 frag(Varying i):SV_Target {
    float age=max(0,_Effect.w);
    float remaining=saturate(1-age/.40);
    if(remaining<=0)return 0;
    float pull=1-pow(remaining,1.6);
    float2 p=float2(i.uv.x*240-120,(1-i.uv.y)*336-305);
    const float2 axes=float2(112,27);
    float2 uv=p/axes;
    float radial=length(uv),a=atan2(uv.y,uv.x);
    float dist=abs(radial-1)*max(radial,.001)/max(length(uv/axes),.001);
    bool front=_Effect.y>.5;
    float edge=0,aura=0,sparks=0,time=_Effect.x;
    if(front==(p.y>=0)){
     float sweep=pow(saturate(.5+.5*cos(a*3-time*2.4)),5);
     float stripe=(radial-.91)*85, rune=(radial-.953)*42;
     edge=.48*(exp(-dist*dist/1.8)*(.69+.31*sweep)+.28*exp(-stripe*stripe)+.48*smoothstep(.81,.99,cos(24*a-time*.9))*exp(-rune*rune));
     aura=.34*exp(-dist*.26)*(.46+.38*sweep);
    }
    float seal=1-smoothstep(0,.09,age);edge*=seal;aura*=seal;
    [loop] for(int n=0;n<50;n++){
     float seed=hash(n+1),cycles=time*(.57+.24*seed)+hash(n+3);
     float turn=n<36?6.283185*(n+hash(floor(cycles)+n)*.62)/36:(n-36)*2.39996+floor(cycles)*.42;
     float2 foot=axes*float2(cos(turn),sin(turn))*(n<36?1:sqrt(max(0,(n-36)/14.0))*.87);
     if(front!=(foot.y>=0))continue;
     float life=frac(cycles),h=(49+70*seed)*life,rise=foot.y-p.y;
     float fade=smoothstep(0,.09,life)*(1-smoothstep(.55,1,life));
     if(age>0){
      float2 head=foot+float2((sin(h*.061+seed*6.283185)*.065+cos(turn)*.046)*h,-h);
      float2 focus=float2(0,-255),axis=normalize(focus-head);
      float2 delta=p-lerp(head,focus,pull);
      float along=dot(delta,axis),across=dot(delta,float2(-axis.y,axis.x));
      float streak=2.8+16*sin(pull*3.14159),width=1.3+1.65*seed;
      float beam=exp(-across*across/(width*width)-along*along/(along<0?streak*streak:6));
      float blend=smoothstep(0,.035,age),light=fade*blend*beam;
      sparks+=light*1.5;aura+=light*.5;fade*=1-blend;
     }
     if(rise<0||rise>h+6)continue;
     float x=foot.x+sin(rise*.061+seed*6.283185)*rise*.065+cos(turn)*rise*.046;
     float side=(p.x-x)/(1.3+1.65*seed),tail=(h-rise)/(17+17*seed);
     sparks+=exp(-side*side*1.6-(h-rise)*(h-rise)*.1024)*fade;
     aura+=exp(-side*side*.28-tail*tail*2.6)*fade*.46;
    }
    float energy=saturate(edge+sparks),alpha=saturate((aura*.85+energy)*_Effect.z);
    return float4(lerp(float3(.035,.51,.63),float3(.78,1,1),energy)*alpha,alpha)*remaining;
   }
   ENDCG
  }
 }
}
