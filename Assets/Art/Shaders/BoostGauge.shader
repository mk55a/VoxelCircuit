// The boost gauge: a thin half circle above the ship, in two quiet colours. Worked out per pixel from the distance to the
// centre, so it is smooth at any zoom. Drawn on top of everything: it also shows where the ship is. BoostGauge sets the
// hidden values every frame.
Shader "VoxelCircuit/Boost Gauge"
{
    Properties
    {
        _FillColor ("Boost left", Color) = (0.50, 0.87, 0.95, 0.65)
        _EmptyColor ("Boost used", Color) = (0.54, 0.51, 0.60, 0.45)
        _CreditColor ("On credit (dashes)", Color) = (1, 1, 1, 0.6)
        _Dashes ("Number of dashes on credit", Range(4, 40)) = 18

        [HideInInspector] _Fill ("Fill", Range(0, 1)) = 1
        [HideInInspector] _Credit ("Credit", Range(0, 1)) = 0
        [HideInInspector] _Radius ("Radius (m)", Float) = 2.3
        [HideInInspector] _Line ("Line (m)", Float) = 0.07
        [HideInInspector] _Size ("Quad (m)", Float) = 4.74
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }

        Pass
        {
            Name "BoostGauge"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FillColor;
                half4 _EmptyColor;
                half4 _CreditColor;
                float _Dashes;
                float _Fill;
                float _Credit;
                float _Radius;
                float _Line;
                float _Size;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 metres : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.metres = input.positionOS.xy * _Size;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.metres;
                float distance = length(p);
                float pixel = max(fwidth(p.x), fwidth(p.y));                    // metres per pixel
                float inLine = saturate((_Line * 0.5 - abs(distance - _Radius)) / pixel + 0.5);
                float shape = inLine * saturate(p.y / pixel + 0.5);             // the upper half only
                clip(shape - 0.004);

                float along = 1.0 - atan2(max(p.y, 0.0), p.x) / PI;             // 0 at the left end, 1 at the right end
                float soft = pixel / (PI * _Radius);
                half left = saturate((_Fill - along) / soft + 0.5) * step(0.0001, _Fill);
                half4 colour = lerp(_EmptyColor, _FillColor, left);
                half dash = step(frac(along * _Dashes), 0.55);
                colour = lerp(colour, half4(_CreditColor.rgb, _CreditColor.a * dash), _Credit);
                return half4(colour.rgb, colour.a * shape);
            }
            ENDHLSL
        }
    }
}
