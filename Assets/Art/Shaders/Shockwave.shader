// Shockwave: a front of plasma, the same gas as the ship's bullets. A thin hot edge runs through the air and leaves torn
// threads of gas behind, which hang where they are, cool from cyan to deep blue and fade.
// Draws one half of the expanding ring (o -> O -> "( )"); see ShockwaveCommon.hlsl for the shape. ShockwaveEmitter sets the
// shape values, _Fade and _Intensity (brightness over time, peaking at the release) per renderer.
Shader "VoxelCircuit/Shockwave"
{
    Properties
    {
        [Header(Edge)]
        [HDR] _CoreColor ("Edge Colour", Color) = (0.45, 1.35, 2.0, 1)
        _EdgeWidth ("Edge Width (metres)", Range(0.02, 0.4)) = 0.3
        _EdgeGlow ("Edge Glow Reach (metres)", Range(0.02, 0.3)) = 0.3
        _HotLength ("Hot Gas Behind The Edge (metres)", Range(0.1, 6)) = 4
        [Header(Gas)]
        [HDR] _PlasmaColor ("Hot Gas Colour", Color) = (0.06, 0.8, 1.7, 1)
        [HDR] _VapourColor ("Cooled Gas Colour", Color) = (0.03, 0.2, 0.75, 1)
        _VapourAmount ("Gas Brightness", Range(0, 2)) = 0.85
        [Header(Brightness)]
        _GlowResponse ("Response To Glow Over Time (lower = calmer peak)", Range(0.1, 1)) = 0.45

        [Header(Set By ShockwaveEmitter)]
        _Fade ("Fade", Range(0, 1)) = 1
        _Intensity ("Intensity", Float) = 1
        _FrontDistance ("Front Distance", Float) = 3
        _CurveDepth ("Curve Depth", Float) = 3
        _ReachUp ("Reach Above The Centre", Float) = 3
        _ReachDown ("Reach Below The Centre", Float) = 3
        _TrailLength ("Trail Length", Float) = 14
        _SurfaceRadius ("Surface Radius", Float) = 60
        _Margin ("Margin Round The Ring", Float) = 1.5
        _Side ("Side (1 right, -1 left)", Float) = 1
        _ClipBottom ("Clip Bottom", Float) = -100
        _ClipTop ("Clip Top", Float) = 100
    }

    SubShader
    {
        // One step after the heat haze, so the glow is drawn over the bent scene.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+1" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Shockwave"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShockwaveCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _PlasmaColor;
                half4 _VapourColor;
                float _EdgeWidth;
                float _EdgeGlow;
                float _HotLength;
                half _VapourAmount;
                half _GlowResponse;
                half _Fade;
                half _Intensity;
                float _FrontDistance;
                float _CurveDepth;
                float _ReachUp;
                float _ReachDown;
                float _TrailLength;
                float _SurfaceRadius;
                float _Margin;
                float _Side;
                float _ClipBottom;
                float _ClipTop;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;      // xy = place on the wall, z = world height
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                float2 at;
                float3 positionWS = ShockwaveStripWS(positionOS.xyz, _FrontDistance, _CurveDepth, float2(_ReachUp, _ReachDown), _TrailLength,
                    _SurfaceRadius, _Margin, at);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.at = float3(at, positionWS.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half visible = ShockwaveClip(input.at.z, _ClipBottom, _ClipTop) * _Fade;
                // World height, so that the borders are found with it too.
                float2 air = float2(input.at.x * _Side, input.at.z);
                float2 normal;
                float behind = ShockwaveBehindUneven(input.at.xy, air, _FrontDistance, _CurveDepth, float2(_ReachUp, _ReachDown),
                    _ClipBottom, _ClipTop, normal);
                float time = _Time.y;

                // The edge: a thin line, sharp in front and a little softer behind, with a glow around it.
                float across = behind / (behind < 0.0 ? _EdgeWidth * 0.35 : _EdgeWidth);
                float edge = exp(-across * across);
                float glow = exp(-abs(behind) / _EdgeGlow);
                float uneven = 0.5 + 0.8 * GasTurbulence(air * 1.7 + float2(time * 0.2, 9.0));
                half3 color = (_CoreColor.rgb * edge * 0.7 + _PlasmaColor.rgb * glow * 0.35) * uneven;

                // The gas: threads drawn out along the way the front ran. The older they are, the more they tear.
                float age = saturate(behind / min(_TrailLength, _FrontDistance * 0.95));
                float2 swirl = float2(GasNoise(air * 0.8 + time * 0.5), GasNoise(air * 0.8 + 31.0 - time * 0.4)) - 0.5;
                float2 p = air + swirl * 1.6;
                float threads = GasTurbulence(float2(p.x * 0.55, p.y * 1.7) + 3.0) * 0.45
                              + GasTurbulence(p * 1.1 - time * 0.15) * 0.2
                              + GasTurbulence(float2(p.x * 1.6, p.y * 4.0) + swirl * 2.0) * 0.35;
                float gas = step(0.0, behind) * (1.0 - age) * (1.0 - age)
                          * smoothstep(0.38 + 0.26 * age, 0.64 + 0.22 * age, threads);
                float heat = saturate(1.15 - behind / _HotLength) * saturate(0.5 + threads);
                color += (lerp(_VapourColor.rgb, _PlasmaColor.rgb, smoothstep(0.1, 0.7, heat))
                          + _CoreColor.rgb * smoothstep(0.72, 1.05, heat) * 0.7) * gas * _VapourAmount;

                half power = pow(max(_Intensity, 0.0), _GlowResponse);
                return half4(color * power * visible, gas * 0.25 * visible);
            }
            ENDHLSL
        }
    }
}
