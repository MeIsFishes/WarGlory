Shader "Crown/Effects/SkyArc"
{
    Properties
    {
        _Core ("Core", Color) = (0.91,0.96,1,1)
        _Branch ("Branches", Color) = (0.56,0.68,1,1)
        _Glow ("Glow", Color) = (0.27,0.24,0.75,0.48)
        _CoreWidth ("Core width / quad width", Range(0.002,0.06)) = 0.018
        _Bend ("Displacement / quad width", Range(0,0.25)) = 0.13
        _BranchSpread ("Branch spread / quad width", Range(0,0.35)) = 0.27
        _ShapeInterval ("Shape interval (seconds)", Range(0.08,1)) = 0.27
        _HoldFraction ("Stable fraction of shape", Range(0,0.95)) = 0.66
        _SparkHz ("Twig flickers per second", Range(0,18)) = 9
        _FootGlow ("Contact glow", Range(0,1)) = 0.78
        [PerRendererData] _Playback ("Age, descent, opacity, seed", Vector) = (0,1,1,2)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Input v) { Varyings o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            float4 _Core, _Branch, _Glow, _Playback;
            float _CoreWidth, _Bend, _BranchSpread, _ShapeInterval, _HoldFraction, _SparkHz, _FootGlow;
            float noiseAt(float k,float pose)
            {
                return frac(sin(k*37.73+pose*13.91+_Playback.w*2.37)*16453.37)*2-1;
            }
            float stepped(float u,float count,float pose)
            {
                float n=u*count;
                return lerp(noiseAt(floor(n),pose),noiseAt(floor(n)+1,pose),frac(n));
            }
            float trunk(float u,float pose,float blend)
            {
                return 0.5 + _Bend * (4*u*(1-u)) *
                    lerp(stepped(u,20,pose),stepped(u,20,pose+1),blend);
            }
            float strokeMask(float d,float width,float aa) { return 1-smoothstep(width,width+aa,abs(d)); }
            fixed4 frag(Varyings input) : SV_Target
            {
                // UV zero is the settled cell foot baseline.
                float u=(1-input.uv.y-0.025)/0.975, x=input.uv.x;
                float cycle=_Playback.x/max(_ShapeInterval,.001), pose=floor(cycle);
                float blend=smoothstep(_HoldFraction,1,frac(cycle));
                float t=saturate(u), d=x-trunk(t,pose,blend);
                float aa=max(fwidth(d)*.7,.001);
                float visible=step(0,u)*(1-smoothstep(min(1,_Playback.y)-.005,min(1,_Playback.y)+.005,u));
                float width=_CoreWidth*lerp(.05,1,smoothstep(0,.32,t));
                float core=strokeMask(d,width,aa)*visible;
                float glow=strokeMask(d,width*.8,width*2+aa)*visible*_Glow.a;
                float forks=0;
                [unroll] for(int i=0;i<6;i++)
                {
                    float root=.14+i*.093, run=.16+.05*noiseAt(i,7);
                    float v=(u-root)/run;
                    float side=(i%2)==0?-1:1;
                    float n=lerp(stepped(saturate(v),5,pose+i),stepped(saturate(v),5,pose+i+1),blend);
                    float reach=side*_BranchSpread*(.75+.18*noiseAt(i,3));
                    float branch=trunk(root,pose,blend)+reach*(saturate(v)+n*.19*sin(3.14159*saturate(v)));
                    float bd=x-branch, mask=step(0,v)*step(v,1);
                    forks=max(forks,mask*strokeMask(bd,_CoreWidth*.47*(1-saturate(v)),max(.001,fwidth(bd)*.65)));
                    float junction=.49;
                    float knot=lerp(stepped(junction,5,pose+i),stepped(junction,5,pose+i+1),blend);
                    float tx=trunk(root,pose,blend)+reach*(junction+knot*.19*sin(3.14159*junction));
                    float tip=(v-junction)*2;
                    float twig=x-(tx+reach*(tip*.16+.07*sin(tip*7)));
                    float pulse=pow(.5+.5*cos(_Playback.x*_SparkHz*6.28318+i*3.7),3);
                    forks=max(forks,mask*step(0,tip)*strokeMask(twig,_CoreWidth*.22,max(.001,fwidth(twig)*.6))*pulse);
                }
                forks*=visible*_Branch.a;
                float foot=exp(-dot(float2((x-.5)*10,(u-1)*48),float2((x-.5)*10,(u-1)*48)))*_FootGlow*step(.999,_Playback.y);
                float main=saturate(max(core,foot)*_Core.a);
                float4 result=float4(_Glow.rgb*glow,glow);
                result=result*(1-forks)+float4(_Branch.rgb*forks,forks);
                return (result*(1-main)+float4(_Core.rgb*main,main))*saturate(_Playback.z);
            }
            ENDCG
        }
    }
}
