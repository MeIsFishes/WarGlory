Shader "Crown/Effects/Channel Filaments"
{
    Properties
    {
        _Tint ("Outer green", Color) = (.04,.69,.16,1)
        _Highlight ("Filament highlight", Color) = (.78,1,.42,1)
        _Speed ("Flow cycles per second", Float) = 1.85
        _Spacing ("Packet spacing in map pixels", Float) = 90
        [PerRendererData] _Effect ("Time, length, seed, flash", Vector) = (0,100,0,1)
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
            #include "UnityCG.cginc"
            struct In { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(In v){ Out o; o.pos=UnityObjectToClipPos(v.pos); o.uv=v.uv; return o; }
            float4 _Effect,_Tint,_Highlight;
            float _Speed,_Spacing;
            float filament(float y,float center,float width){float d=(y-center)/width;return exp(-d*d);}
            float4 frag(Out i):SV_Target
            {
                float x=i.uv.x,y=i.uv.y*2-1;
                float taper=sin(x*UNITY_PI);
                float flow=x*(1+_Effect.y/max(1,_Spacing))-_Effect.x*_Speed-.12;
                float inside=smoothstep(0,.025,x)*(1-smoothstep(.975,1,x));
                float wave=(sin(flow*10)+.38*sin(flow*22+.4))*taper;
                float core=filament(y,wave*.067,.085+taper*.027);
                float a=filament(y,sin(flow*7.2+.5)*taper*.30,.096);
                float b=filament(y,sin(flow*8.6+3)*taper*.25,.07);
                float halo=filament(y,wave*.12,.28+taper*.14);
                float packet=pow(saturate(.5+.5*cos(2*UNITY_PI*flow)),7);
                float nectar=(core*(.36+packet*.44)+a*.32+b*.21*(.6+.4*sin(flow*42)))*inside;
                float2 ds=float2(x*_Effect.y/4.7,y/.24),dt=float2((x-1)*_Effect.y/4.1,y/.21);
                float source=exp(-dot(ds,ds)),tip=exp(-dot(dt,dt));
                float alpha=saturate(nectar+halo*inside*(.16+packet*.13)+source*.42+tip*.47)*lerp(.72,1,_Effect.w);
                float4 color=lerp(_Tint,_Highlight,saturate(nectar*.92+tip*.58+source*.27));
                alpha*=color.a;
                return float4(color.rgb*alpha,alpha);
            }
            ENDCG
        }
    }
}
