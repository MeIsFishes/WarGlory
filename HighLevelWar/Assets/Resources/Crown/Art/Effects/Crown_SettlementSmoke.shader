Shader "Crown/Effects/SettlementSmoke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite texture", 2D) = "white" {}
        _Timing ("Elapsed and emission end", Vector) = (0,2.4,0,0)
        _Bounds ("Smoke rectangle in tiles", Vector) = (0,0,1,1)
        _PointCount ("Smoke point count", Float) = 0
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

            float4 _Timing, _Bounds;
            float _PointCount;
            float4 _Points[32];

            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(appdata_base vertex)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex.vertex);
                output.uv = vertex.texcoord.xy;
                return output;
            }

            float SmokeNoise(float2 p)
            {
                return .5 + .25 * sin(dot(p, float2(2.37, 1.17)) + .74 * sin(dot(p, float2(-1.19, 2.31))))
                          + .17 * sin(dot(p, float2(-1.78, 2.53))) + .08 * sin(dot(p, float2(4.16, -2.12)));
            }

            float4 frag(Varyings input) : SV_Target
            {
                float time = _Timing.x;
                float2 localPosition = _Bounds.xy + input.uv * _Bounds.zw;
                float2 flow = float2(localPosition.x, -localPosition.y) / .32 + float2(-time * .53, time * 1.22);
                float2 curl = float2(SmokeNoise(flow), -SmokeNoise(flow + 6.2)) + float2(-.5,.5);
                float2 warped = localPosition + .18 * curl;
                float smokeAlpha = 0;
                float field = 1.2;
                [loop] for (int i = 0; i < (int)_PointCount; i++)
                {
                    float4 block = _Points[i];
                    if (any(abs(warped - block.xy) > 1.6)) continue;
                    float period = .65 + .18 * block.w;
                    float delay = .44 * block.w;
                    float newest = floor((min(time, _Timing.y - .001) - delay) / period);
                    [unroll] for (int wave = 0; wave < 2; wave++)
                    {
                        float generation = newest - wave;
                        float age = time - (delay + generation * period);
                        float seed = frac(block.w + generation * .38);
                        float life = .82 + .24 * seed;
                        if (generation < 0 || age < 0 || age >= life) continue;
                        float progress = age / life;
                        float direction = 6.283185 * seed;
                        float2 drift = float2(cos(direction) * .23, .33 - sin(direction) * .11) * progress;
                        float radius = block.z * lerp(.19, 1.10, smoothstep(0, .54, progress));
                        float edge = length((warped - block.xy - drift) * float2(.91, 1.12)) - radius;
                        float envelope = smoothstep(0, .22, progress) * (1 - smoothstep(.38, 1, progress));
                        float puff = (1 - smoothstep(-.08, .11, edge)) * envelope * .82;
                        smokeAlpha += puff * (1 - smokeAlpha);
                        field = min(field, edge);
                    }
                }
                if (smokeAlpha <= 0) return 0;
                float grain = .66 * SmokeNoise(flow * .81 + curl) + .24 * SmokeNoise(flow * 1.76) + .10 * SmokeNoise(flow * 3.8);
                float edge = field + .11 * (grain - .5);
                float overhead = grain * .64 + SmokeNoise(flow * .48 + float2(3.4, 2.1)) * .36;
                float rim = lerp(saturate(.16 + overhead * .91 - edge * .27), overhead, smokeAlpha * .68);
                float3 smoke = lerp(float3(.44,.50,.52), float3(.94,.87,.75), rim);
                return float4(smoke * smokeAlpha, smokeAlpha);
            }
            ENDCG
        }
    }
}
