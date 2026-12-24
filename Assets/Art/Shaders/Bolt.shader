// The player's bullet: a bolt of plasma. White-hot at the nose, cyan where it cools, with gas boiling off it that stays behind
// in the air, tears and thins out. Where the bolt ends (a hit, or the end of its range) all of it swells into vapour and
// dissolves. Drawn on one quad that always turns its flat side to the camera. BoltVapourRenderer sets the hidden values.
Shader "VoxelCircuit/Bolt"
{
    Properties
    {
        [HDR] _CoreColor ("Hottest plasma", Color) = (2.0, 2.6, 2.8, 1)
        [HDR] _HotColor ("Hot plasma", Color) = (0.12, 1.5, 2.3, 1)
        [HDR] _GlowColor ("Glow round the nose", Color) = (0.02, 0.32, 0.8, 1)
        [HDR] _VapourColor ("Cooled vapour", Color) = (0.14, 0.42, 0.72, 1)
        _Vapour ("Amount of gas behind it", Range(0, 2)) = 1
        _Puff ("Amount of vapour where it ends", Range(0, 2)) = 1
        _Cover ("Vapour covers what is behind it (0 = pure light)", Range(0, 1)) = 0.35
        _Boil ("How restless the plasma is", Range(0, 2)) = 1

        [HideInInspector] _State ("Flown, speed, trail length, seed", Vector) = (6, 60, 6, 0)
        [HideInInspector] _End ("Vaporised, seconds since the end, puff radius, trail seconds", Vector) = (0, 0, 0.7, 0.1)
        [HideInInspector] _Shape ("Radius, body length, trail width", Vector) = (0.13, 1.5, 0.6, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Bolt"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VapourNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _HotColor;
                half4 _GlowColor;
                half4 _VapourColor;
                half _Vapour;
                half _Puff;
                half _Cover;
                half _Boil;
                float4 _State;
                float4 _End;
                float4 _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 metres : TEXCOORD0;      // behind the nose, beside the middle
            };

            Varyings Vert(Attributes input)
            {
                float4x4 toWorld = GetObjectToWorldMatrix();
                float3 nose = float3(toWorld._m03, toWorld._m13, toWorld._m23);
                float3 back = -normalize(float3(toWorld._m02, toWorld._m12, toWorld._m22));
                float3 side = normalize(cross(back, GetCameraPositionWS() - nose));

                float front = max(_Shape.x * 5.0, _End.x > 0.0 ? _End.z * 2.85 : 0.0);
                float rear = max(_State.z, _Shape.y) + (_End.x > 0.0 ? _End.z * 1.85 : 0.0);
                float half_ = max(max(_Shape.x * 5.0, _Shape.z * 0.75), _End.x > 0.0 ? _End.z * 1.2 : 0.0);

                Varyings output;
                output.metres = float2(lerp(-front, rear, input.uv.y), (input.uv.x - 0.5) * 2.0 * half_);
                output.positionCS = TransformWorldToHClip(nose + back * output.metres.x + side * output.metres.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.metres.x, y = input.metres.y;
                float flown = _State.x, speed = _State.y, seed = _State.w;
                float radius = _Shape.x, body = min(_Shape.y, max(_State.z, 0.3));
                float vaporised = _End.x;
                // Counted from the muzzle, so the pattern hangs in the air while the bolt leaves it behind.
                float inAir = flown - x;

                // --- the bolt: round at the nose, thin at the end, its tail whipped about by the air
                float along = saturate(x / body);
                float whip = (GasTurbulence(float2(inAir * 1.6 + seed, y * 3.0 + flown * 0.4)) - 0.5) * _Boil;
                float bent = y + whip * radius * 3.0 * along;
                float width = radius * sqrt(saturate((x + radius) / (2.0 * radius))) * pow(1.0 - along, 0.6) + 1e-3;
                float heat = exp(-1.4 * Sq(bent / width)) * step(-radius, x) * step(x, body);
                heat *= 1.15 - 0.75 * along + whip * 0.5 * along;
                // It is used up first: what is left goes into the vapour.
                heat *= saturate(1.0 - vaporised * 4.0);

                float away = length(float2(max(x, 0.0) * 0.35 + min(x, 0.0), y)) / radius;
                // Nothing at 4.6 radii: the quad ends at 5, and a glow that is cut off there shows as a square.
                float glow = exp(-away / 1.3) * Sq(saturate(1.0 - away / 4.6)) * saturate(1.0 - vaporised * 3.0);

                // --- gas that boiled off: the further back, the older
                float age = (max(x, 0.0) / speed + _End.y) / max(_End.w, 1e-3);
                float spread = lerp(radius * 1.1, _Shape.z * 0.5, sqrt(saturate(age)));
                float drift = (GasNoise(float2(inAir * 0.9 + seed, age * 1.5)) - 0.5) * _Shape.z * 0.7 * age;
                float across = (y + drift) / spread;
                float threads = GasNoise(float2(inAir * 0.7 + seed, across * 2.6 + 2.0)) * 0.5
                              + GasTurbulence(float2(inAir * 2.2 + seed, across * 1.7 + age)) * 0.5;
                float gas = smoothstep(0.3, 0.72, threads + 0.2 * (1.0 - age));
                gas *= exp(-2.2 * across * across) * Sq(saturate(1.0 - age)) * step(0.0, x);
                gas *= smoothstep(0.0, 0.6, inAir) * _Vapour;       // it starts at the muzzle

                // --- the end: everything that is left swells, tears and thins out
                float puff = 0.0;
                if (vaporised > 0.0)
                {
                    float grown = 1.0 - pow(1.0 - vaporised, 3.0);
                    float size = lerp(radius * 1.5, _End.z, grown);
                    // It keeps a little of its speed, so the cloud is thrown forward and is longer than it is high.
                    float2 at = float2(x + size * 0.5, y) / (size * float2(1.7, 0.85));
                    // Streaks along the flight, not round lumps: that is the way the gas is still moving.
                    float lumps = GasTurbulence(float2(at.x * 1.6 + vaporised * 1.5, at.y * 3.6) + seed);
                    float r = length(at) + (lumps - 0.5) * 1.8 * grown;
                    // The middle empties first, then only shreds are left.
                    float torn = smoothstep(0.2 + 0.45 * vaporised, 0.6 + 0.35 * vaporised, lumps + 0.25 * (1.0 - vaporised));
                    puff = smoothstep(1.0, 0.1, r) * torn * Sq(1.0 - vaporised) * _Puff;
                    // Nothing beyond 1.36 sizes: that is where the quad ends.
                    puff *= saturate(3.0 - 2.2 * length(at));
                }

                half hotGas = saturate(1.0 - age * 1.8);
                half hotPuff = Sq(saturate(1.0 - vaporised * 2.0));
                half3 colour = _HotColor.rgb * smoothstep(0.02, 0.6, heat) + _CoreColor.rgb * smoothstep(0.5, 1.0, heat)
                             + _GlowColor.rgb * glow
                             + lerp(_VapourColor.rgb, _HotColor.rgb, hotGas * 0.7) * gas * 0.6
                             + lerp(_VapourColor.rgb, _HotColor.rgb + _CoreColor.rgb * 0.3, hotPuff) * puff;
                half cover = saturate((gas * 0.5 * (1.0 - hotGas) + puff * (1.0 - hotPuff)) * _Cover);
                clip(dot(colour, 1.0) + cover - 0.004);
                return half4(colour, cover);
            }
            ENDHLSL
        }
    }
}
