Shader "Crown/Effects/CannonSurface"
{
    Properties
    {
        [PerRendererData] _Playback ("Age, travel, opacity, seed", Vector) = (0,0,1,0)
        [PerRendererData] _Impact ("Playback progress", Range(0,1)) = 0
        [Enum(Muzzle smoke,0,Impact burst,1,Pistol muzzle,2)] _Mode ("Effect", Float) = 0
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
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _Playback;
            float _Impact, _Mode;

            Varyings vert(Input v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float cannonHash(float2 p) {
              float3 q = frac(p.xyx * float3(0.1031, 0.1073, 0.0973));
              q += dot(q, q.yzx + 19.19);
              return frac((q.x + q.y) * q.z);
            }
        
            float cannonNoise(float2 p) {
              float2 cell = floor(p), f = frac(p);
              f = f * f * (3.0 - 2.0 * f);
              return lerp(lerp(cannonHash(cell), cannonHash(cell + float2(1.0, 0.0)), f.x),
                         lerp(cannonHash(cell + float2(0.0, 1.0)), cannonHash(cell + float2(1.0, 1.0)), f.x), f.y);
            }
        
            float4 layer(float3 color, float opacity) {
              float a = clamp(opacity, 0.0, 1.0);
              return float4(color * a, a);
            }
        
            float4 over(float4 front, float4 back) {
              return front + back * (1.0 - front.a);
            }
        
            float4 muzzleSmoke(float2 p, float t) {
              float4 smoke = float4(0.0, 0.0, 0.0, 0.0);
              for (int i = 0; i < 5; i++) {
                float k = (float)i;
                float age = t - k * 0.055;
                if (age < 0.0) continue;
                float outward = 1.0 - exp(-6.0 * age);
                float2 center = float2(0.03 + outward * (0.19 + k * 0.088),
                                   outward * (0.05 + 0.057 * k) + age * 0.20);
                float2 q = (p - center) / (0.08 + outward * (0.105 + k * 0.016));
                float grain = cannonNoise(q * 3.4 + float2(2.7 * k, -age * 2.2));
                grain = 0.72 * grain + 0.28 * cannonNoise(q * 7.1 + float2(k, age));
                float cloud = 1.0 - smoothstep(0.36, 1.18, length(q) + (grain - 0.5) * 0.50);
                float fade = 1.0 - smoothstep(0.28, 1.0, t);
                float3 color = lerp(float3(0.29, 0.28, 0.27), float3(0.82, 0.80, 0.75), grain);
                smoke = over(layer(color, cloud * fade * 0.78), smoke);
              }
              return smoke;
            }
        
            float powderLobe(float2 p, float2 center, float2 radius, float age, float seed) {
              float2 q = (p - center) / radius;
              float turn = age * (2.0 + seed * 0.12) + seed;
              float c = cos(turn), s = sin(turn);
              float2 rolled = float2(c * q.x - s * q.y, s * q.x + c * q.y);
              float2 flow = float2(seed * 2.37, -age * 1.65);
              float2 warp = float2(cannonNoise(rolled * 3.0 + flow),
                                   cannonNoise(rolled.yx * 3.7 + flow + 5.4)) - 0.5;
              float grain = cannonNoise(rolled * 7.2 - flow + 8.7) - 0.5;
              float distance = length(q + warp * 0.47) + grain * 0.15;
              return 1.0 - smoothstep(0.36, 1.07, distance);
            }

            float4 pistolMuzzle(float2 p, float t) {
              float lift = 1.0 - exp(-3.8 * t);
              float2 cloudCenter = float2(0.055 + lift * 0.34, lift * 0.20 + t * 0.08);
              float roll = sin(t * 8.0) * 0.038 * lift;
              float2 cloudSize = float2(0.12 + lift * 0.22, 0.12 + lift * 0.19);
              float cloud = powderLobe(p, cloudCenter, cloudSize, t, 1.0);
              float curl = powderLobe(p, cloudCenter + float2(lift * 0.13, lift * 0.085 + roll),
                                      cloudSize * float2(0.74, 0.87), t, 4.0);
              float tail = powderLobe(p, cloudCenter - float2(lift * 0.22, lift * 0.13),
                                      cloudSize * 0.62, t, 7.0);
              float density = saturate(max(cloud * 0.83, curl * 0.70) + tail * 0.32 + min(cloud, curl) * 0.18);
              float ashGrain = cannonNoise(p * 18.0 - float2(t * 3.1, t * 4.6));
              float light = saturate(0.30 + ashGrain * 0.47 + (p.y - cloudCenter.y) * 0.68);
              float3 ash = lerp(float3(0.27, 0.26, 0.25), float3(0.73, 0.71, 0.67), light);
              float smokeAge = smoothstep(0.010, 0.08, t) * (1.0 - smoothstep(0.52, 1.0, t));
              float4 smoke = layer(ash, density * smokeAge * 0.76);
              const float fireEnd = 0.105;
              if (t >= fireEnd) return smoke;

              float burn = t / fireEnd;
              float swell = 1.0 - exp(-5.0 * burn);
              float2 fireCenter = float2(0.065 + swell * 0.19, swell * 0.045);
              float2 fireSize = float2(0.115 + swell * 0.115, 0.11 + swell * 0.13);
              float baseFire = powderLobe(p, fireCenter, fireSize, burn, 2.0);
              float upper = powderLobe(p, fireCenter + swell * float2(0.13, 0.085), fireSize * 0.73, burn, 5.0);
              float lower = powderLobe(p, fireCenter + swell * float2(0.10, -0.11), fireSize * 0.62, burn, 8.0);
              float fire = saturate(max(baseFire, max(upper, lower) * 0.9) + min(baseFire, upper) * 0.16);
              float heat = saturate(fire * 0.72 + cannonNoise(p * 31.0 + burn * 2.0) * 0.28 - burn * 0.4);
              float3 flame = lerp(float3(0.91, 0.14, 0.025), float3(1.0, 0.66, 0.20), smoothstep(0.23, 0.74, heat));
              float life = 1.0 - smoothstep(0.018, fireEnd, t);
              float aperture = smoothstep(-0.095, 0.04, p.x);
              float4 front = layer(flame, fire * aperture * life);
              float root = powderLobe(p, float2(0.044 + swell * 0.045, 0.006),
                                      float2(0.15 - burn * 0.052, 0.091), burn, 0.0);
              front = over(layer(float3(1.0, 0.94, 0.72), root * aperture * (1.0 - smoothstep(0.0, 0.058, t))), front);
              return over(front, smoke);
            }

            float4 impactBurst(float2 p, float t) {
              float shockAge = smoothstep(0.0, 0.44, t);
              float ringDistance = length((p + float2(0.0, 0.18)) * float2(1.0, 2.35));
              float ring = 1.0 - smoothstep(0.023, 0.081, abs(ringDistance - (0.12 + 0.80 * shockAge)));
              float4 burst = layer(float3(1.0, 0.72, 0.37), ring * (1.0 - smoothstep(0.11, 0.46, t)));
        
              float2 q = p + float2(0.0, 0.12 - 0.34 * t);
              float radius = 0.13 + 0.46 * (1.0 - exp(-5.0 * t));
              float turbulence = 0.65 * cannonNoise(q * 8.0 + float2(8.0, -t * 3.5))
                               + 0.35 * cannonNoise(q * 17.0 - float2(t, 4.0));
              float density = radius - length(q * float2(1.0, 0.87)) + (turbulence - 0.5) * 0.29;
              float cloud = smoothstep(-0.062, 0.07, density) * (1.0 - smoothstep(0.39, 1.0, t));
              float heat = smoothstep(0.01, 0.23, density + turbulence * 0.11)
                           * (1.0 - smoothstep(0.17, 0.54, t));
              float3 ash = lerp(float3(0.17, 0.15, 0.15), float3(0.46, 0.35, 0.30), turbulence);
              float3 fire = lerp(float3(1.0, 0.27, 0.038), float3(1.0, 0.94, 0.62), heat);
              burst = over(layer(lerp(ash, fire, heat), cloud), burst);
        
              for (int i = 0; i < 12; i++) {
                float k = (float)i;
                float angle = 0.14 + k * 2.39996;
                float2 direction = float2(cos(angle), abs(sin(angle)) * 0.85 + 0.1);
                float speed = lerp(0.62, 1.28, cannonHash(float2(k + 0.3, 13.0)));
                float2 center = direction * (0.07 + speed * t) + float2(0.0, -0.14 - 0.46 * t * t);
                float2 delta = p - center;
                float ray = length(float2(dot(delta, direction) * 0.32, dot(delta, float2(-direction.y, direction.x))));
                float spark = 1.0 - smoothstep(0.008, 0.027, ray);
                burst = over(layer(float3(1.0, 0.68, 0.24), spark * (1.0 - smoothstep(0.23, 0.84, t))), burst);
              }
        
              float flash = 1.0 - smoothstep(0.04, 0.31, length(p + float2(0.0, 0.08)));
              return over(layer(float3(1.0, 0.94, 0.73), flash * (1.0 - smoothstep(0.0, 0.24, t))), burst);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float2 muzzle = p + float2(0.34, 0.25);
                float4 color = _Mode < 0.5 ? muzzleSmoke(muzzle, _Impact)
                    : _Mode < 1.5 ? impactBurst(p, _Impact) : pistolMuzzle(muzzle, _Impact);
                float edge = 1.0 - smoothstep(0.85, 1.0, max(abs(p.x), abs(p.y)));
                return color * (edge * saturate(_Playback.z));
            }
            ENDCG
        }
    }
}
