Shader "Crown/ForestComposition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Warmup carrier",2D)="white" {}
        _ForestTemplateTex ("Whole-cell forest atlas",2D)="black" {}
        _OutlinePixels ("Black silhouette outline (atlas pixels)",Float)=0
        _SpriteUv ("Use sprite UV rectangle",Float)=0
        _CrownUvRect ("Sprite UV rectangle",Vector)=(0,0,1,1)
        _StencilWriteMask ("World unit coverage mask",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Stencil { Ref 0 Comp Always Pass Replace WriteMask [_StencilWriteMask] }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma editor_sync_compilation
            #include "UnityCG.cginc"
            sampler2D _ForestTemplateTex;
            float4 _ForestTemplateTex_TexelSize;
            float _OutlinePixels;
            float _SpriteUv;
            float4 _CrownUvRect;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 bounds:TEXCOORD1;float4 color:COLOR;};
            struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 bounds:TEXCOORD1;float4 tint:TEXCOORD2;};
            v2f vert(appdata i)
            {
                v2f o;o.vertex=UnityObjectToClipPos(i.vertex);
                o.uv=_SpriteUv>0.5?_CrownUvRect.xy+i.uv*_CrownUvRect.zw:i.uv;
                o.bounds=_SpriteUv>0.5?float4(_CrownUvRect.xy,_CrownUvRect.xy+_CrownUvRect.zw):i.bounds;
                o.tint=_SpriteUv>0.5?i.color:1;
                return o;
            }
            float alphaAt(float2 uv,float4 bounds,float2 dx,float2 dy)
            {
                if(any(uv<bounds.xy) || any(uv>bounds.zw))return 0;
                return tex2Dgrad(_ForestTemplateTex,uv,dx,dy).a;
            }
            float4 frag(v2f i):SV_Target
            {
                float4 grove=tex2D(_ForestTemplateTex,i.uv);
                grove.rgb*=grove.a;
                if(_OutlinePixels>0)
                {
                    float2 radius=_ForestTemplateTex_TexelSize.xy*_OutlinePixels;
                    float2 dx=ddx(i.uv),dy=ddy(i.uv);float outline=grove.a;
                    [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++)
                        if(x!=0 || y!=0)outline=max(outline,alphaAt(i.uv+float2(x,y)*radius,i.bounds,dx,dy));
                    // Premultiplied black sits behind the original painted silhouette.
                    grove.a=max(grove.a,outline);
                }
                grove.rgb*=i.tint.rgb;
                grove*=i.tint.a;
                if(_SpriteUv>0.5)clip(grove.a-.001);
                return grove;
            }
            ENDCG
        }
    }
}
