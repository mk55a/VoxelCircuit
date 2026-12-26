// The dark behind the menu's tunnel: a round glow in the tunnel's middle that fades to almost black.
Shader "VoxelCircuit/Menu Backdrop"
{
    Properties
    {
        _Middle ("Middle", Color) = (0.173, 0.137, 0.314, 1)
        _Half ("Halfway", Color) = (0.098, 0.078, 0.188, 1)
        _Edge ("Edge", Color) = (0.043, 0.047, 0.094, 1)
        _GlowRadius ("Radius of the glow (share of the quad's size)", Range(0.01, 1)) = 0.23
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Background" }

        Pass
        {
            Name "MenuBackdrop"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Middle;
                half4 _Half;
                half4 _Edge;
                float _GlowRadius;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.place = positionOS.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float r = saturate(length(input.place) / _GlowRadius);
                float3 color = r < 0.48 ? lerp(_Middle.rgb, _Half.rgb, r / 0.48) : lerp(_Half.rgb, _Edge.rgb, (r - 0.48) / 0.52);
                // A dark, wide gradient shows as steps on an 8-bit screen; a little noise hides them.
                float noise = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                return half4(max(0.0, color + noise * 0.0012), 1.0);
            }
            ENDHLSL
        }
    }
}
