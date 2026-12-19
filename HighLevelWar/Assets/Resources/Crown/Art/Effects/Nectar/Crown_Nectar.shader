Shader "Crown/Effects/Nectar"
{
    Properties
    {
        [PerRendererData] _Effect ("Layer, time, fall", Vector) = (0,0,0,0)
        [PerRendererData] _SpellScale ("Source and plane sizes", Vector) = (1,1,40,13.2)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _Effect, _SpellScale;

            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                return o;
            }

            float4 Layer(float3 color, float opacity)
            {
                return float4(color * opacity, opacity);
            }

            float4 Over(float4 under, float4 over)
            {
                return over + under * (1.0 - over.a);
            }

            float4 Drop(float2 p, float formation, float fall)
            {
                float2 q = (p - float2(0.0, -0.12)) / float2(1.0 - 0.12 * fall, 1.0 + 0.17 * fall);
                float2 core = float2(q.x, q.y * 0.80);
                float width = lerp(0.58, 0.05, smoothstep(-0.18, 0.59, q.y));
                float edge = length(float2(core.x / width, core.y * 2.14));
                float aa = max(0.04, fwidth(edge));
                float body = 1.0 - smoothstep(0.90 - aa, 0.90 + aa, edge);
                float rim = smoothstep(0.63, 0.94, edge) * body;
                float gleam = exp(-dot((q - float2(-0.17, 0.11)) * float2(9.0, 5.0), (q - float2(-0.17, 0.11)) * float2(9.0, 5.0)));
                float aura = exp(-dot(q * float2(2.4, 2.0), q * float2(2.4, 2.0))) * (1.0 - body);
                float3 tint = lerp(float3(0.19, 0.64, 0.70), float3(0.86, 1.0, 0.98), saturate(rim * 0.73 + gleam * 0.82));
                return Over(Layer(float3(0.49, 0.95, 0.91), aura * 0.31),
                    Layer(tint, body * lerp(0.76, 0.97, formation)));
            }

            float4 Ground(float2 p, float age, bool front)
            {
                float radius = length(p);
                float aa = max(0.006, fwidth(radius) * 0.66);
                float4 effect = 0;
                if (!front)
                {
                    float expansion = 1.0 - pow(1.0 - saturate(age / 1.02), 2.0);
                    float soak = 1.0 - smoothstep(0.48, 1.63, age);
                    float wet = 1.0 - smoothstep(0.06, 0.08 + 0.61 * expansion, radius);
                    effect = Layer(float3(0.25, 0.19, 0.14), wet * soak * 0.46);
                }
                if (front == (p.y <= 0))
                {
                    [unroll] for (int i = 0; i < 3; i++)
                    {
                        float progress = (age - i * 0.13) / (0.97 - i * 0.08);
                        float phase = saturate(progress);
                        float offset = 0.075 + (0.82 - i * 0.085) * (1.0 - (1.0 - phase) * (1.0 - phase));
                        float fade = saturate(progress / 0.045) * pow(1.0 - phase, 1.25) * (1.0 - i * 0.19);
                        float thickness = lerp(0.025, 0.009, phase);
                        float crest = 1.0 - smoothstep(thickness, thickness + aa, abs(radius - offset));
                        float shine = saturate(0.82 - p.x / max(0.08, radius) * 0.28);
                        effect = Over(effect, Layer(lerp(float3(0.21, 0.54, 0.54), float3(0.82, 1.0, 0.95), shine),
                            crest * fade * (front ? 0.82 : 0.56)));
                    }
                }
                float beadAA = max(0.006, fwidth(p.x) * _SpellScale.z / 40.0 * 0.66);
                if (front && age < 0.32)
                {
                    float progress = age / 0.32;
                    float lift = sin(progress * 3.141593);
                    [unroll] for (int n = 0; n < 5; n++)
                    {
                        float angle = n * 1.256637 + 0.25;
                        float2 center = float2(cos(angle), sin(angle)) * (0.07 + progress * 0.28);
                        center.y += lift * lerp(0.22, 0.55, frac(n * 0.37));
                        float2 away = (p - center) * (_SpellScale.zw / 40.0) * float2(1.0, 0.65);
                        float bead = 1.0 - smoothstep(0.010, 0.022 + beadAA, length(away));
                        effect = Over(effect, Layer(float3(0.74, 1.0, 0.94), bead * (1.0 - progress) * 0.86));
                    }
                }
                return effect;
            }

            float4 frag(Varying i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                if (_Effect.x < 0.5) return Drop(p, _Effect.y, _Effect.z);
                return Ground(p, _Effect.y, _Effect.x > 1.5);
            }
            ENDCG
        }
    }
}
