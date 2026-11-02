Shader "Hidden/Crown/BallistaAuthoring"
{
    Properties
    {
        _MainTex ("Painted material", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Grain ("Texture contrast", Range(0,1)) = 0
        _Outline ("Contour width", Float) = 0.009
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Front
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Outline;
            struct v2f { float4 pos:SV_POSITION; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
                world+=UnityObjectToWorldNormal(v.normal)*_Outline;
                o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
                return o;
            }
            fixed4 frag(v2f i):SV_Target { return fixed4(.075,.058,.043,1); }
            ENDCG
        }
        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Grain;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float3 n=normalize(i.normal);
                float light=dot(n,normalize(float3(-.45,.85,-.60)));
                float shade=.48+.35*smoothstep(-.35,.75,light)+.18*smoothstep(.75,1,light);
                float grain=dot(tex2D(_MainTex,i.uv).rgb,float3(.3,.59,.11));
                float variation=lerp(1,.78+grain*.60,_Grain);
                float3 col=_Color.rgb*shade*variation;
                // Gentle warm upper-face light, cool low planes; no screen noise or moving pattern.
                col+=float3(.05,.032,.014)*saturate(n.y);
                return fixed4(col,1);
            }
            ENDCG
        }
    }
}
