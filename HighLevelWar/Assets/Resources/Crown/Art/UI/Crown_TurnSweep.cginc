#ifndef CROWN_TURN_SWEEP_INCLUDED
#define CROWN_TURN_SWEEP_INCLUDED
float4x4 _WorldToSweep;
float _SweepPosition, _SweepWidth, _SweepStrength;
fixed4 _SweepColor;
sampler2D _NoiseTex;
float _NoiseScale;
float2 CrownSweepPosition(float4 vertex)
{
    return mul(_WorldToSweep,mul(unity_ObjectToWorld,vertex)).xy;
}
half CrownSweep(float2 position)
{
    float distance=abs(position.x+position.y*.22-_SweepPosition)/max(_SweepWidth,1);
    half band=saturate(1-distance);
    return band*band*(3-2*band)*_SweepStrength;
}
half CrownReveal(float2 position,half opacity)
{
    half noise=tex2D(_NoiseTex,position/max(_NoiseScale,1)).r;
    // Soft thresholds plus ordinary opacity keep the reveal gradual and free of sparks.
    half threshold=lerp(-.12,1.12,opacity);
    return smoothstep(noise-.1,noise+.1,threshold);
}
#endif
