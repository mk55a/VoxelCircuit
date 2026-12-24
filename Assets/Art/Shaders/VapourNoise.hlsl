#ifndef VOXELCIRCUIT_VAPOUR_NOISE_INCLUDED
#define VOXELCIRCUIT_VAPOUR_NOISE_INCLUDED

// Smooth random patterns for gas and fire, shared by the exhaust, the vapour trail and the shock cone. All 0 to 1.

float GasHash(float2 p)
{
    // Without sin(): that one gives different patterns on different graphics cards.
    float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float GasNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = p - cell;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(GasHash(cell), GasHash(cell + float2(1, 0)), f.x),
                lerp(GasHash(cell + float2(0, 1)), GasHash(cell + float2(1, 1)), f.x), f.y);
}

// Big lumps with smaller lumps on them, like real turbulence.
float GasTurbulence(float2 p)
{
    return GasNoise(p) * 0.55 + GasNoise(p * 2.1 + float2(7, 3)) * 0.3 + GasNoise(p * 4.3 + float2(1, 9)) * 0.15;
}

#endif
