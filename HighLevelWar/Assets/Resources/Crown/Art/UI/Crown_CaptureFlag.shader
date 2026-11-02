Shader "Crown/CaptureFlag"
{
 Properties
 {
  [PerRendererData] _MainTex ("Sprite",2D)="white"{}
  _PlayerColor ("Player",Color)=(1,1,1,1)
  _Progress ("Bottom to top",Range(0,1))=0
  _GoblinCloth ("Goblin cloth pigment",Float)=0
  _StencilComp ("Stencil Comparison",Float)=8
  _Stencil ("Stencil ID",Float)=0
  _StencilOp ("Stencil Operation",Float)=0
  _StencilWriteMask ("Stencil Write Mask",Float)=255
  _StencilReadMask ("Stencil Read Mask",Float)=255
  _ColorMask ("Color Mask",Float)=15
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
  Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;fixed4 color:COLOR;};
   sampler2D _MainTex;fixed4 _PlayerColor;float _Progress,_GoblinCloth;float4 _ClipRect;
   v2f vert(appdata v){v2f o;o.local=v.vertex;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   fixed4 frag(v2f i):SV_Target
   {
    fixed4 c=tex2D(_MainTex,i.uv);
    float hi=max(c.r,max(c.g,c.b)),lo=min(c.r,min(c.g,c.b));
    float cloth=smoothstep(.04,.12,c.b-c.r)*smoothstep(.01,.06,c.b-c.g);
    float pigmentScale=max(hi,.03);
    float goblin=smoothstep(-.04,.015,(c.g-max(c.r,c.b))/pigmentScale)*smoothstep(.12,.32,(min(c.r,c.g)-c.b)/pigmentScale);
    cloth=lerp(cloth,goblin,_GoblinCloth);
    float fill=step(i.uv.y,lerp(.245,.89,_Progress))*step(.001,_Progress);
    float light=saturate(hi*1.15);
    fixed3 fabric=lerp(light.xxx,light*_PlayerColor.rgb,fill);
    c.rgb=lerp(c.rgb,fabric,cloth);
    c*=i.color;
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
