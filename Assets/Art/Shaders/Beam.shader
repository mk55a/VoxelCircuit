// A constant upright energy beam (the Lancer's), drawn on one quad that always turns to face the camera. Everything is
// made of square cells, like the rest of the game: a hot core, a body exactly as wide as the deadly line, and loose
// cubes carried up beside it. While charging it is only a thin blinking line. BeamEffect sets the hidden values.
Shader "VoxelCircuit/Beam"
{
    Properties
    {
        [HDR] _CoreColor ("Core colour", Color) = (2.2, 0.75, 1.3, 1)
        [HDR] _BodyColor ("Body colour", Color) = (1.5, 0.05, 0.42, 1)
        [HDR] _WarningColor ("Warning colour", Color) = (1.3, 0.12, 0.45, 1)
        [HDR] _GlowColor ("Glow colour (beside the beam)", Color) = (1.2, 0.05, 0.35, 1)
        _GlowOpacity ("Glow strength", Range(0, 1)) = 0
        _CoreShare ("Core width, as a share of the beam", Range(0, 1)) = 0.5
        _InnerBlend ("Blend between core and body", Range(0, 1)) = 0
        _CellSize ("Cell size (m)", Range(0.02, 0.5)) = 0.1
        _RiseSpeed ("Cells rise at (m/s)", Range(0, 60)) = 18
        _LooseCells ("Share of loose cubes beside it", Range(0, 1)) = 0.3
        _BodyOpacity ("Body opacity", Range(0, 1)) = 0.8
        _WarningOpacity ("Warning line opacity", Range(0, 1)) = 0.75

        [HideInInspector] _Firing ("Firing", Float) = 1
        [HideInInspector] _Blink ("Blink", Float) = 1
        [HideInInspector] _Length ("Length", Float) = 12
        [HideInInspector] _Reach ("Reach", Float) = 12
        [HideInInspector] _Width ("Drawn width", Float) = 2
        [HideInInspector] _HalfWidth ("Half width", Float) = 0.25
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Beam"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _BodyColor;
                half4 _WarningColor;
                half4 _GlowColor;
                half _GlowOpacity;
                half _CoreShare;
                half _InnerBlend;
                float _CellSize;
                float _RiseSpeed;
                half _LooseCells;
                half _BodyOpacity;
                half _WarningOpacity;
                float _Firing;
                float _Blink;
                float _Length;
                float _Reach;
                float _Width;
                float _HalfWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 metres : TEXCOORD0;      // x from the beam's middle, y up from the muzzle
                half fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // Turned round the vertical axis towards the camera, so it is as wide at the screen edge as in the middle.
                float3 middle = TransformObjectToWorld(float3(0, input.positionOS.y, 0));
                float3 toCamera = _WorldSpaceCameraPos - middle;
                float3 across = normalize(cross(float3(0, 1, 0), float3(toCamera.x, 0, toCamera.z)));
                float3 positionWS = middle + across * (input.positionOS.x * _Width);
                output.positionHCS = TransformWorldToHClip(positionWS);
                output.metres = float2(input.positionOS.x * _Width, (input.positionOS.y + 0.5) * _Length);
                output.fogFactor = ComputeFogFactor(output.positionHCS.z);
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
                clip(_Reach - input.metres.y);

                float column = floor(input.metres.x / _CellSize + 0.5);      // column 0 sits on the middle
                float across = abs(column) * _CellSize;

                // Charging: one column of rising dashes, blinking.
                float dash = step(frac(input.metres.y / (_CellSize * 8) - _Time.y * 2), 0.6);
                half warning = step(across, 0.01) * dash * lerp(0.25, 1, _Blink) * _WarningOpacity;

                // Firing. Rows are steps of one cell that travel up; the hash wraps so it stays exact in long runs.
                float row = floor((input.metres.y - frac(_Time.y / 64) * 64 * _RiseSpeed) / _CellSize);
                float noise = Hash(float2(column + 17, fmod(abs(row), 997)));
                // Where it hits the barrier at the top, it spreads out in steps.
                float splash = ceil(saturate(1 - (_Length - input.metres.y) / 0.6) * 3) * _CellSize * step(_Length - 0.01, _Reach);
                half core = step(across, _HalfWidth * _CoreShare + splash * 0.5);
                half inner = step(across, _HalfWidth * _CoreShare + splash * 0.5 + _CellSize) * _InnerBlend;
                half body = step(across, _HalfWidth + splash);
                float outside = saturate((across - _HalfWidth) / max(_Width * 0.5 - _HalfWidth, 0.01));
                half loose = (1 - body) * step(noise, _LooseCells * (1 - outside) * (1 - outside));

                half bodyLight = lerp(0.75, 1.15, step(0.6, noise));
                half3 color = lerp(_BodyColor.rgb * bodyLight, _CoreColor.rgb, max(core, inner));
                half alpha = max(max(core, body * _BodyOpacity), loose * 0.8);

                color = lerp(_WarningColor.rgb, color, _Firing);
                alpha = lerp(warning, alpha, _Firing);
                // Glow: only adds light (it hides nothing), in steps like everything else.
                half3 glow = _GlowColor.rgb * (floor((1 - outside) * (1 - outside) * 6 + 0.4) / 6 * (1 - body) * _GlowOpacity * _Firing);
                half haze = 1;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                haze = saturate(ComputeFogIntensity(input.fogFactor));      // far beams sink into the haze
                #endif
                return half4((color * alpha + glow * (1 - alpha)) * haze, alpha * haze);
            }
            ENDHLSL
        }
    }
}
