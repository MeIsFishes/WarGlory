Shader "Crown/Effects/LightningSurface"
{
    Properties
    {
        [PerRendererData] _Playback ("Age, travel, opacity, seed",Vector)=(0,1,1,0)
        [PerRendererData] _Impact ("Contact progress (-1 during travel)",Float)=-1
        [PerRendererData] _BeamSpan ("Beam span in cells",Float)=1
        _HealingWave ("Healing wave",Float)=0
        _Rate ("Changes per second",Float)=9
        _Branches ("Branches",Range(0,1))=.85
        _Core ("Core",Color)=(.81,.89,1,1)
        _Glow ("Glow",Color)=(.29,.34,.84,1)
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
            float _Impact,_BeamSpan,_HealingWave;
            float _Rate,_Branches; float4 _Core,_Glow;
            float randomAt(float knot, float stroke) {
              return frac(sin(knot*47.27 + stroke*31.73 + 1.9)*19341.37);
            }
            float kink(float x, float count, float stroke) {
              float k=x*count;
              return lerp(randomAt(floor(k),stroke),randomAt(floor(k)+1.,stroke),frac(k))-.5;
            }
            float strokePath(float x,float stroke) {
              return sin(3.14159*x)*(.58*kink(x,8.,stroke)+.29*kink(x,21.,stroke+13.));
            }
            float path(float x,float stroke) {
              return lerp(strokePath(x,stroke),strokePath(x,stroke+1.),smoothstep(.60,1.,frac(_Playback.x*_Rate+_Playback.w)));
            }
            float WaveGlow(float distance,float width) {
              float scaled=distance/width;
              return exp(-scaled*scaled);
            }
            float4 HealingWave(float2 uv) {
              float x=uv.x*_BeamSpan, y=1.-uv.y*2., age=_Playback.x, end=_Playback.y*_BeamSpan;
              float envelope=1.-smoothstep(0.,.24,x-end);
              float pinned=smoothstep(0.,.72,min(x,end-x));
              float spine=.16*pinned*sin(x*2.-age*31.);
              float strand=pinned*(.21*sin(x*2.65-age*24.)+.11);
              float glints=pow(.5+.5*cos(x*5.3-age*34.),4.);
              float core=.87*WaveGlow(y-spine,.095)+.29*WaveGlow(y-strand,.071);
              float halo=.77*WaveGlow(y-spine,.27)+.41*WaveGlow(y-strand,.18)+.21*glints*WaveGlow(y,.4);
              float intensity=envelope*_Playback.z;
              float alpha=saturate((core+halo*.68)*intensity);
              float3 rgb=lerp(float3(.96,.71,.23),float3(1.,.99,.85),saturate(core*intensity/max(alpha,.001)));
              return float4(rgb*alpha,alpha);
            }
            float4 frag(Varyings input):SV_Target {
              if(_HealingWave>.5)return HealingWave(input.uv);
              float x=input.uv.x; float travel=_Playback.x*_Rate+_Playback.w; float front=_Playback.y;
              float y=input.uv.y*2.-1.;
              float stroke=floor(travel), age=frac(_Playback.x*_Rate+_Playback.w);
              float visible=smoothstep(-.004,.008,x)*(1.-smoothstep(front-.008,front+.004,x));
              float offset=y-path(clamp(x,0.,1.),stroke);
              // Use screen-space distance near steep bends so adjacent samples still overlap.
              float pixelSpan=length(float2(ddx(offset),ddy(offset)));
              float d=abs(offset)/max(.058,1.85*pixelSpan);
              float core=exp(-d*d);
              float glow=exp(-d*d*.12);
              float forks=0.;
              for(int i=0;i<4;i++){
                float id=float(i);
                float root=.10+id*.21+.05*randomAt(id,stroke);
                float run=.10+.09*randomAt(id+7.,stroke);
                float u=clamp((x-root)/run,0.,1.);
                float side=fmod(id+stroke,2.)<1.?1.:-1.;
                float branch=path(root,stroke)+side*u*(.31+.22*randomAt(id+9.,stroke))
                             +sin(u*3.14159)*kink(u,4.,id+stroke)*.23;
                float distance=abs(y-branch);
                float segment=step(root,x)*(1.-smoothstep(.66,1.,u));
                forks=max(forks,segment*exp(-distance*distance/.0019));
              }
              float pulse=.85+.15*(.5+.5*cos(age*6.2831853));
              float alpha=clamp((.83*core+.34*glow+.62*forks*_Branches)*pulse*_Playback.z*visible,0.,1.);
              float3 rgb=lerp(_Glow.rgb,_Core.rgb,core);
              return float4(rgb*alpha,alpha);
            }
            ENDCG
        }
    }
}
