// The player's shield for VoxelCircuit: a round bubble of light. Nearly clear in the middle, so the ship stays readable,
// and bright at the edge, in flat steps and small blocks (voxel style). A light band runs over it so it looks alive.
// Added as light, so it needs no sorting. PlayerShield drives _Strength (blinking) per frame.
Shader "VoxelCircuit/Shield"
{
    Properties
    {
        [HDR] _RimColor ("Edge colour", Color) = (0.25, 1.05, 1.4, 1)
        [HDR] _FillColor ("Middle colour", Color) = (0.005, 0.03, 0.045, 1)
        _RimPower ("Edge thinness", Range(1, 12)) = 6
        _Bands ("Brightness steps", Range(2, 8)) = 5
        _Blocks ("Blocks across", Range(6, 40)) = 18
        _Flicker ("Difference between blocks", Range(0, 1)) = 0.35
        _SweepColor ("Moving band colour", Color) = (0.05, 0.2, 0.27, 1)
        _SweepSpeed ("Moving band, crossings per second", Float) = 0.6
        _Strength ("Strength (set by script)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Shield"
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                half4 _FillColor;
                half _RimPower;
                half _Bands;
                float _Blocks;
                half _Flicker;
                half4 _SweepColor;
                float _SweepSpeed;
                half _Strength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The bubble always faces the camera (object z), so blocks in x and y are square on screen.
                float2 across = input.positionOS.xy * 2.0;                      // -1..1 across the bubble
                float2 cell = floor(across * _Blocks * 0.5);
                float2 centre = (cell + 0.5) / (_Blocks * 0.5);
                half edge = pow(saturate(length(centre)), _RimPower);
                half noise = Hash(cell + floor(fmod(_Time.y, 60.0) * 6.0) * 7.0);
                edge = saturate(edge * (1.0 - _Flicker * noise));
                edge = floor(edge * _Bands + 0.5) / _Bands;

                half sweep = frac(_Time.y * _SweepSpeed) * 3.0 - 1.5;
                half band = step(abs(centre.y + centre.x * 0.5 - sweep), 0.14);
                half3 colour = _FillColor.rgb + _RimColor.rgb * edge * edge + _SweepColor.rgb * band;
                return half4(colour * _Strength, 1.0);
            }
            ENDHLSL
        }
    }
}
