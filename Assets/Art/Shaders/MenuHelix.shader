// The main menu's voxel double helix. The mesh (built once by Cylinder Shooter > UI > Build Menu Helix) holds a few
// hundred cubes; each vertex carries its corner offset (position, -0.5..0.5) and its cube's data:
//   uv0 = (kind, strand)   kind 0 = strand cube, 1 = rung cube, 2 = stray cube
//   uv1 = (phase, extra)   phase 0..1 = where along the climb it starts; extra = rung position or stray seed
// Everything moves here, from time alone: cubes rise up the two twisted strands and wrap round at the top, shrink in
// at the bottom and out at the top, rungs join the strands, strays drift away and back. One draw call, no script.
Shader "VoxelCircuit/Menu Helix"
{
    Properties
    {
        [Header(Shape)]
        _Radius ("Strand radius (m)", Float) = 5
        _Height ("Height (m)", Float) = 11
        _Twist ("Twist (radians per metre)", Float) = 0.55
        _CubeSize ("Cube size (m)", Float) = 0.42
        _RungScale ("Rung cube size (x cube size)", Range(0, 2)) = 0.7
        _StrayScale ("Stray cube size (x cube size)", Range(0, 2)) = 0.6
        [Header(Motion)]
        _RiseSpeed ("Rise speed (helix heights per second)", Float) = 0.035
        _Spin ("Extra spin (radians per second)", Float) = 0.12
        _EdgeFade ("Shrink in and out at the ends (fraction of height)", Range(0.01, 0.5)) = 0.12
        _StrayDrift ("Stray drift (m out from the strand)", Float) = 1.6
        _StrayPulse ("Stray break-off and rejoin speed", Float) = 0.8
        [Header(Look)]
        [HDR] _StrandA ("Strand A", Color) = (0.0, 0.9, 1.0, 1)
        [HDR] _StrandB ("Strand B", Color) = (0.29, 0.83, 0.94, 1)
        [HDR] _Rung ("Rungs", Color) = (1.0, 0.86, 0.47, 1)
        [HDR] _Stray ("Strays", Color) = (0.62, 0.93, 1.0, 1)
        _Shade ("Shadow side brightness", Range(0, 1)) = 0.45
        _Brightness ("Brightness", Range(0, 2)) = 0.7
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "MenuHelix"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Radius;
                float _Height;
                float _Twist;
                float _CubeSize;
                float _RungScale;
                float _StrayScale;
                float _RiseSpeed;
                float _Spin;
                float _EdgeFade;
                float _StrayDrift;
                float _StrayPulse;
                half4 _StrandA;
                half4 _StrandB;
                half4 _Rung;
                half4 _Stray;
                half _Shade;
                half _Brightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 kindStrand : TEXCOORD0;
                float2 phaseExtra : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half3 colour : COLOR;
                float3 normalWS : TEXCOORD0;
            };

            float3 StrandPoint(float y, float strand, float spin)
            {
                float a = y * _Twist + spin + strand * PI;
                return float3(cos(a) * _Radius, y, sin(a) * _Radius);
            }

            Varyings Vert(Attributes input)
            {
                float t = _Time.y;
                float kind = input.kindStrand.x;
                float strand = input.kindStrand.y;
                float extra = input.phaseExtra.y;
                float f = frac(input.phaseExtra.x + t * _RiseSpeed);   // 0 at the bottom, 1 at the top, wraps
                float y = (f - 0.5) * _Height;
                float spin = t * _Spin;

                float3 centre;
                float size = _CubeSize;
                half3 colour;
                if (kind < 0.5)                         // strand cube
                {
                    centre = StrandPoint(y, strand, spin);
                    colour = strand < 0.5 ? _StrandA.rgb : _StrandB.rgb;
                }
                else if (kind < 1.5)                    // rung cube, between the two strands
                {
                    centre = lerp(StrandPoint(y, 0, spin), StrandPoint(y, 1, spin), extra);
                    size *= _RungScale;
                    colour = _Rung.rgb;
                }
                else                                    // stray: breaks off the strand and drifts back
                {
                    float away = 0.5 + 0.5 * sin(t * _StrayPulse + extra * 6.2832);
                    float a = y * _Twist + spin + strand * PI + (extra - 0.5) * 0.8 + sin(t * 0.7 + extra * 20.0) * 0.3;
                    float r = _Radius + away * _StrayDrift;
                    centre = float3(cos(a) * r, y + sin(t * 1.3 + extra * 30.0) * 0.4 * away, sin(a) * r);
                    size *= _StrayScale * (1.0 - 0.4 * away);
                    colour = _Stray.rgb;
                }

                // Shrink in at the bottom and out at the top, so the endless stream has no hard ends.
                size *= smoothstep(0.0, _EdgeFade, f) * smoothstep(1.0, 1.0 - _EdgeFade, f);

                float3 positionOS = centre + input.positionOS.xyz * size;
                Varyings output;
                output.positionHCS = TransformObjectToHClip(positionOS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.colour = colour;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Two flat light bands (voxel style), lit from above-front.
                half lit = saturate(dot(normalize(input.normalWS), normalize(half3(0.3, 0.8, 0.5))));
                half band = lit > 0.35 ? 1.0 : _Shade;
                return half4(input.colour * band * _Brightness, 1.0);
            }
            ENDHLSL
        }
    }
}
