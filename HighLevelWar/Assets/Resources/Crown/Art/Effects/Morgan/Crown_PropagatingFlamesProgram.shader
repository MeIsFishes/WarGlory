Shader "Crown/Effects/Propagating Cell Flames"
{
    Properties
    {
        _Flames ("Fire-heavy animation atlas", 2D) = "white" {}
        _Atlas ("Atlas columns, rows", Vector) = (4,3,0,0)
        _Grid ("Flame columns, rows", Vector) = (3,2,0,0)
        _Jitter ("Within-slot x/y scatter", Vector) = (.76,.56,0,0)
        _Size ("Min/max flame size in cells", Vector) = (.38,.60,0,0)
        _Scale ("Cells across this quad", Float) = 1.65
        _Origin ("Quad center relative to cell", Vector) = (0,.1875,0,0)
        _Tint ("Flame tint", Color) = (1,1,1,1)
        [PerRendererData] _Effect ("Phase, cell x, cell y, flash", Vector) = (.25,0,0,1)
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
            struct In { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(In v){ Out o; o.pos=UnityObjectToClipPos(v.pos); o.uv=v.uv; return o; }
            sampler2D _Flames;
            float4 _Flames_TexelSize,_Atlas,_Grid,_Jitter,_Size,_Origin,_Tint,_Effect;
            float _Scale;
            float rnd(float3 v){return frac(sin(dot(v,float3(12.9898,78.233,43.71)))*42758.545);}
            float4 frag(Out i):SV_Target
            {
                float2 cell=(i.uv-.5)*_Scale+_Origin.xy;
                float4 sum=0;
                float2 grid=clamp(round(_Grid.xy),1,4),atlas=max(1,round(_Atlas.xy));
                // Farther flames are painted first so overlapping tongues read as separate patches.
                for(int k=0;k<grid.x*grid.y;k++)
                {
                    float3 seed=float3(_Effect.yz,k);
                    float2 slot=float2(fmod(k,grid.x),floor(k/grid.x));
                    float2 jitter=float2(rnd(seed+.21),rnd(seed+.62))-.5;
                    float2 root=(slot+float2(.5,.63)+jitter*_Jitter.xy)/grid-.5;
                    root.y=-root.y;
                    float size=lerp(_Size.x,_Size.y,rnd(seed+1.33));
                    float2 uv=(cell-root)/max(.001,size)+float2(.5,.15);
                    float visible=all(uv>=0)&&all(uv<=1);
                    float frame=min(atlas.x*atlas.y-1,floor(atlas.x*atlas.y*pow(saturate(_Effect.x),lerp(.85,1.15,rnd(seed+2.73)))));
                    float2 tile=float2(fmod(frame,atlas.x),atlas.y-1-floor(frame/atlas.x));
                    float2 inset=.5*_Flames_TexelSize.xy*atlas;
                    float4 flame=tex2Dlod(_Flames,float4((tile+clamp(uv,inset,1-inset))/atlas,0,0))*_Tint;
                    flame.a*=visible*lerp(.65,1,_Effect.w);
                    flame.rgb*=flame.a;
                    sum=flame+sum*(1-flame.a);
                }
                return sum;
            }
            ENDCG
        }
    }
}
