Shader "Crown/Effects/MusaStaffTrail"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Playback ("Playback", Vector) = (0,0,1,0)
        _Impact ("Action phase", Range(0,1)) = 0
        _Sweep ("Downward sweep", Float) = 0
        _Ivory ("Wind edge", Color) = (1,0.95,0.79,1)
        _Sand ("Sand rim", Color) = (1,0.65,0.23,1)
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

            float4 _Playback, _Ivory, _Sand;
            float _Sweep, _Impact;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // Derivative filtering keeps a hairline visible at the smaller board zooms.
            float stroke(float distance, float radius)
            {
                float pixel = max(fwidth(distance), 0.0001);
                return saturate((radius - abs(distance)) / pixel + 0.5) * saturate(2 * radius / pixel);
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float phase = saturate(_Impact);
                float reveal = 1 - pow(1 - saturate(phase * 2.8), 3);
                float fade = 1 - smoothstep(0.36, 1, phase);
                float u, d, width;
                if (_Sweep > 0.5)
                {
                    // From above the muzzle down to the staff butt at (.68,.09).
                    float t = saturate((i.uv.y - 0.09) / 0.81);
                    float x = 0.68 + t * (0.90 - t * (0.24 + 1.22 * t));
                    u = (0.90 - i.uv.y) / 0.81;
                    d = i.uv.x - x;
                    width = 0.014 * (0.48 + 0.52 * t);
                }
                else
                {
                    // A short, pointed pressure streak along the shaft.
                    u = (i.uv.x - 0.125) / 0.75;
                    d = i.uv.y - 0.5;
                    width = 0.105 * (1 - saturate(u));
                }

                float head = smoothstep(-0.02, 0.15, reveal - u);
                float tail = smoothstep(0, lerp(0.04, 0.17, _Sweep), u - 0.78 * smoothstep(0.42, 1, phase));
                float envelope = head * tail * (1 - smoothstep(0.91, 1, u));
                width *= sqrt(envelope);
                float core = stroke(d, width);
                float rim = stroke(d, width * 2.7) * 0.27;
                float wisp = stroke(d + lerp(0.14, 0.035, _Sweep) * (1 - saturate(u)), width * 0.48)
                           * smoothstep(0.22, 0.50, u) * (1 - smoothstep(0.53, 0.78, u));
                float alpha = saturate(core + rim + 0.6 * wisp) * fade * _Playback.z * envelope;
                return float4(lerp(_Sand.rgb, _Ivory.rgb, core) * alpha, alpha);
            }
            ENDCG
        }
    }
}
