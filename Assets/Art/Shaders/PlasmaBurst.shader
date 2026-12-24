// A small explosion of plasma: a cloud of hot gas that swells, tears and cools from white-cyan to deep blue, and drops of
// plasma that shoot out of it, are braked by the air and burn out. All movement is worked out here from the burst's age;
// BurstBatch draws many bursts in one call. Sizes are multiples of the size of what was destroyed.
// Mesh: squares with corners at -1..1 (xy) and their number in z. Number 0 is the cloud, the others are drops.
Shader "VoxelCircuit/Plasma Burst"
{
    Properties
    {
        [HDR] _CoreColor ("Hottest plasma", Color) = (1.1, 1.7, 2.0, 1)
        [HDR] _HotColor ("Hot plasma", Color) = (0.06, 0.8, 1.7, 1)
        [HDR] _CoolColor ("Cooled plasma", Color) = (0.03, 0.2, 0.75, 1)

        [Header(Cloud of gas)]
        _Gas ("Amount of gas", Range(0, 2)) = 0.7
        _GasSize ("How far it swells (x size)", Range(0.3, 3)) = 1.1
        _Cover ("Gas covers what is behind it (0 = pure light)", Range(0, 1)) = 0.25

        [Header(Drops of plasma)]
        _Drops ("Number of drops", Range(0, 40)) = 36
        _DropSize ("Thickness of a middling drop (m)", Range(0.01, 0.3)) = 0.05
        _Reach ("How far they fly (x size)", Range(0.5, 6)) = 2.1
        _Drag ("How hard the air brakes them", Range(0.5, 10)) = 4
        _Streak ("How long they are stretched by their speed", Range(0, 0.2)) = 0.03
        _DropLight ("Brightness of the drops", Range(0, 3)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "PlasmaBurst"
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
                half4 _HotColor;
                half4 _CoolColor;
                half _Gas;
                float _GasSize;
                half _Cover;
                float _Drops;
                float _DropSize;
                float _Reach;
                float _Drag;
                float _Streak;
                half _DropLight;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Bursts)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Burst)     // age 0..1, seed, size in metres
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
                nointerpolation float4 state : TEXCOORD1;       // age, seed, drop or cloud, heat
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float4 burst = UNITY_ACCESS_INSTANCED_PROP(Bursts, _Burst);
                float3 push = UNITY_ACCESS_INSTANCED_PROP(Bursts, _Push).xyz;
                float age = saturate(burst.x), size = burst.z;
                float number = input.positionOS.z;
                float2 corner = input.positionOS.xy;

                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 centre = GetObjectToWorldMatrix()._m03_m13_m23;
                float2 blown = float2(dot(push, right), dot(push, up));

                Varyings output;
                float2 place;
                if (number < 0.5)
                {
                    float grown = 1.0 - exp(-5.0 * age);
                    place = blown * size * 0.9 * grown + corner * size * _GasSize * 1.35;
                    output.at = corner * 1.35;
                    output.state = float4(age, burst.y * 61.7, 0.0, 0.0);
                }
                else
                {
                    float2 key = float2(number * 1.37, burst.y * 97.0);
                    float a = GasHash(key), b = GasHash(key + 17.3), c = GasHash(key + 41.9);
                    float life = 0.4 + 0.6 * c;
                    float t = age / life;
                    // Spread evenly round the circle, each a bit off its place; the push bends them all one way.
                    float angle = (number + a) / max(_Drops, 1.0) * TWO_PI + burst.y * TWO_PI;
                    float2 way = float2(cos(angle), sin(angle)) * (0.2 + 0.8 * b) + blown * (0.25 + 0.6 * a);
                    // Thrown out fast and braked by the air: the exact answer to "speed drops in proportion to speed".
                    float reach = size * _Reach / (1.0 - exp(-_Drag));
                    float2 moved = way * reach * (1.0 - exp(-_Drag * age));
                    float2 speed = way * reach * _Drag * exp(-_Drag * age);
                    // The slower they get, the more the swirling air carries them.
                    float drift = age * age * size * 0.5;
                    moved += drift * float2(sin(a * 40.0 + age * 5.0), cos(b * 40.0 + age * 4.0) + 0.4);

                    float fast = length(speed);
                    float2 along = fast > 1e-4 ? speed / fast : float2(1, 0);
                    // Many fine drops and a few big ones, like any liquid that is torn apart.
                    float thick = _DropSize * (0.45 + 2.2 * c * c * c) * sqrt(saturate(1.0 - t));
                    float longer = thick + fast * _Streak;
                    place = way * size * 0.25 + moved + along * corner.x * longer + float2(-along.y, along.x) * corner.y * thick;
                    if (number > _Drops + 0.5 || t >= 1.0) place = 0.0;
                    output.at = corner;
                    output.state = float4(age, 0.0, 1.0, saturate(1.0 - t));
                }
                output.positionCS = TransformWorldToHClip(centre + right * place.x + up * place.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float age = input.state.x;
                if (input.state.z > 0.5)
                {
                    half heat = input.state.w;
                    // A small hot middle in a soft glow that trails behind it.
                    float2 p = float2(input.at.x > 0.4 ? (input.at.x - 0.4) / 0.6 : (0.4 - input.at.x) / 1.4, input.at.y);
                    half soft = saturate(1.0 - dot(p, p));
                    soft *= soft * (0.5 + 0.9 * soft);
                    half3 colour = lerp(_CoolColor.rgb, _HotColor.rgb, smoothstep(0.1, 0.6, heat));
                    colour = lerp(colour, _CoreColor.rgb, smoothstep(0.75, 1.0, heat) * soft * 0.7);
                    return half4(colour * soft * _DropLight * smoothstep(0.0, 0.7, heat), 0.0);
                }

                float seed = input.state.y;
                float grown = 1.0 - exp(-5.0 * age);
                float2 q = input.at / lerp(0.3, 1.0, grown);
                float2 swirl = float2(GasNoise(q * 1.7 + seed), GasNoise(q * 1.7 + seed + 31.0)) - 0.5;
                float lumps = GasTurbulence(q * 2.4 + swirl * 1.6 + seed - age);
                float r = length(q) + (lumps - 0.5) * 1.1;
                // It thins out from the middle, where it is hottest and pushed outward hardest.
                half gas = smoothstep(1.0, 0.35, r) * lerp(1.0, smoothstep(0.0, 0.7, r), grown * 0.8);
                gas *= smoothstep(0.15 + 0.5 * age, 0.55 + 0.35 * age, lumps) * Sq(1.0 - age) * _Gas;
                gas *= saturate((1.35 - length(input.at)) * 5.0);

                half heat = saturate(1.0 - age * 2.4) * saturate(1.25 - length(q));
                half3 colour = lerp(_CoolColor.rgb, _HotColor.rgb, smoothstep(0.05, 0.55, heat + (lumps - 0.5) * 0.4));
                colour = lerp(colour, _CoreColor.rgb, smoothstep(0.55, 0.95, heat));
                return half4(colour * gas, gas * _Cover);
            }
            ENDHLSL
        }
    }
}
