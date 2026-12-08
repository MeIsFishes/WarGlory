Shader "Crown/CaptureFlag"
{
 Properties
 {
  [PerRendererData] _MainTex ("Sprite",2D)="white"{}
  _PlayerColor ("Player",Color)=(1,1,1,1)
  _Progress ("Bottom to top",Range(0,1))=0
  [PerRendererData] _SettlementPips ("Pip orientation, fill count, width, height",Vector)=(0,0,0,0)
  [HideInInspector] _UseUIAlphaClip ("Alpha Clip",Float)=0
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
  Cull Off Lighting Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;fixed4 color:COLOR;};
   sampler2D _MainTex;fixed4 _PlayerColor;float _Progress;float4 _ClipRect,_SettlementPips;
   v2f vert(appdata v){v2f o;o.local=v.vertex;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   fixed4 drawPips(v2f i)
   {
    bool vertical=_SettlementPips.x<0;
    float2 size=_SettlementPips.zw;
    float2 localPosition=(i.uv-.5)*size;
    float spacing=(vertical?size.y:size.x)/3;
    float axis=vertical?-localPosition.y:localPosition.x;
    float index=clamp(floor(axis/spacing+1.5),0,2);
    if(vertical)localPosition.y+=(index-1)*spacing;else localPosition.x-=(index-1)*spacing;
    float radius=min(spacing,vertical?size.x:size.y)*.44;
    float2 q=abs(localPosition);
    // Prosperity points are top-pointing hexagons. Capture points are circles.
    float outlineDistance=vertical?max(q.x/.8660254,q.y+q.x*.5773503):length(localPosition);
    float edge=max(fwidth(outlineDistance)*.5,.001);
    float outer=1-smoothstep(radius-edge,radius+edge,outlineDistance);
    float inner=1-smoothstep(radius-1.2-edge,radius-1.2+edge,outlineDistance);
    fixed3 color=index<_SettlementPips.y?i.color.rgb:fixed3(.18,.19,.2);
    return fixed4(color*inner,outer);
   }
   fixed4 frag(v2f i):SV_Target
   {
    if(abs(_SettlementPips.x)>.5)return drawPips(i);
    fixed4 c=tex2D(_MainTex,i.uv);
    float hi=max(c.r,max(c.g,c.b));
    float cloth=smoothstep(.04,.12,c.b-c.r)*smoothstep(.01,.06,c.b-c.g);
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
