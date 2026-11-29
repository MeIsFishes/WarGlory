Shader "Crown/HeroHalo"
{
    Properties
    {
        _CrownUvRect ("Sprite UV rectangle", Vector) = (0,0,1,1)
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Aura,0,Ring,1)] _Layer ("Effect layer", Float) = 0
        _FootEllipse ("Foot ellipse: center and radii in UV", Vector) = (.5,.17,.3692308,.1418149)
        _WhiteLightGain ("White light intensity", Range(0,2)) = 1.1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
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
            #include "UnityCG.cginc"
            float4 _CrownUvRect;
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            float4 _ClipRect;
            float4 _FootEllipse;
            float _Layer, _WhiteLightGain;
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xy;
                o.uv=v.uv*_CrownUvRect.zw+_CrownUvRect.xy;o.color=v.color*_Color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 color=i.color;
                float2 ellipse=(i.uv-_FootEllipse.xy)/_FootEllipse.zw;
                if(_Layer>.5)
                {
                    float radius=length(ellipse);
                    float distance=abs(radius-1)/max(fwidth(radius),.00001);
                    color.rgb=lerp(color.rgb,float3(1,1,.95),.75);
                    color.a*=saturate(1.4-distance)*.95;
                }
                else
                {
                    // Fit only the lower footprint to the ring; retain upward expansion.
                    float vertical=i.uv.y-_FootEllipse.y;
                    float height=saturate(vertical/max(1-_FootEllipse.y,.001));
                    float width=_FootEllipse.z+.08*height;
                    float horizontal=abs(i.uv.x-_FootEllipse.x)/width;
                    float boundary=vertical<0?length(ellipse):horizontal;
                    float edgeWidth=max(fwidth(boundary),.00001);
                    float contact=1-smoothstep(1-edgeWidth*.5,1+edgeWidth*.5,boundary);
                    float glow=exp(-.8*horizontal*horizontal)*exp(-3.5*height)*(1-height);
                    color.a*=glow*contact*.85;
                }
                color.a=saturate(color.a*_WhiteLightGain);
                #ifdef UNITY_UI_CLIP_RECT
                color.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a-.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
