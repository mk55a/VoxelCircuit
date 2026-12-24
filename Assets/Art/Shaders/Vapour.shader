// Gas left behind in the air (VapourTrailRenderer): long threads and torn lumps that belong to the gas, because the pattern
// is counted in the metres flown when it was made. It glows while it is hot, turns to pale vapour and falls apart with age.
// Mesh data (TEXCOORD0): across (-1 to 1), age (0 to 1), metres flown, strength.
Shader "VoxelCircuit/Vapour"
{
    Properties
    {
        [HDR] _HotColor ("Hot gas", Color) = (0.02, 0.26, 0.9, 1)
        [HDR] _SourceColor ("Extra light where it comes out (black = none)", Color) = (0, 0, 0, 1)
        [HDR] _ColdColor ("Cooled vapour", Color) = (0.3, 0.4, 0.56, 1)
        _Opacity ("Strength", Range(0, 1)) = 0.5
        _Cover ("Covers what is behind it (0 = pure light, 1 = smoke)", Range(0, 1)) = 0.45
        _Threads ("Threads across", Range(0, 12)) = 5
        _Lumps ("Torn into lumps", Range(0, 1)) = 0.95
        _Cooling ("Glow gone after this part of its life", Range(0.05, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Vapour"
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
                half4 _HotColor;
                half4 _SourceColor;
                half4 _ColdColor;
                half _Opacity;
                half _Cover;
                float _Threads;
                half _Lumps;
                half _Cooling;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 data : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 data : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.data = input.data;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float across = input.data.x, age = input.data.y, metres = input.data.z;
                half strength = input.data.w;

                // The older the gas, the more its edge is pushed in and out.
                across += (GasNoise(float2(metres * 0.7, age * 2.0)) - 0.5) * 0.9 * age;
                float threads = GasNoise(float2(metres * 0.35, across * _Threads + 2.0)) * 0.6
                              + GasNoise(float2(metres * 0.9 + 4.0, across * _Threads * 1.8)) * 0.4;
                float lumps = GasTurbulence(float2(metres * 1.1, across * 1.6 + age * 1.5));
                float gas = lerp(1.0, smoothstep(0.36, 0.78, 0.5 * threads + 0.5 * lumps + 0.12 * (1.0 - age)), _Lumps);

                // Thin at the edge, and thinner as it spreads.
                half soft = exp(-2.6 * across * across) * (1.0 - smoothstep(0.75, 1.0, abs(across)));
                half fade = (1.0 - age) * (1.0 - age);
                half amount = gas * soft * fade * strength * _Opacity;
                clip(amount - 0.004);

                half hot = saturate(1.0 - age / _Cooling);
                half3 colour = lerp(_ColdColor.rgb, _HotColor.rgb, hot) + _SourceColor.rgb * saturate(1.0 - age * 5.0);
                return half4(colour * amount, amount * _Cover * (1.0 - 0.7 * hot));
            }
            ENDHLSL
        }
    }
}
