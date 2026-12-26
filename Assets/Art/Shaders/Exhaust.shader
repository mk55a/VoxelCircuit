// The burning gas behind an engine, worked out per pixel from a few metres of moving noise: a hot core that narrows and
// tears, shock diamonds (bright knots where pressure waves cross; they stand nearly still while the gas races through them)
// and a cooler, ragged sheath where the flame mixes with the air. Everything adds up to one temperature, and the temperature
// picks the colour: deep blue, cyan, white. Drawn on one quad that always turns its flat side to the camera.
// The object's scale is the size: X/Y = nozzle in metres, Z = length. ThrusterExhaust sets _Intensity, _Heat and _Flow.
Shader "VoxelCircuit/Exhaust"
{
    Properties
    {
        [HDR] _CoolColor ("Cool gas (edge)", Color) = (0.01, 0.06, 0.42, 1)
        [HDR] _WarmColor ("Burning gas", Color) = (0.01, 0.38, 0.9, 1)
        [HDR] _HottestColor ("Hottest gas (added on top)", Color) = (1.1, 0.85, 0.55, 1)
        _Turbulence ("Turbulence (how torn the flame is)", Range(0, 2)) = 1
        _Diamonds ("Shock diamonds", Range(0, 1.5)) = 0.75
        _DiamondSpacing ("Between two shock diamonds (nozzle widths)", Range(0.5, 4)) = 1.7
        _Sheath ("Glow around the flame", Range(0, 1)) = 0.3

        [HideInInspector] _Intensity ("Energy (set by ThrusterExhaust)", Float) = 1
        [HideInInspector] _Heat ("Build-up (set by ThrusterExhaust)", Range(0, 1)) = 0
        [HideInInspector] _Flow ("Metres the gas has flown (set by ThrusterExhaust)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Exhaust"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VapourNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoolColor;
                half4 _WarmColor;
                half4 _HottestColor;
                half _Turbulence;
                half _Diamonds;
                float _DiamondSpacing;
                half _Sheath;
                half _Intensity;
                half _Heat;
                float _Flow;
            CBUFFER_END

            // The quad is bigger than the flame, so nothing is cut off: torn tips reach further, the sheath is wider.
            #define QUAD_LENGTH 1.35
            #define QUAD_WIDTH 3.4
            #define INSIDE_NOZZLE 0.1

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 metres : TEXCOORD0;              // behind the nozzle, beside the middle
                nointerpolation float2 size : TEXCOORD1; // length, nozzle radius
            };

            Varyings Vert(Attributes input)
            {
                float4x4 toWorld = GetObjectToWorldMatrix();
                float3 nozzle = float3(toWorld._m03, toWorld._m13, toWorld._m23);
                float3 back = -float3(toWorld._m02, toWorld._m12, toWorld._m22);
                float len = max(length(back), 1e-4);
                back /= len;
                // The vertical size: the ship is seen from the side.
                float radius = 0.5 * length(float3(toWorld._m01, toWorld._m11, toWorld._m21));
                float3 side = cross(back, GetCameraPositionWS() - nozzle);
                side /= max(length(side), 1e-4);

                Varyings output;
                output.metres = float2(lerp(-INSIDE_NOZZLE, len * QUAD_LENGTH, input.uv.y), (input.uv.x - 0.5) * 2.0 * radius * QUAD_WIDTH);
                output.positionCS = TransformWorldToHClip(nozzle + back * output.metres.x + side * output.metres.y);
                output.size = float2(len, radius);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float len = input.size.x, radius = input.size.y;
                float x = max(input.metres.x, 0.0), y = input.metres.y;
                float along = x / len;                                      // 0 at the nozzle, 1 at the tip

                // Gas streams back, so the pattern does too. Further back it had more time to become turbulent.
                float big = GasTurbulence(float2(x - _Flow, y * 0.6 + _Flow * 0.05) * float2(1.6, 5.0)) - 0.5;
                float small = GasNoise(float2(x - _Flow, y) * float2(5.0, 9.0)) - 0.5;
                float torn = _Turbulence * saturate(along * 1.8);
                float bent = y + (big * 0.9 + small * 0.25) * radius * torn;

                // The core: swells just behind the nozzle, then narrows to a point.
                float swell = 1.0 + 0.18 * sin(min(along * 9.0, 3.14159));
                float coreRadius = radius * swell * pow(saturate(1.0 - along), 0.65) + 1e-3;
                float core = exp(-1.5 * Sq(bent / coreRadius)) * smoothstep(1.0, 0.55, along + big * 0.6 * _Turbulence);

                // The sheath: wider with the distance, and ragged.
                float sheathRadius = radius * (1.25 + 1.1 * along);
                float ragged = smoothstep(0.28, 0.72, GasTurbulence(float2((x - _Flow) * 1.3, y * 4.0 + 5.0)) + 0.25 * (1.0 - along));
                float sheath = exp(-1.3 * Sq(bent / sheathRadius)) * smoothstep(1.25, 0.1, along) * ragged;

                // Shock diamonds. Their spacing is set by the nozzle, not by the gas, so they don't stream back.
                float spacing = max(_DiamondSpacing * 2.0 * radius, 0.05);
                float knot = abs(frac(x / spacing + 0.02 * sin(_Flow * 3.1)) - 0.5);
                float diamond = saturate(1.0 - knot * 2.6 - abs(bent) / (coreRadius * 0.9)) * smoothstep(0.85, 0.1, along) * step(0.3 * spacing, x);

                float temperature = core * (0.52 + 0.2 * _Heat) * (1.0 - 0.35 * along) + sheath * _Sheath
                                  + diamond * _Diamonds * (0.35 + 0.65 * _Heat);
                temperature *= _Intensity;
                clip(temperature - 0.004);

                half3 colour = _CoolColor.rgb * saturate(temperature * 3.0)
                             + _WarmColor.rgb * smoothstep(0.2, 0.7, temperature)
                             + _HottestColor.rgb * smoothstep(0.7, 1.35, temperature);
                return half4(colour * saturate(temperature * 2.2), 1.0h);
            }
            ENDHLSL
        }
    }
}
