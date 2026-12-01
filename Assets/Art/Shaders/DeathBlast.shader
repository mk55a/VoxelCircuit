// The player's death explosion for VoxelCircuit: a yellow fireball. A sphere is pushed in and out by animated 3D noise
// so it is never a clean ball, coloured hot white-yellow in the middle and orange at the rim in a few flat bands
// (voxel style), and burned away by the same noise as it fades. Added as light, so it glows over everything and needs
// no sorting. PlayerDeathSequence drives _Heat (brightness) and _Fade (0 = solid, 1 = gone) per frame.
Shader "VoxelCircuit/Death Blast"
{
    Properties
    {
        [HDR] _CoreColor ("Core colour", Color) = (1.5, 1.1, 0.25, 1)
        [HDR] _RimColor ("Rim colour", Color) = (1.2, 0.38, 0.04, 1)
        _Bands ("Colour bands (flat steps)", Range(1, 8)) = 4
        _NoiseScale ("Lumpiness (noise size)", Float) = 1.6
        _Displace ("Lump height (fraction of radius)", Range(0, 0.6)) = 0.28
        _FlowSpeed ("Boil speed", Float) = 1.5
        _Heat ("Heat (set by script)", Float) = 1
        _Fade ("Fade (set by script)", Range(0, 1)) = 0
        _Seed ("Seed (set by script)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "DeathBlast"
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _RimColor;
                half _Bands;
                float _NoiseScale;
                float _Displace;
                float _FlowSpeed;
                half _Heat;
                half _Fade;
                float _Seed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float noise : TEXCOORD2;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            // Smooth value noise, 0..1.
            float Noise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i + float3(0, 0, 0)), Hash(i + float3(1, 0, 0)), f.x),
                                 lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                                 lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Lumps(float3 direction)
            {
                float3 p = direction * _NoiseScale + _Seed + float3(0, _Time.y * _FlowSpeed, 0);
                return Noise(p) * 0.65 + Noise(p * 2.3 + 7.1) * 0.35;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 direction = normalize(input.positionOS.xyz);
                float n = Lumps(direction);
                // The Unity sphere mesh has radius 0.5: push each point out or in along its direction.
                float3 positionOS = direction * 0.5 * (1.0 + (n - 0.5) * 2.0 * _Displace);
                float3 positionWS = TransformObjectToWorld(positionOS);
                output.positionHCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceNormalizeViewDir(positionWS);
                output.noise = n;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Burn away: lumps whose noise is below the fade threshold disappear first.
                clip(input.noise - _Fade * 0.75);
                half facing = saturate(dot(normalize(input.normalWS), input.viewWS));
                half t = saturate(facing * 0.8 + input.noise * 0.4);
                t = floor(t * _Bands) / max(1.0, _Bands - 1.0);   // flat colour steps, voxel style
                half3 colour = lerp(_RimColor.rgb, _CoreColor.rgb, saturate(t));
                return half4(colour * _Heat * (1.0 - _Fade), 1.0);
            }
            ENDHLSL
        }
    }
}
