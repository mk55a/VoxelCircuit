// The exhaust of a heavy engine: a thick, blunt column of dense gas instead of a pointed flame. The gas rolls round the
// outside of a cylinder, so the pattern squeezes together towards the edges and turns slowly. It is dark where it has cooled
// and burns in the cracks and near the nozzle. Unlike VoxelCircuit/Exhaust it also covers what is behind it: that gives the
// weight. Drawn on one quad that always turns its flat side to the camera.
// The object's scale is the size: X/Y = nozzle in metres, Z = length. ThrusterExhaust sets _Intensity, _Heat and _Flow.
Shader "VoxelCircuit/Heavy Exhaust"
{
    Properties
    {
        [HDR] _SmokeColor ("Cooled gas (outside)", Color) = (0.006, 0.04, 0.014, 1)
        [HDR] _GasColor ("Burning gas", Color) = (0.01, 0.17, 0.035, 1)
        [HDR] _HotColor ("Hottest gas (cracks and nozzle)", Color) = (0.055, 0.36, 0.055, 1)
        _Cover ("Covers what is behind it", Range(0, 1)) = 0.92
        _Billow ("How lumpy the column is", Range(0, 1)) = 0.2
        _Spin ("Turns round the column per metre of gas", Range(-1, 1)) = 0.12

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
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VapourNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SmokeColor;
                half4 _GasColor;
                half4 _HotColor;
                half _Cover;
                half _Billow;
                half _Spin;
                half _Intensity;
                half _Heat;
                float _Flow;
            CBUFFER_END

            // The quad is bigger than the column: lumps stick out, and the blunt end is torn.
            #define QUAD_LENGTH 1.3
            #define QUAD_WIDTH 2.2
            #define INSIDE_NOZZLE 0.08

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
                float radius = max(0.5 * length(float3(toWorld._m01, toWorld._m11, toWorld._m21)), 1e-4);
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
                float x = input.metres.x, y = input.metres.y;
                float along = max(x, 0.0) / len;                            // 0 at the nozzle, 1 at the end
                float gas = x - _Flow;                                      // the pattern streams back with the gas

                // The outline: straight sides that get lumpier with the distance. Lumps are as long as the column is thick.
                float lump = GasTurbulence(float2(gas / radius * 0.55, y > 0.0 ? 3.0 : 11.0)) - 0.5;
                float outline = radius * (1.0 + (0.12 + lump * 1.3) * _Billow * saturate(along * 2.5));
                float across = y / outline;                                 // -1 to 1 inside the column
                float inside = 1.0 - abs(across);
                if (inside <= 0.0) discard;

                // Where this pixel sits on the round outside.
                float angle = asin(clamp(across, -1.0, 1.0)) + _Flow * _Spin * 6.2832;
                float2 surface = float2(gas / radius * 0.5, angle * 1.15);
                float rolls = GasTurbulence(surface);
                float fine = GasNoise(surface * float2(3.2, 4.1) + 17.0);

                // Blunt: full thickness almost to the end, then torn off along the rolls instead of coming to a point.
                float torn = along + (rolls - 0.5) * 0.4 + across * across * 0.06;
                float body = smoothstep(1.0, 0.84, torn) * smoothstep(-INSIDE_NOZZLE, 0.0, x);
                float thickness = sqrt(saturate(1.0 - across * across));    // how much gas the eye looks through
                float dense = body * smoothstep(0.0, 0.3, thickness) * smoothstep(0.1, 0.5, rolls + 0.5 - 0.25 * along);

                // Burning: the cracks between the rolls, and everything close to the nozzle.
                float crack = 1.0 - smoothstep(0.0, 0.17, abs(rolls - 0.47 + (fine - 0.5) * 0.12));
                float nozzleFire = exp(-5.0 * along) * Sq(thickness);
                float temperature = crack * (0.75 - 0.5 * along) * (0.35 + 0.65 * thickness) + nozzleFire * (0.45 + 0.9 * fine)
                                  + (0.22 + 0.25 * _Heat) * thickness * rolls;
                temperature *= _Intensity * (1.0 + 0.2 * _Heat);

                // Darker towards the edges, like any round thing: without it the column looks like a flat strip.
                half3 colour = _SmokeColor.rgb * (0.5 + thickness)
                             + _GasColor.rgb * smoothstep(0.08, 0.75, temperature) * (0.25 + 0.75 * thickness)
                             + _HotColor.rgb * smoothstep(0.6, 1.4, temperature);
                clip(dense - 0.004);
                return half4(colour * dense, dense * _Cover);
            }
            ENDHLSL
        }
    }
}
