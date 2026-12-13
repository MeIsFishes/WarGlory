Shader "Crown/SettlementFoundationShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _CrownRawTex ("Baked settlement shadow", 2D) = "black" {}
        _CrownUseRawTex ("Use baked shadow", Float) = 0
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off ZTest Always
        ColorMask R
        Blend One One
        BlendOp Max
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_CrownRawTex;
            float _CrownUseRawTex;
            half4 _Color;
            struct AppData { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Interpolators { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; half opacity:TEXCOORD1; };

            Interpolators Vert(AppData v)
            {
                Interpolators o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.opacity=v.color.a*_Color.a;
                return o;
            }

            fixed4 Frag(Interpolators i):SV_Target
            {
                float coverage=_CrownUseRawTex>.5?tex2D(_CrownRawTex,i.uv).r:tex2D(_MainTex,i.uv).a;
                return fixed4(saturate(i.opacity*coverage),0,0,0);
            }
            ENDCG
        }
    }
}
