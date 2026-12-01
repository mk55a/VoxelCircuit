// Menu glass for VoxelCircuit: a curved, see-through glass panel with the menu's UI printed on it.
// The UI is drawn flat into a RenderTexture by a capture camera; this shader wraps one slice of that image round the
// curved panel mesh, so text, frames and lines all bend exactly with the glass.
// The UI is added as light (it glows on the glass), so the image needs no alpha: dark parts of the UI simply add nothing.
Shader "VoxelCircuit/Menu Glass"
{
    Properties
    {
        [NoScaleOffset] _UiTex ("UI image (RenderTexture)", 2D) = "black" {}
        [HDR] _UiTint ("UI brightness", Color) = (1, 1, 1, 1)
        _GlassColor ("Glass tint (alpha = how much it darkens what is behind)", Color) = (0.03, 0.05, 0.1, 0.35)
        [HDR] _FrameColor ("Frame lines", Color) = (0.35, 0.85, 1.2, 1)
        _FrameThickness ("Frame thickness (fraction of panel height)", Range(0, 0.1)) = 0.008
        // Set per panel with a MaterialPropertyBlock by MenuPanelSurface: x = slice start, y = slice width (both in
        // 0..1 across the image), z = panel height / panel width (keeps side lines as thick as top and bottom).
        _UiRect ("UI slice (set by script)", Vector) = (0, 1, 0.625, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "MenuGlass"
            // Premultiplied blending: the glass darkens what is behind it by its alpha, and everything else is added.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_UiTex);
            SAMPLER(sampler_UiTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _UiTint;
                half4 _GlassColor;
                half4 _FrameColor;
                half _FrameThickness;
                float4 _UiRect;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                // CylinderMeshBuilder runs U from -1 (screen-left edge) to 0 (screen-right edge); shift it to 0..1.
                output.uv = float2(input.uv.x + 1.0, input.uv.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = saturate(input.uv);
                half3 ui = SAMPLE_TEXTURE2D(_UiTex, sampler_UiTex, float2(_UiRect.x + uv.x * _UiRect.y, uv.y)).rgb;

                // Frame: thin lines along all four edges. Side lines are scaled by the panel's aspect so all four match.
                float side = _FrameThickness * _UiRect.z;
                half frame = (uv.y < _FrameThickness || uv.y > 1.0 - _FrameThickness ||
                              uv.x < side || uv.x > 1.0 - side) ? 1.0 : 0.0;

                half3 colour = _GlassColor.rgb * _GlassColor.a + ui * _UiTint.rgb + frame * _FrameColor.rgb;
                return half4(colour, _GlassColor.a);
            }
            ENDHLSL
        }
    }
}
