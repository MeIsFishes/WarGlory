Shader "Crown/Effects/ChargeDust"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Playback ("Playback", Vector) = (0,0,1,0)
        _TravelDirection ("Map direction", Vector) = (1,0,0,0)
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

            float4 _Playback, _TravelDirection;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                return output;
            }

            float hash(float n) { return frac(sin(n * 19.19 + 3.7) * 4375.17); }
            fixed4 frag(Varyings input) : SV_Target
            {
                float2 forward = _TravelDirection.xy;
                float2 side = float2(-forward.y, forward.x);
                float2 foot = .5 + forward * .28 - float2(0, .13);
                float4 dust = 0;
                [unroll] for (int i = 0; i < 7; i++)
                {
                    float cycle = _Playback.x * 1.78 + i / 7.0;
                    float age = frac(cycle);
                    // The first footfall lifts a small cluster immediately; older clouds build up along the path.
                    if (age > _Playback.x * 1.78 + .15) continue;
                    float seed = i * 7.0 + floor(cycle);
                    float2 center = foot - forward * (.025 + age * .64)
                        + side * ((hash(seed) - .5) * (.08 + .22 * age))
                        + float2(0, age * (.12 + hash(seed + 5) * .09));
                    float radius = (.050 + .103 * age) * lerp(.84, 1.18, hash(seed + 2));
                    float2 p = (input.uv - center) / radius;
                    p.y *= 1.22;
                    float edge = min(length(p), min(length((p - float2(.48, .18)) * 1.34),
                                                    length((p + float2(.42, -.12)) * 1.26)));
                    edge += .10 * sin(p.x * 3.5 + seed) * cos(p.y * 4.3 - age * 3);
                    float envelope = smoothstep(0, .075, age) * (1 - smoothstep(.46, 1, age)) * _Playback.z;
                    float haze = (1 - smoothstep(.54, 1.27, edge)) * .81;
                    float2 mote = p - float2((hash(seed + 1) - .5) * 2.7, .75 + hash(seed + 3));
                    float alpha = saturate(envelope * (haze + .53 * (1 - smoothstep(.08,.28,length(mote)))));
                    float light = smoothstep(-.65,.64,p.y - .18*p.x + .21*hash(seed));
                    float3 tint = lerp(float3(.48,.36,.25),float3(.95,.85,.64),light);
                    dust += (1 - dust.a) * float4(tint * alpha, alpha);
                }
                // Fine suspended dust joins the separate footfalls at the ground.
                float2 wake = -forward * .63 + float2(0,.17);
                float2 delta = input.uv - foot;
                float along = dot(delta,wake) / dot(wake,wake);
                float spread = .024 + .085 * saturate(along);
                float across = length(delta - along * wake) / spread;
                float drift = .84 + .16 * sin(22 * along - _Playback.x * 6);
                float veil = .31 * drift * (1 - smoothstep(.15,1.4,across))
                    * smoothstep(-.04,.09,along) * (1 - smoothstep(.46,1,along))
                    * saturate((_Playback.x * 1.78 + .12 - along) * 7) * _Playback.z;
                dust += (1 - dust.a) * float4(float3(.82,.72,.54) * veil, veil);
                return dust;
            }
            ENDCG
        }
    }
}
