// The player's death explosion: a ball of burning gas you look into. For every pixel a ray walks through the ball in small
// steps and adds up what it meets. Each point has a density (how much gas) and a temperature. Hot gas is fire (gold, bright
// yellow, white in the middle) and covers what is behind it. Gas that has cooled is a thin golden glow that only adds light, so
// the fire fades out at its edges and nothing here is ever darker than the city behind it. The lumps come from one baked 3D
// pattern (BillowNoise), so every step is only two texture reads. A ray stops at solid things (depth texture), so the ship
// and enemies can be inside the gas. The object is a sphere that only marks the pixels to work on: its scale is the
// fireball's size x BOUNDS. PlayerDeathSequence sets the hidden values; FireballGas decides them.
Shader "VoxelCircuit/Death Blast"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Lump pattern (Fireball_Noise)", 3D) = "grey" {}
        [Header(Fire)]
        [HDR] _EmberColor ("Coolest fire", Color) = (1.15, 0.36, 0.03, 1)
        [HDR] _FlameColor ("Flame", Color) = (1.75, 0.85, 0.09, 1)
        [HDR] _CoreColor ("Hot fire", Color) = (2.6, 1.9, 0.45, 1)
        [HDR] _WhiteColor ("Hottest (added on top)", Color) = (2.0, 1.9, 1.4, 1)
        [HDR] _GlowColor ("Light in the centre", Color) = (3.0, 2.1, 0.7, 1)
        _GlowSize ("Size of that light (1 = the whole blast)", Range(0.1, 1.5)) = 0.55
        _FireThickness ("Fire thickness", Range(1, 30)) = 14
        [Header(Edges)]
        [HDR] _EdgeColor ("Glow of the cooled gas", Color) = (1.0, 0.36, 0.04, 1)
        _EdgeGlow ("Strength of that glow", Range(0, 6)) = 0.22
        _Clarity ("See ship and enemies through the gas", Range(0, 1)) = 0.8
        [Header(Shape)]
        _LumpSize ("Lumps across the fireball", Range(0.2, 2)) = 0.62
        _Lumps ("Lump height", Range(0, 1.5)) = 0.8
        _Boil ("Boil speed", Range(0, 1)) = 0.22
        _Steps ("Steps per ray (fewer = faster, grainier)", Range(8, 48)) = 28

        [HideInInspector] _Heat ("Heat (set by script)", Float) = 1
        [HideInInspector] _Amount ("Gas left (set by script)", Range(0, 1)) = 1
        [HideInInspector] _Hollow ("Empty middle (set by script)", Range(0, 1)) = 0
        [HideInInspector] _Flow ("Game seconds since impact (set by script)", Float) = 0
        [HideInInspector] _Seed ("Seed (set by script)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "DeathBlast"
            Blend One OneMinusSrcAlpha   // glow is added, fire covers
            ZWrite Off
            ZTest Always                 // the depth texture decides, per ray
            Cull Front                   // the far side: still drawn when the camera is inside

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE3D(_Noise);
            SAMPLER(sampler_Noise);

            CBUFFER_START(UnityPerMaterial)
                half4 _EmberColor;
                half4 _FlameColor;
                half4 _CoreColor;
                half4 _WhiteColor;
                half4 _EdgeColor;
                half4 _GlowColor;
                float _GlowSize;
                float _FireThickness;
                float _EdgeGlow;
                float _Clarity;
                float _LumpSize;
                float _Lumps;
                float _Boil;
                float _Steps;
                float _Heat;
                float _Amount;
                float _Hollow;
                float _Flow;
                float _Seed;
            CBUFFER_END

            // Lumps reach past the average surface. The same number is in PlayerDeathSequence (BoundsScale).
            #define BOUNDS 1.5

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Billow(float3 p)
            {
                return SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, p, 0).r;
            }

            half3 FireColour(float t)
            {
                half3 colour = _EmberColor.rgb * smoothstep(0.08, 0.35, t);
                colour = lerp(colour, _FlameColor.rgb, smoothstep(0.3, 0.72, t));
                colour = lerp(colour, _CoreColor.rgb, smoothstep(0.55, 0.95, t));
                return colour + _WhiteColor.rgb * smoothstep(0.95, 1.5, t);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 centre = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float radius = 0.5 * length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)) / BOUNDS;
                float3 eye = GetCameraPositionWS();
                float3 ray = normalize(input.positionWS - eye);

                // Everything below is measured in fireball radii: 1 = the average surface, the reach of the blast.
                float3 from = (eye - centre) / radius;
                float along = dot(from, ray);
                float inside = along * along - dot(from, from) + BOUNDS * BOUNDS;
                clip(inside);
                float root = sqrt(max(inside, 0.0));
                float start = max(-along - root, 0.0);
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float solidDepth = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                float solid = solidDepth / max(dot(ray, -UNITY_MATRIX_V[2].xyz), 1e-3);
                float end = min(-along + root, solid / radius);
                // Gameplay first: once the fire has died down, the gas in front of the ship and enemies is thinner. They are
                // all about as far from the camera as the explosion; the city behind them is not, and stays covered.
                float beside = abs(solidDepth - dot(centre - eye, -UNITY_MATRIX_V[2].xyz));
                float clear = 1.0 - _Clarity * (1.0 - saturate(_Heat)) * (1.0 - smoothstep(2.0, 3.5, beside));
                clip(end - start);

                int steps = (int)_Steps;
                float stride = (end - start) / steps;
                // A different starting point per pixel turns visible slices into fine grain.
                float t = start + stride * InterleavedGradientNoise(input.positionCS.xy, 0);

                float3 move = float3(_Seed * 0.37, _Seed * 0.61 - _Flow * _Boil, _Seed * 0.83);
                float erode = 1.0 - _Amount;
                half3 light = 0.0;
                float edge = 0.0;
                float open = 1.0;   // how much of what is behind still shows
                UNITY_LOOP
                for (int i = 0; i < steps && open > 0.02; i++, t += stride)
                {
                    float3 p = from + ray * t;
                    float r = length(p);
                    if (r > BOUNDS) continue;

                    // Big lumps push the smaller ones around, so nothing looks like one repeated pattern.
                    float big = Billow(p * _LumpSize * 0.5 + move);
                    float fine = Billow(p * _LumpSize * 1.9 - move * 1.7 + big * 0.15);
                    float lump = saturate((big * 0.55 + fine * 0.45 - 0.48) * 2.0 + 0.5);   // spread over 0 to 1

                    float deep = 1.0 + ((lump - 0.5) * 0.65 + (big - 0.48) * 1.15) * _Lumps - r;   // above 0 = inside the gas
                    float gas = saturate(deep * 9.0) * smoothstep(_Hollow - 0.4, _Hollow + 0.1, r + (lump - 0.5) * 0.35 * _Hollow);
                    gas *= smoothstep(erode - 0.05, erode + 0.25, lump * 0.95 + 0.05);   // thin places clear first
                    gas *= smoothstep(BOUNDS, BOUNDS - 0.25, r);     // nothing is cut off where the sphere ends
                    if (gas < 0.003) continue;

                    // Creases reach deeper into the fire than lumps do, so they glow brighter, as in a real explosion.
                    // That difference outlives the heat: the fire goes out lump by lump instead of as one even disc.
                    float temperature = max(0.0, _Heat * (1.25 - 0.7 * r) + (0.5 - lump) * 1.1 * min(1.3, _Heat * 1.9));
                    float burning = smoothstep(0.1, 0.4, temperature);
                    float seen = 1.0 - exp(-gas * burning * _FireThickness * _Amount * _Amount * clear * stride);

                    light += open * seen * FireColour(temperature);

                    // Cooled gas glows along thin threads instead of evenly, so it reads as hot gas and not as fog.
                    float thread = saturate(1.0 - abs(fine - 0.48) * 9.0);
                    edge += gas * (1.0 - burning) * (0.12 + 2.2 * thread * thread) * clear * stride;
                    open *= 1.0 - seen;
                }
                light += _EdgeColor.rgb * edge * _EdgeGlow * _Amount * _Amount * open * open * open;
                // The core: a light in the middle that shines through the fire and spills past it. It goes out before the
                // fire does: the ship comes back right there.
                float aside = max(dot(from, from) - along * along, 0.0) / (_GlowSize * _GlowSize);
                light += _GlowColor.rgb * exp(-2.0 * aside) * _Heat * _Heat * smoothstep(0.2, 0.7, _Heat)
                       * smoothstep(BOUNDS * BOUNDS, 1.0, aside * _GlowSize * _GlowSize) * clear;
                return half4(light, 1.0 - open);
            }
            ENDHLSL
        }
    }
}
