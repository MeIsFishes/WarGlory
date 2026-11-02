Shader "Crown/ForestComposition"
{
    Properties
    {
        _ForestTex ("Individual trees (4 by 2)",2D)="black" {}
        _FactionTextures ("Faction texture palette",2DArray)="" {}
        _UseFactionTextures ("Blend faction atlas",Float)=1
    }
    SubShader
    {
        Tags {"RenderType"="Transparent"}
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma require 2darray
            #pragma editor_sync_compilation
            #include "UnityCG.cginc"
            sampler2D _ForestTex;
            UNITY_DECLARE_TEX2DARRAY(_FactionTextures);
            float4 _FactionLayers[8];
            float _FactionTextureEdge;
            float _UseFactionTextures;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 weights:COLOR;};
            struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 weights:COLOR;};
            v2f vert(appdata i){v2f o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.weights=i.weights;return o;}
            float4 frag(v2f i):SV_Target
            {
                float4 normal=tex2D(_ForestTex,i.uv);normal.rgb*=normal.a;float4 result=normal;
                if(_UseFactionTextures<.5)return normal;
                float2 dx=ddx(i.uv)*_FactionTextureEdge,dy=ddy(i.uv)*_FactionTextureEdge;
                float lod=max(0,.5*log2(max(.0001,max(dot(dx,dx),dot(dy,dy)))));
                [unroll]for(int faction=0;faction<3;faction++)
                    if(_FactionLayers[2][faction]>=0 && i.weights[faction]>.0001)
                    {
                        float4 tree=UNITY_SAMPLE_TEX2DARRAY_LOD(_FactionTextures,float3(i.uv,_FactionLayers[2][faction]),lod);tree.rgb*=tree.a;
                        result+=(tree-normal)*i.weights[faction];
                    }
                return result;
            }
            ENDCG
        }
    }
}
