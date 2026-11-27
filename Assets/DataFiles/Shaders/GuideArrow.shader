Shader "SimulXR/Guide Arrow"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.1, 0.88, 0.98, 1)
        _GlowColor ("Glow", Color) = (0.45, 0.97, 1, 1)
        _Lift ("Surface Lift", Float) = 0.04
        _FlowSpeed ("Flow Speed", Float) = 1.6
        _DashScale ("Dash Scale", Float) = 1.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "GuideArrow"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -8, -8
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GlowColor;
                float _Lift;
                float _FlowSpeed;
                float _DashScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                worldPos += float3(0.0, _Lift, 0.0);
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float travel = frac(input.uv.y * _DashScale - _Time.y * _FlowSpeed);
                float chevron = smoothstep(0.02, 0.18, travel) * (1.0 - smoothstep(0.48, 0.72, travel));
                float pulse = 0.72 + 0.28 * sin(_Time.y * 3.4);
                float edge = 1.0 - abs(input.uv.x * 2.0 - 1.0);
                float core = smoothstep(0.15, 0.85, edge);
                half3 color = lerp(_BaseColor.rgb * 0.55, _GlowColor.rgb, chevron * core);
                color += _GlowColor.rgb * 0.12 * pulse * core;
                half alpha = saturate(_BaseColor.a * (0.72 + 0.28 * chevron) * pulse);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
