Shader "Crown/WorldUi"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white"{}
        _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _HudRelation ("HUD Relation",Float)=0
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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #pragma multi_compile_local _ CROWN_HUD_RELATION
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;
            half _HudRelation;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
            struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;fixed4 color:COLOR;};
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xy;o.uv=v.uv;o.color=v.color*_Color;return o;}
            fixed4 frag(v2f i):SV_Target
            {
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
