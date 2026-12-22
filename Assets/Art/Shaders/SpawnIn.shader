// An enemy forming out of its own cubes. Every cube starts somewhere in a small ball round the enemy, glowing, and
// swirls to its own place; when the last one lands the model flashes and the real enemy takes over. All the movement
// is worked out here from one number, _Progress, which SpawnInEffect sets.
// Mesh: every visible cube of the model, with its centre in TEXCOORD0 and its palette colour as vertex colour.
Shader "VoxelCircuit/Spawn In"
{
    Properties
    {
        [HDR] _GlowColor ("Glow colour", Color) = (2.2, 0.35, 1.1, 1)
        [HDR] _FlashColor ("Flash when formed", Color) = (1.7, 0.75, 1.25, 1)
        _GatherRadius ("Ball the cubes start in (m)", Range(0.5, 5)) = 1.9
        _Swirl ("Swirl (turns)", Range(0, 2)) = 0.35
        _Spread ("How unevenly cubes start (0 = all at once)", Range(0, 0.9)) = 0.45

        [HideInInspector] _Progress ("Progress", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "SpawnIn"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                half4 _FlashColor;
                float _GatherRadius;
                float _Swirl;
                float _Spread;
                float _Progress;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float3 centre : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
            };

            float3 Hash3(float3 p)
            {
                p = frac(p * float3(5.1031, 6.1030, 7.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            Varyings Vert(Attributes input)
            {
                float3 random = Hash3(input.centre + 11.7);
                float start = random.x * _Spread;
                float t = saturate((_Progress - start) / max(0.01, 1 - _Spread));
                float settled = 1 - pow(1 - t, 3);

                float3 direction = normalize(Hash3(input.centre * 1.7 + 3.1) - 0.5 + 1e-4);
                float3 from = direction * _GatherRadius * (0.45 + 0.55 * random.y);
                float3 centre = lerp(from, input.centre, settled);
                float s, c;
                sincos((1 - settled) * _Swirl * 6.2832, s, c);
                centre.xz = float2(centre.x * c - centre.z * s, centre.x * s + centre.z * c);

                float size = smoothstep(0, 0.3, t);
                float3 positionOS = centre + (input.positionOS.xyz - input.centre) * size;

                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                // The same flat bands as Gameplay Toon, so nothing jumps when the real enemy takes over.
                float nDotL = dot(TransformObjectToWorldNormal(input.normalOS), GetMainLight().direction);
                half band = nDotL > 0.45 ? 1 : nDotL > 0 ? 0.84 : 0.7;
                half3 color = lerp(_GlowColor.rgb, SRGBToLinear(input.color.rgb) * band, smoothstep(0.55, 1, settled));
                half flash = smoothstep(0.85, 1, _Progress) * saturate(1 - (_Progress - 1) * 5);
                output.color = lerp(color, _FlashColor.rgb, flash * 0.55);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
