Shader "Crown/Effects/Mythic Roar Refraction" {
 Properties { [PerRendererData] _MainTex("Carrier",2D)="white"{} }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
  Cull Off ZWrite Off ZTest Always
  GrabPass { }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _GrabTexture;
   float4 _Effect; // seconds since roar frame, facing sign
   struct Varying {float4 pos:SV_POSITION;float4 grab:TEXCOORD0;float2 uv:TEXCOORD1;};
   Varying vert(appdata_base v){Varying o;o.pos=UnityObjectToClipPos(v.vertex);o.grab=ComputeGrabScreenPos(o.pos);o.uv=v.texcoord.xy;return o;}
   float4 frag(Varying i):SV_Target {
    float2 scene=i.grab.xy/i.grab.w;
    float2 p=(i.uv-.5)*512;
    float radius=length(p),age=_Effect.x;
    float2 dir=p/max(radius,1);
    float cone=smoothstep(-.65,.46,dot(dir,normalize(float2(.68*_Effect.y,.73))));
    float strength=cone*smoothstep(0,.07,age)*(1-smoothstep(1.35,1.63,age))*(1-smoothstep(179,236,radius))*smoothstep(3,17,radius);
    float wave=0,crest=0,trough=0;
    [unroll] for(int j=0;j<4;j++){
     float since=age-j*.26;
     if(since>=0){
      float d=radius-since*238;
      wave+=sin(d*.083)*exp(-d*d/640);
      crest+=exp(-d*d/24);
      trough+=exp(-(d+8)*(d+8)/54);
     }
    }
    // Convert offsets in the sprite's UV to the camera grab texture, including zoom and Y flip.
    float2 screenPerU=ddx(scene)/max(abs(ddx(i.uv.x)),.000001)*sign(ddx(i.uv.x));
    float2 screenPerV=ddy(scene)/max(abs(ddy(i.uv.y)),.000001)*sign(ddy(i.uv.y));
    clip(strength-.0001);
    float2 sampleUv=scene-(dir.x*screenPerU+dir.y*screenPerV)*(wave*34*strength/512);
    float4 color=tex2D(_GrabTexture,saturate(sampleUv));
    color.rgb*=1-.18*trough*strength;
    color.rgb=lerp(color.rgb,float3(.83,.97,1),saturate(crest*.29*strength));
    return color;
   }
   ENDCG
  }
 }
}
