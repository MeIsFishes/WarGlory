Shader "Crown/WorldUi"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white"{}
        _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _HudRelation ("HUD Relation",Float)=0
        [PerRendererData] _CrownHintKind ("Battle hint shape",Float)=0
        _StencilComp ("Stencil Comparison",Float)=8
        _Stencil ("Stencil ID",Float)=0
        _StencilOp ("Stencil Operation",Float)=0
        _StencilWriteMask ("Stencil Write Mask",Float)=255
        _StencilReadMask ("Stencil Read Mask",Float)=255
        _ColorMask ("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #pragma multi_compile_local _ CROWN_HUD_RELATION
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;
            half _HudRelation;
            float _CrownHintKind;
            float4 _CrownHintGeometry,_CrownHintDirections;
            half4 _CrownHintOutline,_CrownHintHighlight,_CrownHintFill;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
            struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;fixed4 color:COLOR;};
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xy;o.uv=v.uv;o.color=v.color*_Color;return o;}
            float strip(float2 p,float2 direction,float start,float end,float width)
            {
                float along=dot(p,direction);
                float across=dot(p,float2(-direction.y,direction.x));
                return step(start,along)*step(along,end)*step(abs(across),width)*step(.5,dot(direction,direction));
            }
            float head(float x,float y,float start,float tip,float width)
            {
                return step(start,x)*step(x,tip)*step(abs(y),width*saturate((tip-x)/max(tip-start,.001)));
            }
            float pathMask(float2 p,float layer)
            {
                float width=(_CrownHintGeometry.z+3-layer*1.5)*.5;
                float2 incoming=_CrownHintDirections.xy,outgoing=_CrownHintDirections.zw;
                if(_CrownHintKind>2.5)
                {
                    float length=_CrownHintGeometry.x;
                    float x=p.x+length*.5;
                    float tip=min(10-layer,length*.3);
                    return max(step(0,x)*step(x,length-tip)*step(abs(p.y),width),
                        head(x,p.y,length-tip*1.5,length,tip*.7));
                }
                if(_CrownHintKind>1.5)
                {
                    float along=-dot(p,incoming),side=dot(p,float2(-incoming.y,incoming.x));
                    return max(strip(p,incoming,6,24.5,width),head(along,side,-8,14-layer*1.5,16-layer*1.5));
                }
                if(dot(incoming,incoming)>.5 && dot(outgoing,outgoing)>.5 && abs(dot(incoming,outgoing))<.1)
                {
                    float2 radial=p-(incoming+outgoing)*16;
                    float arc=step(0,-dot(radial,incoming))*step(0,-dot(radial,outgoing))*step(abs(length(radial)-16),width);
                    return max(arc,max(strip(p,incoming,16,24.5,width),strip(p,outgoing,16,24.5,width)));
                }
                float center=step(max(abs(p.x),abs(p.y)),width);
                return max(center,max(strip(p,incoming,0,24.5,width),strip(p,outgoing,0,24.5,width)));
            }
            half4 overHint(half4 bottom,half4 top,half coverage)
            {
                top.a*=coverage;
                return half4(top.rgb*top.a,top.a)+bottom*(1-top.a);
            }
            half4 drawHint(v2f i)
            {
                if(_CrownHintKind<3.5)
                {
                    float2 p=(i.uv-.5)*_CrownHintGeometry.xy;
                    half4 c=overHint(0,_CrownHintOutline,pathMask(p,0));
                    c=overHint(c,_CrownHintHighlight,pathMask(p,1));
                    c=overHint(c,_CrownHintFill,pathMask(p,2));
                    return half4(c.rgb/max(c.a,.001),c.a);
                }
                float2 p=(i.uv-.5)*2;
                float2 q=abs(p);
                float alpha;
                if(_CrownHintKind<4.5)
                    alpha=step(min(q.x,q.y),.13)*step(max(q.x,q.y),.77);
                else if(_CrownHintKind<5.5)
                    alpha=step(abs(q.x+q.y-.78),.105);
                else if(_CrownHintKind<6.5)
                    alpha=max(step(abs(p.x-p.y),.17)*step(max(q.x,q.y),.67),
                        step(0,min(p.x,p.y)+.03)*step(abs(max(p.x,p.y)-.67),.12));
                else
                    alpha=step(abs(q.x-q.y),.14)*step(max(q.x,q.y),.72);
                return half4(i.color.rgb,i.color.a*alpha);
            }
            fixed4 frag(v2f i):SV_Target
            {
                if(_CrownHintKind>.5)return drawHint(i);
                fixed4 c=tex2D(_MainTex,i.uv)+_TextureSampleAdd;
                #ifdef CROWN_HUD_RELATION
                // Recolor the blue surface while preserving the brass trim and alpha.
                half3 rgb=c.rgb;
                half blue=saturate((rgb.b-max(rgb.r,rgb.g))*(255.0/28.0));
                half3 tint=_HudRelation<1.5 ?
                    half3(rgb.r*.88+rgb.g*.10,rgb.b*.76+rgb.g*.13,rgb.g*.92) :
                    half3(rgb.b*.95,rgb.g*.52,rgb.g*.58+rgb.r*.12);
                c.rgb=lerp(rgb,tint,blue);
                #endif
                c*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
