// The top border of the flight area, drawn on a CylinderBand wall: a faint dotted line all the way round, and a patch of
// square cells above the ship, only visible while the ship is close (_Reveal, set by BorderField). Added as light, so it
// never darkens the sky. Only the side facing the camera is drawn, so the far side of the arena stays open.
Shader "VoxelCircuit/Border Field"
{
    Properties
    {
        _Color ("Colour", Color) = (0.84, 0.89, 1, 1)
        _CellSize ("Cell size (m)", Range(0.1, 2)) = 0.5
        _PatchOpacity ("Patch strength", Range(0, 1)) = 0.8
        _FilledCells ("Share of filled cells", Range(0, 1)) = 0.22
        _Flicker ("Filled cells change (times per second)", Range(0, 20)) = 5
        _LineOpacity ("Line strength", Range(0, 1)) = 0.22
        _LineNearOpacity ("Line strength near the ship, added", Range(0, 1)) = 0.35
        _LineThickness ("Line thickness (m)", Range(0.01, 0.5)) = 0.07
        _LineViewDistance ("Line fades out this far from the ship (m)", Range(5, 90)) = 40

        [HideInInspector] _ShipAngle ("Ship angle", Float) = 0
        [HideInInspector] _Reveal ("Reveal", Float) = 0
        [HideInInspector] _LineHeight ("Line height", Float) = 6.9
        [HideInInspector] _Radius ("Radius", Float) = 60
        [HideInInspector] _PatchReach ("Patch reach", Float) = 4.3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "BorderField"
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _CellSize;
                half _PatchOpacity;
                half _FilledCells;
                float _Flicker;
                half _LineOpacity;
                half _LineNearOpacity;
                float _LineThickness;
                float _LineViewDistance;
                float _ShipAngle;
                float _Reveal;
                float _LineHeight;
                float _Radius;
                float _PatchReach;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // Metres round the ring from the ship to an angle, the short way (works across the seam).
            float ArcFromShip(float angle)
            {
                float turns = (angle - _ShipAngle) / TWO_PI;
                return (turns - round(turns)) * TWO_PI * _Radius;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float angle = atan2(input.positionWS.x, input.positionWS.z);
                float pixel = max(length(fwidth(input.positionWS)), 1e-4);

                // A whole number of cells fits round the ring, so there is no cut cell at the seam.
                float cells = max(1, round(TWO_PI * _Radius / _CellSize));
                float2 cell = float2(angle / TWO_PI * cells, (input.positionWS.y - _LineHeight) / _CellSize);
                float2 id = floor(cell);
                float2 inside = abs(frac(cell) - 0.5);
                float edge = max(inside.x, inside.y);
                float soft = pixel / _CellSize;

                // The patch: brightness is decided per cell, in steps, so it stays blocky.
                float2 fromShip = float2(ArcFromShip((id.x + 0.5) / cells * TWO_PI) * 0.8, (id.y + 0.5) * _CellSize * 1.35);
                float strength = saturate(1 - length(fromShip) / max(_PatchReach, 0.01));
                strength = ceil(strength * 5) / 5 * saturate(_Reveal);
                float outer = 1 - smoothstep(0.45 - soft, 0.45 + soft, edge);
                float inner = 1 - smoothstep(0.37 - soft, 0.37 + soft, edge);
                float filled = step(Hash(float3(id, floor(_Time.y * _Flicker))), _FilledCells);
                float patch = strength * (outer - inner + inner * filled * 0.5) * _PatchOpacity;

                // The dotted line, one dash per 0.75 m.
                float dashes = max(1, round(TWO_PI * _Radius / 0.75));
                float dash = step(frac(angle / TWO_PI * dashes), 0.3);
                float height = input.positionWS.y - _LineHeight;
                float arc = abs(ArcFromShip(angle));
                float lit = _LineOpacity + _LineNearOpacity * saturate(_Reveal) * saturate(1 - arc / 7);
                float dotted = dash * step(height, _LineThickness) * lit * saturate(1 - arc / _LineViewDistance);

                return half4(_Color.rgb, saturate(max(patch, dotted)) * _Color.a);
            }
            ENDHLSL
        }
    }
}
