// The tunnel behind the main menu: rings of cubes coming toward the camera. The mesh is only a list of cubes with their
// place in the ring and the ring's number; where they are, which ones are missing and their colours is worked out here
// from _Travel (rings flown so far), so the whole tunnel is one draw call and no script moves a cube.
Shader "VoxelCircuit/Menu Tunnel"
{
    Properties
    {
        [Header(Colours)]
        _DarkA ("Most cubes", Color) = (0.165, 0.227, 0.42, 1)
        _DarkB ("Most cubes, other half", Color) = (0.2, 0.149, 0.353, 1)
        _Bright ("Bright cubes", Color) = (0.435, 0.89, 1, 1)
        _Accent ("Rare cubes", Color) = (0.839, 0.141, 0.47, 1)
        _Fog ("Colour they come out of", Color) = (0.173, 0.137, 0.314, 1)
        _BrightShare ("Share of bright cubes", Range(0, 1)) = 0.11
        _AccentShare ("Share of rare cubes", Range(0, 1)) = 0.04
        _Missing ("Share of missing cubes", Range(0, 1)) = 0.35

        [Header(Cubes)]
        _Size ("Width, thickness, length (m)", Vector) = (0.42, 0.14, 0.7, 0)
        _Spacing ("Rings apart (share of the first ring's distance)", Range(0.1, 1)) = 0.42
        _StreakLength ("Length while a level starts (m)", Range(1, 12)) = 8
        _Rings ("Rings in the mesh", Float) = 18

        [HideInInspector] _Travel ("Travel", Float) = 0
        [HideInInspector] _Turn ("Turn", Float) = 0
        [HideInInspector] _Streak ("Streak", Float) = 0
        [HideInInspector] _Radius ("Radius", Float) = 4.72
        [HideInInspector] _Distance ("Distance", Float) = 10
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Name "MenuTunnel"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkA;
                half4 _DarkB;
                half4 _Bright;
                half4 _Accent;
                half4 _Fog;
                half _BrightShare;
                half _AccentShare;
                half _Missing;
                float4 _Size;
                float _Spacing;
                float _StreakLength;
                float _Rings;
                float _Travel;
                float _Turn;
                float _Streak;
                float _Radius;
                float _Distance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;   // corner of a cube of size 1: x round the ring, y outward, z into the tunnel
                float3 normalOS : NORMAL;
                float2 place : TEXCOORD0;       // x = place in the ring (0 to 1), y = which ring
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
            };

            float2 Hash2(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.xx + q.yz) * q.zy);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float rings = input.place.y + 1.0 - frac(_Travel);             // how far this ring is, in rings
                float id = fmod(input.place.y + floor(_Travel), 1024.0);       // TunnelMotion.Repeat
                float2 random = Hash2(float2(input.place.x * 48.0 + 0.5, id + 7.0));
                float2 random2 = Hash2(float2(id + 91.0, input.place.x * 48.0 + 0.5));

                // Cubes grow out of the depth and shrink away at the dial's rim, so none pops in or crosses the words.
                float size = smoothstep(0.0, 0.7, rings) * saturate((_Rings - rings) / 3.0);
                size *= step(_Missing, random.x);
                float3 cube = _Size.xyz;
                cube = lerp(cube, float3(cube.xy * 0.55, _StreakLength), _Streak);
                float3 corner = input.positionOS.xyz * cube * size;

                float angle = input.place.x * TWO_PI - _Turn;                  // clockwise, like the words
                float2 outward, along;
                sincos(angle, outward.y, outward.x);
                along = float2(-outward.y, outward.x);
                float3 position = float3(outward * (_Radius + corner.y) + along * corner.x,
                    _Distance * (1.0 + _Spacing * rings) + corner.z + cube.z * size * 0.5);   // never nearer than its ring: inside the rim
                output.positionCS = TransformObjectToHClip(position);

                half3 color = random2.y < 0.5 ? _DarkA.rgb : _DarkB.rgb;
                if (random2.x < _BrightShare) color = _Bright.rgb;
                else if (random2.x < _BrightShare + _AccentShare) color = _Accent.rgb;
                color *= abs(input.normalOS.z) > 0.5 ? 1.0 : 0.72;             // the end facing us is the lightest side
                output.color = lerp(color, _Fog.rgb, saturate(rings / _Rings) * 0.75);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1.0);
            }
            ENDHLSL
        }
    }
}
