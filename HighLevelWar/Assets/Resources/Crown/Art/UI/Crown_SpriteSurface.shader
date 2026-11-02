Shader "Crown/SpriteSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture",2D)="white" {}
        [PerRendererData] _CrownRawTex ("Raw GPU texture",2D)="white" {}
        _CrownUseRawTex ("Use raw GPU texture",Float)=0
        _Color ("Tint",Color)=(1,1,1,1)
        _CrownUvRect ("Texture rectangle",Vector)=(0,0,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_CrownRawTex;float _CrownUseRawTex;float4 _CrownUvRect;fixed4 _Color;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
            struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv*_CrownUvRect.zw+_CrownUvRect.xy;o.color=v.color*_Color;return o;}
            fixed4 frag(v2f i):SV_Target{return (_CrownUseRawTex>.5?tex2D(_CrownRawTex,i.uv):tex2D(_MainTex,i.uv))*i.color;}
            ENDCG
        }
    }
}
