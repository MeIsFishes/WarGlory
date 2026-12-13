Shader "Crown/Effects/CookRoastFlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Roast ("Grilled steak", 2D) = "white" {}
        _Playback ("Age, flight, opacity, seed", Vector) = (0,0,1,0)
        _Impact ("Arrival progress", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Roast;
            float4 _Playback;
            float _Impact;
            struct Varyings { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                // The projectile quad follows its tangent. Keep the pan lift and steam world-up.
                float2 axis=normalize(unity_ObjectToWorld._m00_m10);
                float2 uv=v.texcoord.xy-.5;
                o.p=axis*uv.x+float2(-axis.y,axis.x)*uv.y;
                return o;
            }
            float2 rotateUV(float2 p,float angle)
            {
                float s,c;
                sincos(angle,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float4 slice(float2 p,float lo,float hi,float glint)
            {
                float2 uv=p/float2(.27,.173)+.5;
                float cut=uv.x-.42*(uv.y-.5);
                float4 meat=tex2D(_Roast,uv);
                float edge=min(cut-lo,hi-cut);
                meat.a*=step(lo,cut)*(1-step(hi,cut));
                meat.rgb=lerp(meat.rgb,float3(1,.58,.16),glint*(1-smoothstep(.006,.043,edge)));
                return float4(meat.rgb*meat.a,meat.a);
            }
            float steam(float2 p,float t,float side)
            {
                float y=p.y-.19*t;
                float x=p.x-side*(.06+.022*sin(37*y+side+3*t));
                return (1-smoothstep(.001,.018,abs(x)))*(1-smoothstep(.02,.11,abs(y)));
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 p=i.p;
                // The final flip occupies the first quarter second of the pre-release pose.
                // The lowered catch pose already includes the steak until the arm lifts again.
                float flight=_Playback.x<0 ? 0 : _Playback.y;
                float flip=saturate((_Playback.x+.75)/.25);
                if(_Playback.x<0 && flip>=1)return 0;
                p.y+=.042*(1-smoothstep(0,.08,flight))-.22*(4*flip*(1-flip));
                p/=lerp(.68,1,smoothstep(0,.24,flight));
                // A single end-over-end flip. Both endpoints show the browned side.
                p=rotateUV(p,-6.2831853*flight);
                if(_Impact<0)return slice(p,-1,2,0)*_Playback.z;

                float t=saturate(_Impact);
                float spread=smoothstep(.16,.83,t);
                float middle=smoothstep(.24,.92,t);
                float squash=1-smoothstep(0,.18,abs(t-.16));
                p/=float2(1+.07*squash,1-.14*squash);
                float shine=smoothstep(.03,.24,t)*(1-smoothstep(.42,.8,t));
                float4 left=slice(rotateUV(p+float2(.172,-.08)*spread,-.38*spread),-1,.36,shine);
                float4 right=slice(rotateUV(p-float2(.172,.08)*spread,.38*spread),.62,2,shine);
                float4 center=slice(p-float2(0,.151)*middle,.36,.62,shine);
                float4 meat=(left+right)*(1-smoothstep(.62,.96,t))+center*(1-smoothstep(.7,1,t));
                float haze=(steam(p,t,-1)+steam(p,t,1))*.63*smoothstep(.22,.64,t)*(1-smoothstep(.68,1,t));
                return (meat+float4(1,.91,.72,1)*haze*(1-meat.a))*_Playback.z;
            }
            ENDCG
        }
    }
}
