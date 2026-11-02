Shader "Crown/UI Turn Portrait Sweep"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _NoiseTex ("Reveal Noise", 2D) = "gray" {}
        _NoiseScale ("Noise Tile Size", Float) = 320
        _BorderInnerScale ("Border Inner Height Ratio (0 = Filled)", Range(0,1)) = 0
        _BorderUvCenter ("Border UV Center Y", Float) = 0.5
        _PortraitMaskEnabled ("Use Portrait Interior Clip", Float) = 0
        _PortraitMaskTex ("Portrait Brush Mask", 2D) = "white" {}
        _PortraitMaskUV ("Portrait Mask UV Rect", Vector) = (0,0,1,1)
        _PortraitMaskRect ("Portrait Mask Local Rect", Vector) = (-1120,-132,2240,264)
        _PortraitMaskInset ("Portrait Clip Safety Inset", Float) = 2
        _SweepPosition ("Sweep Position", Float) = -700
        _SweepWidth ("Sweep Half Width", Float) = 92
        _SweepStrength ("Sweep Strength", Range(0,1)) = 0.85
        _SweepColor ("Sweep Color", Color) = (1,0.96,0.8,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "Crown_TurnSweep.cginc"
            struct appdata {float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;float2 sweepPosition:TEXCOORD2;float2 portraitMaskPosition:TEXCOORD3;};
            sampler2D _MainTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;
            float _BorderInnerScale,_BorderUvCenter;
            sampler2D _PortraitMaskTex;
            float _PortraitMaskEnabled,_PortraitMaskInset;
            float4 _PortraitMaskUV,_PortraitMaskRect;
            float4x4 _WorldToPortraitMask;
            v2f vert(appdata v)
            {
                v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;
                o.color=v.color*_Color;o.sweepPosition=CrownSweepPosition(v.vertex);
                o.portraitMaskPosition=mul(_WorldToPortraitMask,mul(unity_ObjectToWorld,v.vertex)).xy;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=(tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;
                // The foreground border cuts out the inner brush silhouette;
                // moving a filled brush forward would obscure the identity.
                if(_BorderInnerScale>0)
                {
                    float2 innerUv=float2(i.uv.x,(i.uv.y-_BorderUvCenter)/_BorderInnerScale+_BorderUvCenter);
                    half innerAlpha=tex2D(_MainTex,innerUv).a;
                    c.a*=1-smoothstep(.001,.25,innerAlpha);
                }
                if(_PortraitMaskEnabled>0)
                {
                    float2 p=(i.portraitMaskPosition-_PortraitMaskRect.xy)/max(_PortraitMaskRect.zw,1);
                    float2 maskUv=_PortraitMaskUV.xy+p*_PortraitMaskUV.zw;
                    float2 inset=_PortraitMaskInset*_PortraitMaskUV.zw/max(_PortraitMaskRect.zw,1);
                    // Native stencil accepts faint, isolated brush fragments. Keep the
                    // portrait inside the solid interior, with a soft inset for filtering.
                    half a=tex2D(_PortraitMaskTex,maskUv).a;
                    a=min(a,tex2D(_PortraitMaskTex,maskUv+float2(inset.x,0)).a);
                    a=min(a,tex2D(_PortraitMaskTex,maskUv-float2(inset.x,0)).a);
                    a=min(a,tex2D(_PortraitMaskTex,maskUv+float2(0,inset.y)).a);
                    a=min(a,tex2D(_PortraitMaskTex,maskUv-float2(0,inset.y)).a);
                    half inside=step(0,p.x)*step(p.x,1)*step(0,p.y)*step(p.y,1);
                    c.a*=smoothstep(.55,.8,a)*inside;
                }
                // Black vertex tint keeps an unset portrait from lighting up.
                c.rgb=saturate(c.rgb+_SweepColor.rgb*CrownSweep(i.sweepPosition)*i.color.r*.65);
                c.a*=CrownReveal(i.sweepPosition,i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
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
