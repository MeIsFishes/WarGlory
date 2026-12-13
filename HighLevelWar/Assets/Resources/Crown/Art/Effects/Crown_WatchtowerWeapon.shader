Shader "Crown/Effects/WatchtowerWeapon"
{
    Properties
    {
        [PerRendererData] _Playback ("Age, progress, opacity, seed", Vector) = (0,0,1,0)
        [Enum(Musket muzzle,0,Greek fire muzzle,1,Greek fire projectile,2)] _Mode ("Effect", Float) = 0
        _MuzzleAngle ("Fixed barrel direction (degrees)", Float) = -25
        _Aspect ("Surface width to height", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _Playback;
            float _Mode, _MuzzleAngle, _Aspect;

            Varyings vert(Input v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031, .1137, .1379));
                h += dot(h, h.yzx + 19.19);
                return frac((h.x + h.y) * h.z);
            }

            float noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(cell), hash(cell + float2(1,0)), f.x),
                            lerp(hash(cell + float2(0,1)), hash(cell + 1), f.x), f.y);
            }

            float4 layer(float3 color, float coverage)
            {
                coverage = saturate(coverage);
                return float4(color * coverage, coverage);
            }

            float4 over(float4 front, float4 back)
            {
                return front + back * (1 - front.a);
            }

            float softLobe(float2 p, float2 center, float2 radius, float time)
            {
                float2 q = (p - center) / radius;
                float grain = noise(q * 3.1 + float2(time * 2, -time * 3));
                return 1 - smoothstep(.43, 1, length(q) + (grain - .5) * .26);
            }

            float4 muzzle(float2 p, float2 world, float2 direction, float t, bool flame)
            {
                float lengthening = 1 - exp(-9 * t);
                float shotLife = 1 - smoothstep(flame ? .09 : .022, flame ? .43 : .17, t);
                float reach = flame ? .48 : .32;
                float grain = noise(p * 27 - float2(t * 23, t * 3));
                float spread = lerp(.050, flame ? .155 : .095, saturate(p.x / reach));
                float taper = saturate(1 - p.x / reach);
                float root = smoothstep(-.018,.035,p.x);
                float tongue = (1 - smoothstep(spread * .25,spread,abs(p.y + (grain - .5) * .08)))
                    * (1 - smoothstep(reach * .18,reach * (.56 + .44 * lengthening),p.x)) * root * shotLife;
                float3 fire = lerp(float3(.95,.19,.025),float3(1,.91,.59),saturate(taper * .8 + grain * .25));

                // Hot gases move along the fixed barrel, then rise in map space.
                float drift = 1 - exp(-3.6 * t);
                float2 cloudCenter = direction * (.04 + drift * .19) + float2(0, .014 + drift * .21);
                float smoke = softLobe(world,cloudCenter,
                    float2(.085 + drift * .17, .075 + drift * .125),t);
                smoke *= smoothstep(.025,.12,t) * (1 - smoothstep(.36,.76,t)) * root;
                float3 ash = lerp(float3(.32,.30,.28),float3(.74,.70,.64),grain);
                return over(layer(fire,tongue),layer(ash,smoke * (flame ? .27 : .66)));
            }

            float4 fireFlight(float2 p, float t)
            {
                // The projectile quad is rotated by the existing flight renderer.
                float grain = noise(p * 24 + float2(-t * 32,t * 7));
                float core = softLobe(p,float2(.08,0),float2(.39,.145),t);
                float taper = smoothstep(-.49,.10,p.x);
                float tail = (1 - smoothstep(.03,.12 + taper * .055,abs(p.y + (grain - .5) * .10)))
                    * taper * (1 - smoothstep(.14,.46,p.x));
                float3 color = lerp(float3(.96,.22,.025),float3(1,.92,.62),saturate(core * .83 + grain * .24));
                return layer(color,max(core,tail * .82));
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = max(0, _Playback.x);
                float4 color;
                if (_Mode > 1.5)
                    color = fireFlight(i.uv - .5,t);
                else
                {
                    // Match the shared muzzle overlay's registered nozzle point.
                    float2 p = (i.uv - float2(.33,.375)) * float2(_Aspect,1);
                    float c, s;
                    sincos(radians(_MuzzleAngle),s,c);
                    float2 barrel = float2(dot(p,float2(c,s)),dot(p,float2(-s,c)));
                    color = muzzle(barrel,p,float2(c,s),t,_Mode > .5);
                }
                float2 margin = smoothstep(0,.065,i.uv) * smoothstep(0,.065,1-i.uv);
                return color * (margin.x * margin.y * saturate(_Playback.z));
            }
            ENDCG
        }
    }
}
