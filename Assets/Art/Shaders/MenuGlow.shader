<<<<<<< HEAD
// A soft light behind the main menu's voxel helix: a quad facing the camera, glowing in the middle and fading to
// nothing at its edges. Added as light (no sorting problems, never darkens), so it brightens the helix's surroundings
// without hiding anything. The cubes in front of it are opaque, so they draw over it.
=======
// A soft round light, used for the engine of the ship in the main menu: a quad that glows in the middle and fades to
// nothing at its edges. Added as light (no sorting problems, never darkens), so it brightens what is behind it
// without hiding anything.
>>>>>>> juice
Shader "VoxelCircuit/Menu Glow"
{
    Properties
    {
        [HDR] _Color ("Glow colour", Color) = (0.12, 0.42, 0.55, 1)
        _Falloff ("Falloff (higher = tighter glow)", Range(0.5, 8)) = 2.2
        _Steps ("Colour steps (0 = smooth, else voxel-style bands)", Range(0, 12)) = 0
        _Squash ("Width / height (below 1 = a tall glow)", Range(0.2, 2)) = 0.7
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" "IgnoreProjector" = "True" }

        Pass
        {
            Name "MenuGlow"
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Falloff;
                half _Steps;
                half _Squash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2.0;           // -1..1 across the quad
                p.x /= _Squash;
                half glow = pow(saturate(1.0 - length(p)), _Falloff);
                if (_Steps >= 1.0) glow = floor(glow * _Steps) / _Steps;
                return half4(_Color.rgb * glow, 0.0);
            }
            ENDHLSL
        }
    }
}
