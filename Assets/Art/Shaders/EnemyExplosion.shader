// A shot enemy blowing up: a flash of light along the shot, a fireball that is almost full size within a few frames, three
// smaller pops running through the ship behind it, and burning fragments that fly out, slow down and fall. In the enemies' own
// colours, so it can't be mistaken for the player's yellow death blast or blue plasma. All movement is worked out here from
// the burst's age; BurstBatch draws many bursts in one call. Sizes are multiples of the size of what was destroyed.
// Mesh: squares with corners at -1..1 (xy) and their number in z: 0 fireball, 1-3 pops, 4 flash, the others fragments.
Shader "VoxelCircuit/Enemy Explosion"
{
    Properties
    {
        [HDR] _CoreColor ("Hottest", Color) = (2.4, 1.35, 1.6, 1)
        [HDR] _FlameColor ("Flame", Color) = (2.1, 0.13, 0.42, 1)
        [HDR] _OuterColor ("Outer flame", Color) = (0.7, 0.015, 0.33, 1)
        [HDR] _CoolColor ("Last glow", Color) = (0.1, 0.0, 0.12, 1)

        [Header(Fire)]
        _FireSize ("Size of the fireball (x size)", Range(0.3, 4)) = 1.1
        _PopSize ("Size of the pops (x fireball)", Range(0, 1)) = 0.55
        _Cover ("Fire covers what is behind it (0 = pure light)", Range(0, 1)) = 0.35

        [Header(Flash)]
        _Flash ("Brightness of the flash", Range(0, 4)) = 1.5
        _FlashSeconds ("How long it lasts (s)", Range(0.01, 0.2)) = 0.07
        _FlashLength ("Its length along the shot (x size)", Range(0.5, 8)) = 3.2

        [Header(Burning fragments)]
        _Fragments ("Number of fragments", Range(0, 36)) = 26
        _FragmentSize ("Thickness of a middling fragment (m)", Range(0.01, 0.3)) = 0.05
        _Reach ("How far they fly (x size)", Range(0.5, 8)) = 3
        _Drag ("How hard the air brakes them", Range(0.5, 10)) = 3.5
        _Streak ("How long they are stretched by their speed", Range(0, 0.2)) = 0.045
        _Gravity ("How fast they fall (m/s2)", Range(0, 40)) = 14
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "EnemyExplosion"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VapourNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _FlameColor;
                half4 _OuterColor;
                half4 _CoolColor;
                float _FireSize;
                float _PopSize;
                half _Cover;
                half _Flash;
                float _FlashSeconds;
                float _FlashLength;
                float _Fragments;
                float _FragmentSize;
                float _Reach;
                float _Drag;
                float _Streak;
                float _Gravity;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Bursts)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Burst)     // age 0..1, seed, size in metres, seconds it lasts
                UNITY_DEFINE_INSTANCED_PROP(float4, _Push)      // where it is blown to
            UNITY_INSTANCING_BUFFER_END(Bursts)

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;
                nointerpolation float3 state : TEXCOORD1;       // age, seed, 0 fire / 1 flash / 2 fragment
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float4 burst = UNITY_ACCESS_INSTANCED_PROP(Bursts, _Burst);
                float3 push = UNITY_ACCESS_INSTANCED_PROP(Bursts, _Push).xyz;
                float age = saturate(burst.x), size = burst.z, seconds = burst.w;
                float number = input.positionOS.z;
                float2 corner = input.positionOS.xy;

                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 centre = GetObjectToWorldMatrix()._m03_m13_m23;
                float2 blown = float2(dot(push, right), dot(push, up));
                float2 key = float2(number * 1.37, burst.y * 97.0);
                float a = GasHash(key), b = GasHash(key + 17.3), c = GasHash(key + 41.9);

                Varyings output;
                float2 place = 0.0;
                output.at = corner;
                output.state = 0.0;
                if (number < 3.5)
                {
                    // The pops start one after another, further and further along the shot.
                    float start = number < 0.5 ? 0.0 : 0.05 + 0.09 * (number - 1.0) + 0.05 * a;
                    float own = saturate((age - start) / (1.0 - start));
                    float turn = b * TWO_PI;
                    float2 from = number < 0.5 ? 0.0
                        : (float2(cos(turn), sin(turn)) * 0.75 + blown * 0.45 * number) * size;
                    float big = size * _FireSize * (number < 0.5 ? 1.0 : _PopSize * (0.75 + 0.5 * c));
                    place = from + blown * size * 0.5 * (1.0 - exp(-4.0 * age)) + corner * big * 1.3;
                    if (age < start || big <= 0.0) place = 0.0;
                    output.at = corner * 1.3;
                    output.state = float3(own, burst.y * 61.7 + number * 23.1, 0.0);
                }
                else if (number < 4.5)
                {
                    float own = age * seconds / _FlashSeconds;
                    float2 along = dot(blown, blown) > 1e-4 ? normalize(blown) : float2(1, 0);
                    along = normalize(along + float2(0.0, (a - 0.5) * 0.7));
                    place = size * (along * corner.x * _FlashLength + float2(-along.y, along.x) * corner.y * 1.6);
                    if (own >= 1.0) place = 0.0;
                    output.state = float3(own, 0.0, 1.0);
                }
                else
                {
                    float t = age / (0.45 + 0.55 * c);
                    float angle = (number + a) / max(_Fragments, 1.0) * TWO_PI + burst.y * TWO_PI;
                    float2 way = float2(cos(angle), sin(angle)) * (0.3 + 0.7 * b) + blown * (0.2 + 0.7 * a);
                    // Thrown out fast and braked by the air, while they fall.
                    float reach = size * _Reach / (1.0 - exp(-_Drag));
                    float past = age * seconds;
                    float2 moved = way * reach * (1.0 - exp(-_Drag * age)) - float2(0.0, 0.5 * _Gravity * past * past);
                    float2 speed = way * reach * _Drag * exp(-_Drag * age) - float2(0.0, _Gravity * past * seconds);
                    float fast = length(speed);
                    float2 along = fast > 1e-4 ? speed / fast : float2(1, 0);
                    float thick = _FragmentSize * (0.5 + 2.4 * c * c * c) * sqrt(saturate(1.0 - t));
                    float longer = thick + fast * _Streak * (0.5 + c);
                    // Behind the fragment, so that the streak is its tail.
                    place = way * size * 0.25 + moved + along * (corner.x - 0.6) * longer
                          + float2(-along.y, along.x) * corner.y * thick;
                    if (number > _Fragments + 4.5 || t >= 1.0) place = 0.0;
                    output.state = float3(saturate(t), 0.0, 2.0);
                }
                output.positionCS = TransformWorldToHClip(centre + right * place.x + up * place.y);
                return output;
            }

            half3 Burning(half heat)
            {
                half3 colour = lerp(_CoolColor.rgb, _OuterColor.rgb, smoothstep(0.05, 0.35, heat));
                colour = lerp(colour, _FlameColor.rgb, smoothstep(0.35, 0.7, heat));
                return lerp(colour, _CoreColor.rgb, smoothstep(0.8, 1.1, heat));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float age = input.state.x, seed = input.state.y;
                float2 p = input.at;
                if (input.state.z > 1.5)
                {
                    float2 q = float2(p.x > 0.6 ? (p.x - 0.6) / 0.4 : (0.6 - p.x) / 1.6, p.y);
                    half soft = Sq(saturate(1.0 - dot(q, q)));
                    half heat = (1.0 - age) * (0.45 + 0.6 * soft);
                    return half4(Burning(heat) * soft * smoothstep(1.0, 0.6, age), 0.0);
                }
                if (input.state.z > 0.5)
                {
                    // A thin line of light with a glow in the middle: never a disc or a ring.
                    float edge = saturate(1.0 - abs(p.x)) * saturate(1.0 - abs(p.y));
                    half light = exp(-abs(p.y) * 22.0) * exp(-abs(p.x) * 2.2) + 0.6 * exp(-dot(p * float2(3.2, 3.0), p * float2(3.2, 3.0)) * 1.5);
                    light *= Sq(1.0 - age) * _Flash * smoothstep(0.0, 0.5, edge);
                    return half4(lerp(_OuterColor.rgb, _CoreColor.rgb, saturate(light)) * light, 0.0);
                }

                float grown = 1.0 - exp(-10.0 * age);
                float2 q = p / lerp(0.35, 1.0, grown);
                float r = length(q);
                float2 way = q / max(r, 1e-3);
                // Uneven all round: some sides are blown out further.
                float edge = 0.62 + 0.55 * GasNoise(way * 1.6 + seed);
                float2 swirl = float2(GasNoise(q * 1.9 + seed), GasNoise(q * 1.9 + seed + 31.0)) - 0.5;
                float lumps = GasTurbulence(q * (2.6 - 0.8 * age) + swirl * 1.5 - way * age * 0.6 + seed);
                float body = 1.0 - smoothstep(0.55, 1.0, r / edge + (lumps - 0.5) * 0.9);
                // It burns away in holes and shreds; the thinnest parts go first.
                float gone = smoothstep(0.08, 0.85, age);
                half fire = body * smoothstep(gone * 0.75 - 0.12, gone * 0.75 + 0.12, lumps) * saturate((1.3 - length(p)) * 6.0);
                half heat = (1.25 - 1.9 * age) * (0.05 + 1.75 * lumps) * (1.2 - 0.5 * r);
                // Dark cracks between the billows: without them it is a flat cloud, not fire.
                heat = max(0.03, heat - 0.45 * smoothstep(0.52, 0.36, lumps));
                fire *= smoothstep(1.0, 0.7, age);
                return half4(Burning(heat) * fire, fire * _Cover);
            }
            ENDHLSL
        }
    }
}
