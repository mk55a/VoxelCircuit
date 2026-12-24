// The air that a boosting ship pushes aside: a small bow wave, round at the tip, that follows the nose and streams back
// along the hull. _Heat (0 to 1, set by BoostRam) makes it longer, turns its tip from cyan to white and adds a second,
// fainter wave in front. Worked out per pixel of a small square round the nose: no mesh, no particles, one draw call.
Shader "VoxelCircuit/Shock Cone"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.06, 0.8, 1.35, 1)
        [HDR] _HotColor ("Tip at full build-up", Color) = (1.6, 1.8, 1.9, 1)
        _Alpha ("Strength", Range(0, 1)) = 0.95
        _Thickness ("Thickness of the wave (m)", Range(0.01, 0.2)) = 0.045
        _Tip ("Tip ahead of the ship's centre (m, the nose ends at 1.1)", Float) = 1.3
        _NoseHeight ("Height of the nose (m from the ship's centre)", Float) = -0.1
        _Roundness ("Roundness of the tip (m, bigger = wider)", Range(0.03, 0.5)) = 0.15
        _Length ("Length at full build-up (m)", Range(0.2, 1.4)) = 1.05
        _Spacing ("Second wave ahead of the first (m)", Float) = 0.15
        _Glow ("Glow between wave and hull", Range(0, 1)) = 0.35
        _StreamSpeed ("Air streaming back (m per second)", Float) = 9

        [HideInInspector] _Heat ("Build-up", Range(0, 1)) = 1
        [HideInInspector] _Area ("Width, height, ahead (m), 1 = ship upright", Vector) = (1.9, 1.5, 0.75, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ShockCone"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "VapourNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _HotColor;
                half _Alpha;
                float _Thickness;
                float _Tip;
                float _NoseHeight;
                float _Roundness;
                float _Length;
                float _Spacing;
                float _Glow;
                float _StreamSpeed;
                float _Heat;
                float4 _Area;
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
                output.metres = input.positionOS.xy * _Area.xy + float2(_Area.z, 0.0);     // +x ahead, from the ship's centre
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.metres;
                float y = p.y - _NoseHeight * _Area.w;
                float time = fmod(_Time.y, 60.0);
                half4 result = 0;
                [unroll]
                for (int wave = 0; wave < 2; wave++)
                {
                    half shown = saturate(_Heat * 2.5 - wave * 1.2);             // the second wave comes later
                    float radius = _Roundness * (1.0 + 0.35 * wave);
                    float back = _Tip + wave * _Spacing - p.x;                  // metres behind this wave's tip
                    // Metres inside the curve back = y * y / (2 * radius); the root makes the line equally thick everywhere.
                    float slope = y / radius;
                    float inside = (back - 0.5 * y * slope) / sqrt(1.0 + slope * slope);
                    float reach = _Length * (0.45 + 0.55 * _Heat) * (1.0 - 0.2 * wave);
                    half fade = saturate(1.0 - back / reach);
                    // Sharp on the outside, where the wave hits still air, and soft on the inside. Thinner toward the end.
                    half edge = exp(-Sq(inside / (_Thickness * (0.35 + 0.65 * fade) * (inside < 0.0 ? 0.45 : 1.0))));
                    half glow = wave == 0 ? step(0.0, inside) * saturate(1.0 - inside / 0.18) * _Glow : 0.0;
                    // Thinner and denser air running back along the wave: calm at the tip, torn at the end.
                    float2 stream = float2((back - time * _StreamSpeed) * 2.2, inside * 14.0 + wave * 5.0 + step(0.0, y) * 9.0);
                    half air = lerp(1.0, smoothstep(0.25, 0.8, GasTurbulence(stream)), 0.35 + 0.6 * (1.0 - fade));
                    half alpha = saturate(edge + glow) * fade * air * shown * (wave == 0 ? 1.0 : 0.5);
                    half hot = edge * fade * fade * fade * _Heat * (wave == 0 ? 1.0 : 0.3);
                    if (alpha > result.a) result = half4(lerp(_Color.rgb, _HotColor.rgb, hot), alpha);
                }
                clip(result.a - 0.01);
                return half4(result.rgb, result.a * _Alpha);
            }
            ENDHLSL
        }
    }
}
