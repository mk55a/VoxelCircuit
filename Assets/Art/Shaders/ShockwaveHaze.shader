// Heat haze for the shockwave: bends the light of whatever is behind the wave (enemies, buildings) by sampling a copy of the
// scene a little to the side. Air squeezed together at the front bends light one way, the thin air right behind it the other
// way, and further back it only shimmers. Same strip and ring shape as VoxelCircuit/Shockwave, as a child of the plasma
// object. The scene copy (Opaque Texture) is requested by ShockwaveScreenEffects only while a wave runs.
// Note: the copy holds opaque objects only, so transparent things behind the haze (glass, clouds) are not bent.
Shader "VoxelCircuit/Shockwave Haze"
{
    Properties
    {
        _Strength ("Bend At The Front (fraction of the screen height)", Range(0, 0.08)) = 0.038
        _Shimmer ("Shimmer Behind It (fraction of the screen height)", Range(0, 0.05)) = 0.012
        _ShimmerLength ("Shimmer Length (metres)", Range(0.1, 20)) = 7

        [Header(Set By ShockwaveEmitter)]
        _Fade ("Fade", Range(0, 1)) = 1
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
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ShockwaveHaze"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "ShockwaveCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength;
                float _Shimmer;
                float _ShimmerLength;
                half _Fade;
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
                // World height, so that the borders are found with it too.
                float2 air = float2(input.at.x * _Side, input.at.z);
                float2 normal;
                float behind = ShockwaveBehindUneven(input.at.xy, air, _FrontDistance, _CurveDepth, float2(_ReachUp, _ReachDown),
                    _ClipBottom, _ClipTop, normal);

                float squeezed = (behind - 0.35) / 0.45;
                float thinned = behind - 1.9;
                float bend = exp(-squeezed * squeezed) - 0.55 * exp(-thinned * thinned);
                float restless = saturate(1.0 - behind / _ShimmerLength) * step(0.0, behind);
                float2 shimmer = float2(GasNoise(air * 1.3 + _Time.y), GasNoise(air * 1.3 + 40.0 - _Time.y)) - 0.5;

                // Travel direction to screen direction: the right half runs to screen-right, the left half to screen-left.
                float2 offset = -normal * float2(_Side, 1.0) * bend * _Strength + shimmer * restless * _Shimmer;
                offset *= ShockwaveClip(input.at.z, _ClipBottom, _ClipTop) * _Fade;
                offset.x *= _ScaledScreenParams.y / _ScaledScreenParams.x;

                float2 screenUV = input.positionCS.xy / _ScaledScreenParams.xy;
                return half4(SampleSceneColor(screenUV + offset), saturate(length(offset) * 220.0));
            }
            ENDHLSL
        }
    }
}
