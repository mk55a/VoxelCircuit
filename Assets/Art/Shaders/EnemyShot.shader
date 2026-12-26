// An enemy shot: a ball of square cells with a hot middle, a dark edge (so it reads against lit windows) and a broken
// trail behind it. While charging it only grows; at the end of its range its cells drop out one by one. EnemyShot sets
// the hidden values. The quad is 4 x 6 radii, with the ball one radius ahead of its middle.
Shader "VoxelCircuit/Enemy Shot"
{
    Properties
    {
        [HDR] _CoreColor ("Core colour", Color) = (1.7, 2.2, 0.9, 1)
        [HDR] _BodyColor ("Body colour", Color) = (0.35, 1.35, 0.06, 1)
        _EdgeColor ("Edge colour", Color) = (0.01, 0.06, 0.03, 1)
        _CellSize ("Cell size (m)", Range(0.02, 0.3)) = 0.08
        _TrailOpacity ("Trail opacity", Range(0, 1)) = 0.8

        [HideInInspector] _Charge ("Charge (above 1 = flying)", Float) = 2
        [HideInInspector] _Fade ("Fade", Float) = 1
        [HideInInspector] _Radius ("Radius", Float) = 0.35
        [HideInInspector] _Seed ("Seed", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "EnemyShot"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _BodyColor;
                half4 _EdgeColor;
                float _CellSize;
                half _TrailOpacity;
                float _Charge;
                float _Fade;
                float _Radius;
                float _Seed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 metres : TEXCOORD0;      // from the ball's middle, y along its flight
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.metres = float2(input.positionOS.x * 4, input.positionOS.y * 6 - 1) * _Radius;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 id = floor(input.metres / _CellSize + 0.5);
                float2 cell = id * _CellSize;
                float radius = _Radius * lerp(0.25, 1, saturate(_Charge));
                float away = length(cell);
                float tick = floor(_Time.y * 14);
                float noise = Hash(id + 40 + _Seed);

                half core = step(away, radius * 0.45);
                half body = step(away, radius);
                half edge = step(away, radius + _CellSize);

                // Trail: narrower and thinner with distance, its cells changing as it flies.
                float behind = saturate(-cell.y / (_Radius * 4));
                float flicker = Hash(id + float2(90, 60 + tick * 3) + _Seed);
                half trail = step(1.5, _Charge) * step(cell.y, 0) * step(abs(cell.x), radius * (1 - behind) * 0.8) *
                             step(behind * 1.1, flicker) * _TrailOpacity * (1 - behind * 0.6);

                half3 color = lerp(_BodyColor.rgb, _EdgeColor.rgb, edge * (1 - body));
                color = lerp(color, _CoreColor.rgb, core);
                half alpha = max(edge, trail);
                alpha *= step(noise, _Fade * 1.02);
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
