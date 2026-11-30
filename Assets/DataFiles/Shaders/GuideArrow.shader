Shader "SimulXR/Guide Arrow"
{
    // Flowing chevrons for TourGuideLine. UV.x runs 0-1 across the ribbon, UV.y is the distance along it in metres.
    Properties
    {
        [HDR] _BaseColor ("Arrow Color", Color) = (0.08, 0.85, 1, 1)
        [HDR] _GlowColor ("Pulse Color", Color) = (0.9, 2.2, 2.6, 1)
        _RibbonColor ("Ribbon Color", Color) = (0.02, 0.28, 0.4, 0.35)
        _Spacing ("Arrow Spacing (m)", Float) = 1.1
        _Thickness ("Arrow Thickness (m)", Float) = 0.3
        _Slant ("Arrow Slant", Float) = 0.75
        _FlowSpeed ("Flow Speed (m/s)", Float) = 1.3
        _PulseLength ("Pulse Length (m)", Float) = 9
        _PulseSpeed ("Pulse Speed (m/s)", Float) = 6
        _StartFade ("Fade Near Player (m)", Float) = 1.4
        _EndFade ("Fade Near Target (m)", Float) = 1.2
        [HideInInspector] _Width ("Width", Float) = 1
        [HideInInspector] _PathLength ("Path Length", Float) = 10
        [HideInInspector] _Progress ("Progress", Float) = 0
        [HideInInspector] _Visibility ("Visibility", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GuideArrow"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -2, -2

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GlowColor;
                float4 _RibbonColor;
                float _Spacing;
                float _Thickness;
                float _Slant;
                float _FlowSpeed;
                float _PulseLength;
                float _PulseSpeed;
                float _StartFade;
                float _EndFade;
                float _Width;
                float _PathLength;
                float _Progress;
                float _Visibility;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float across = abs(input.uv.x * 2.0 - 1.0);
                float along = input.uv.y;

                // Chevron: the tip is on the centre line and the arms trail behind it.
                // The soft absolute value rounds the tip.
                float bend = sqrt(across * across + 0.0144) - 0.12;
                float slanted = along + bend * _Width * 0.5 * _Slant;
                float footprint = max(fwidth(slanted), 0.0005);
                float phase = frac((slanted - _Time.y * _FlowSpeed) / _Spacing);
                float offset = (phase - 0.5) * _Spacing;
                float dist = abs(offset) - _Thickness * 0.5;
                float chevron = 1.0 - smoothstep(-footprint, footprint, dist);

                // When arrows get smaller than a few pixels, settle on their average instead of shimmering.
                float coverage = _Thickness / _Spacing;
                chevron = lerp(chevron, coverage, saturate(footprint / (_Spacing * 0.5)));

                float crossAA = max(fwidth(across), 0.0005);
                float armFade = max(crossAA, 0.06);
                float arms = 1.0 - smoothstep(0.74 - armFade, 0.74 + armFade, across);
                chevron *= arms;

                // Bright leading edge, softer tail.
                float lead = saturate(offset / _Thickness + 0.5);
                lead = lerp(lead, 0.75, saturate(footprint / (_Spacing * 0.5)));

                float halo = exp(-max(dist, 0.0) * 9.0) * (1.0 - smoothstep(0.55, 0.95, across));
                float body = 1.0 - smoothstep(0.7, 1.0, across);

                // Thin rails that frame the ribbon.
                float rail = 1.0 - smoothstep(0.018, 0.018 + crossAA * 1.5, abs(across - 0.9));

                // A slow bright wave that runs towards the target.
                float wave = frac((along - _Time.y * _PulseSpeed) / _PulseLength);
                float pulse = smoothstep(0.55, 0.95, wave) * (1.0 - smoothstep(0.95, 1.0, wave));

                float3 color = _RibbonColor.rgb;
                float alpha = _RibbonColor.a * body;

                float glow = saturate(halo * 0.35);
                color = lerp(color, _BaseColor.rgb, glow);
                alpha = max(alpha, glow * 0.6);

                float3 arrow = lerp(_BaseColor.rgb, _GlowColor.rgb, saturate(pulse * 0.85 + lead * lead * lead * 0.35));
                arrow *= lerp(0.6, 1.0, lead);
                color = lerp(color, arrow, chevron);
                alpha = max(alpha, chevron * _BaseColor.a * lerp(0.35, 1.0, lead));

                color = lerp(color, _BaseColor.rgb, rail * 0.8);
                alpha = max(alpha, rail * 0.5);

                float start = smoothstep(_Progress + 0.5, _Progress + 0.5 + _StartFade, along);
                float end = 1.0 - smoothstep(_PathLength - _EndFade, _PathLength, along);
                alpha *= start * end * _Visibility;

                color = MixFog(color, input.fog);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
