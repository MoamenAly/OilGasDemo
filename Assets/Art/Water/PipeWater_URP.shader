Shader "Water Flow/Pipe Water (URP)"
{
    Properties
    {
        [Header(Water Appearance)]
        _WaterColor ("Water Color", Color) = (0.015, 0.38, 0.72, 1)
        _Transparency ("Water Opacity", Range(0, 1)) = 0.72
        _Glossiness ("Glossiness", Range(0, 1)) = 0.88
        _FresnelColor ("Fresnel Color", Color) = (0.35, 0.85, 1, 0.55)
        _Fresnelexponent ("Fresnel Exponent", Range(0.1, 8)) = 3.5

        [Header(Water Surface)]
        [NoScaleOffset] [Normal] _Normals ("Water Normal Map", 2D) = "bump" {}
        _Wavesstrength ("Wave Strength", Range(0, 1)) = 0.45
        _Wavesspeed ("Wave Animation Speed", Range(0, 5)) = 1
        _SurfaceHighlight ("Surface Highlights", Range(0, 2)) = 0.65
        _Surfacehightlightsize ("Highlight Sharpness", Range(0, 1)) = 0.65
        _FlowLineHighlight ("Procedural Flow-Line Highlight", Range(0, 1)) = 0
        _SurfaceHightlighttiling ("Highlight Tiling", Range(1, 50)) = 18

        [Header(Water Level)]
        [HideInInspector] _WaterLevel ("Water Level", Range(0, 1)) = 1
        [HideInInspector] _LevelEnabled ("Level Control Enabled", Float) = 0
        [HideInInspector] _LevelMinHeight ("Level Minimum Height", Float) = 0
        [HideInInspector] _LevelMaxHeight ("Level Maximum Height", Float) = 1
        [HideInInspector] _LevelSpace ("Level Coordinate Space", Float) = 0

        [Header(Flow Controls)]
        _FlowDirection ("Flow Direction (-1 Reverse / +1 Forward)", Range(-1, 1)) = 1
        _FlowSpeed ("Flow Speed", Range(0, 5)) = 0.75
        _FlowUV ("Flow UV Axis (U or V)", Vector) = (0, 1, 0, 0)

        [Header(Rendering)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

            TEXTURE2D(_Normals);
            SAMPLER(sampler_Normals);

            CBUFFER_START(UnityPerMaterial)
                float4 _WaterColor;
                float4 _FresnelColor;
                float4 _FlowUV;
                float _Transparency;
                float _Glossiness;
                float _Fresnelexponent;
                float _Wavesstrength;
                float _Wavesspeed;
                float _SurfaceHighlight;
                float _Surfacehightlightsize;
                float _FlowLineHighlight;
                float _SurfaceHightlighttiling;
                float _FlowDirection;
                float _FlowSpeed;
                float _WaterLevel;
                float _LevelEnabled;
                float _LevelMinHeight;
                float _LevelMaxHeight;
                float _LevelSpace;
                float _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float localHeight : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.tangentWS = float4(normalInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = input.uv;
                output.localHeight = input.positionOS.y;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Optional fill-level clipping. The controller supplies the bounds
                // in either world-Y or renderer-local-Y coordinates. Disabled by
                // default so the existing full-water appearance remains unchanged.
                if (_LevelEnabled > 0.5)
                {
                    if (_WaterLevel <= 0.0001)
                        discard;

                    float levelCoordinate = (_LevelSpace > 0.5)
                        ? input.localHeight
                        : input.positionWS.y;
                    float levelRange = max(_LevelMaxHeight - _LevelMinHeight, 0.0001);
                    float normalizedHeight = saturate((levelCoordinate - _LevelMinHeight) / levelRange);
                    clip(_WaterLevel - normalizedHeight);
                }

                float2 axis = _FlowUV.xy;
                axis = (dot(axis, axis) < 0.0001) ? float2(0, 1) : normalize(axis);
                float2 crossAxis = float2(-axis.y, axis.x);

                // Move the normal-map detail along the pipe UVs.
                float flowTime = _Time.y * _FlowSpeed * _Wavesspeed * _FlowDirection;
                float alongUV = dot(input.uv, axis);
                float acrossUV = dot(input.uv, crossAxis);

                // Keep the UV scale around the closed pipe circumference at 1.0.
                // Scaling this direction by a non-integer (such as 1.73) creates
                // a visible discontinuity where the pipe UV seam closes.
                float2 uvA = axis * (alongUV - flowTime * 0.08) + crossAxis * acrossUV;
                float2 uvB = axis * (alongUV * 1.73 - flowTime * 0.055)
                           + crossAxis * (acrossUV - flowTime * 0.012);

                half3 normalA = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normals, sampler_Normals, uvA), _Wavesstrength);
                half3 normalB = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normals, sampler_Normals, uvB), _Wavesstrength * 0.65);

                // Procedural flowing ripples add motion even when no normal map is assigned.
                float along = alongUV;
                float across = acrossUV;
                float tiling = max(_SurfaceHightlighttiling, 1.0);

                // The cross-section coordinate wraps from 0 to 1 around the pipe.
                // Use whole circumferential cycles so the procedural pattern matches
                // on both sides of the UV seam instead of drawing a bright long line.
                const float ringCycles = 8.0;
                float ringPhase = across * 6.28318530718 * ringCycles;
                float phaseA = along * tiling - flowTime * 4.0 + sin(ringPhase) * 0.45;
                float phaseB = along * (tiling * 1.7) - flowTime * 6.2 + sin(ringPhase * 2.0) * 0.35;
                float waveX = cos(phaseA) * tiling * 0.035 + cos(phaseB) * tiling * 0.018;
                float waveY = cos(phaseA) * cos(ringPhase) * tiling * 0.019;
                half3 proceduralNormal = normalize(half3(-waveX, -waveY, 1.0));
                half3 normalTS = normalize(half3(
                    normalA.xy + normalB.xy + proceduralNormal.xy,
                    max(normalA.z + normalB.z + proceduralNormal.z, 0.05)));

                half3 N = normalize(input.normalWS);
                half3 T = input.tangentWS.xyz;
                if (dot(T, T) < 0.0001)
                {
                    half3 helper = (abs(N.y) < 0.99) ? half3(0, 1, 0) : half3(1, 0, 0);
                    T = normalize(cross(helper, N));
                }
                else
                {
                    T = normalize(T);
                }
                half tangentSign = (input.tangentWS.w == 0) ? 1 : input.tangentWS.w;
                half3 B = normalize(cross(N, T) * tangentSign);
                half3 normalWS = normalize(T * normalTS.x + B * normalTS.y + N * normalTS.z);

                half3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half3 lightDir = normalize(half3(0.35, 0.82, 0.44));
                half3 halfDir = normalize(lightDir + viewDir);

                half diffuse = saturate(dot(normalWS, lightDir));
                half specPower = lerp(18.0h, 150.0h, saturate(_Glossiness));
                half specular = pow(saturate(dot(normalWS, halfDir)), specPower) * _SurfaceHighlight;

                float rippleLine = 0.5 + 0.5 * sin(phaseA + sin(phaseB) * 0.35);
                half highlightMask = pow(saturate(rippleLine), lerp(2.0, 18.0, _Surfacehightlightsize));
                // Optional procedural white ripple line. Disabled by default so
                // the water does not show a bright wandering stripe unless requested.
                specular += highlightMask * _SurfaceHighlight * _FlowLineHighlight * 0.22h;

                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDir)), max(_Fresnelexponent, 0.1));
                half3 color = _WaterColor.rgb * (0.48h + diffuse * 0.32h);
                color += half3(specular, specular, specular);
                color += _FresnelColor.rgb * fresnel * _FresnelColor.a;

                half alpha = saturate(_Transparency * _WaterColor.a + fresnel * _FresnelColor.a * 0.12h);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
