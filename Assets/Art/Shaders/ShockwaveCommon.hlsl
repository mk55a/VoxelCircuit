#ifndef VOXELCIRCUIT_SHOCKWAVE_COMMON_INCLUDED
#define VOXELCIRCUIT_SHOCKWAVE_COMMON_INCLUDED

#include "VapourNoise.hlsl"

// Shared by the shockwave's plasma and heat-haze shaders, so both take exactly the same shape.
//
// One half of the ring is drawn on a flat strip (Shockwave_Band: object X from -1 to 0, object Y from -0.5 to 0.5). The
// vertex shader only lays that strip on the cylinder's wall, big enough for the front and its gas. The ring itself is worked
// out per pixel, in metres on the unrolled wall: "how far behind the front am I?" Everything else follows from that.
//
// at.x = metres from where the wave was triggered, in the travel direction; at.y = metres above the ring's centre.

float3 ShockwaveStripWS(float3 positionOS, float frontDistance, float curveDepth, float2 reach, float trailLength,
    float surfaceRadius, float margin, out float2 at)
{
    // Never past the trigger point: the other half starts there.
    float stripLength = min(frontDistance, curveDepth + trailLength);
    float behind = -positionOS.x * (stripLength + margin) - margin;
    at = float2(frontDistance - behind, lerp(-reach.y - margin, reach.x + margin, positionOS.y + 0.5));

    // The object sits at the middle of the front, +X in the travel direction, a little outside the wall.
    float3 centre = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float3 travel = normalize(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
    float drawnRadius = length(centre.xz);
    float3 outward = float3(centre.x, 0.0, centre.z) / drawnRadius;
    float angle = behind / surfaceRadius;
    float3 positionWS = (outward * cos(angle) - travel * sin(angle)) * drawnRadius;
    positionWS.y = centre.y + at.y;
    return positionWS;
}

// Metres behind the front (negative: the wave has not come yet), and the way the front points there.
// The front is half an ellipse: curveDepth deep, reach.x metres high above the centre and reach.y below it. Same shape as ShockwaveFront, which decides what is hit.
float ShockwaveBehind(float2 at, float frontDistance, float curveDepth, float2 reach, out float2 normal)
{
    float depth = max(curveDepth, 0.01);
    float halfHeight = at.y > 0.0 ? reach.x : reach.y;
    float ellipseCentre = frontDistance - curveDepth;
    float2 e = float2(max(at.x - ellipseCentre, 0.0) / depth, at.y / halfHeight);
    float f = max(length(e), 1e-4);
    float2 gradient = float2(e.x / depth, e.y / halfHeight) / f;
    float steepness = max(length(gradient), 1e-3);
    normal = gradient / steepness;
    float inside = (1.0 - f) / steepness;
    // Between the two halves the front is long gone, so there is no edge above or below the gas either.
    float passed = max(ellipseCentre - at.x, 0.0);
    return inside < 0.0 ? inside - passed : inside + passed;
}

// The same, made uneven by the lumps in the air it runs through. A small ring stays round, and a border it presses against
// smooths it out, so that it never bulges through.
// air = the place on the wall (y = world height), different for the two halves, so that they are not mirror images.
float ShockwaveBehindUneven(float2 at, float2 air, float frontDistance, float curveDepth, float2 reach,
    float clipBottom, float clipTop, out float2 normal)
{
    float room = saturate(min(air.y - clipBottom, clipTop - air.y) / 1.5);
    float lumps = GasTurbulence(air * 0.55 + float2(3.0, _Time.y * 0.12)) - 0.5;
    return ShockwaveBehind(at, frontDistance, curveDepth, reach, normal) + lumps * 0.7 * room * saturate(frontDistance / 5.0);
}

// Cuts the glow and the gas just outside the borders with a short soft edge. The ring itself always fits between them.
half ShockwaveClip(float worldY, float bottom, float top)
{
    return smoothstep(bottom, bottom + 0.3, worldY) * smoothstep(top, top - 0.3, worldY);
}

#endif
