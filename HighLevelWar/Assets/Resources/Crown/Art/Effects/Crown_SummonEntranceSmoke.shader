Shader "Crown/Effects/SummonEntranceSmoke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite texture", 2D) = "white" {}
        [PerRendererData] _Playback ("Seconds and opacity", Vector) = (0,0,1,0)
        [PerRendererData] _Impact ("Normalized playback", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Playback;
            float _Impact;
            static const float Ground = -.72;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy * 2 - 1;
                return output;
            }

            float Hash(float2 position)
            {
                return frac(sin(dot(position, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 position)
            {
                float2 cell=floor(position), blend=frac(position);
                blend=blend*blend*(3-2*blend);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),blend.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+1),blend.x),blend.y);
            }

            float4 Puff(float2 uv, float x, float2 travel, float2 shape, float delay, float lifetime, float seed)
            {
                float age=saturate((_Impact-delay)/lifetime);
                float life=smoothstep(0,.17,age)*(1-smoothstep(.40,1,age));
                float2 origin=float2(x,Ground + shape.y*.48);
                float2 center=origin+travel*(1-pow(1-age,1.6));
                float2 p=(uv-center)/(shape*lerp(.53,1,smoothstep(0,.68,age)));
                float2 q=2.4*p+float2(seed,-age*1.25);
                float grain=.61*Noise(q)+.26*Noise(q*2.13)+.13*Noise(q*4.18);
                float cloud=smoothstep(-.16,.35,1-length(p)+(grain-.52)*.72);
                float alpha=cloud*lerp(.74,.97,grain)*life;
                float3 color=lerp(float3(.30,.35,.37),float3(.68,.72,.71),
                    smoothstep(.16,.82,grain+.10*p.y));
                return float4(color*alpha,alpha);
            }

            float4 Over(float4 front, float4 back)
            {
                return front + back*(1-front.a);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv=input.uv;
                float4 smoke=Puff(uv,-.35,float2(-.22,.56),float2(.34,.39),0,.82,1.5);
                smoke=Over(Puff(uv,.32,float2(.22,.60),float2(.35,.40),.02,.81,7.1),smoke);
                smoke=Over(Puff(uv,-.03,float2(-.20,.81),float2(.37,.38),.09,.88,12.7),smoke);
                smoke=Over(Puff(uv,.20,float2(.29,.76),float2(.35,.37),.16,.82,19.3),smoke);
                smoke=Over(Puff(uv,-.12,float2(.11,.40),float2(.39,.31),.11,.70,25.4),smoke);
                smoke=Over(Puff(uv,.10,float2(-.09,.58),float2(.28,.32),.22,.78,31.8),smoke);
                return smoke*smoothstep(Ground,Ground+.06,uv.y)*saturate(_Playback.z);
            }
            ENDCG
        }
    }
}
