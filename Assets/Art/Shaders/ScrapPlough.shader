// The scrap a boosting ship drags along: a few cubes of the enemies it rammed. The mesh always holds all of them; _Count says how
// many are there, the rest are shrunk to nothing. A new cube pops in a little too big and settles, and the pile rattles.
// Mesh (baked by the setup menu): the cube's centre in TEXCOORD0, its number in TEXCOORD1.x, its colour as vertex colour.
Shader "VoxelCircuit/Scrap Plough"
{
    Properties
    {
        _Rattle ("Rattle (m)", Range(0, 0.1)) = 0.02
        [HideInInspector] _Count ("Cubes shown", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "ScrapPlough"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Rattle;
                float _Count;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float3 centre : TEXCOORD0;
                float2 number : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                float age = _Count - input.number.x;                            // cubes that came after this one
                float size = saturate(age) * (1.0 + 0.6 * saturate(1.0 - (age - 1.0) / 4.0));
                float phase = fmod(_Time.y, 60.0) * 45.0 + input.number.x * 2.4;
                float3 rattle = float3(sin(phase), cos(phase * 1.3), 0.0) * _Rattle;
                float3 positionOS = input.centre + rattle + (input.positionOS.xyz - input.centre) * size;

                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                float nDotL = dot(TransformObjectToWorldNormal(input.normalOS), GetMainLight().direction);
                half band = nDotL > 0.45 ? 1 : nDotL > 0 ? 0.84 : 0.7;          // the bands of Gameplay Toon
                output.color = SRGBToLinear(input.color.rgb) * band;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
