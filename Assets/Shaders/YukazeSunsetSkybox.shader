Shader "Yukaze/Sunset Skybox"
{
    Properties
    {
        _ZenithColor("Zenith", Color) = (0.25, 0.43, 0.58, 1)
        _UpperColor("Upper Sky", Color) = (0.45, 0.65, 0.72, 1)
        _HorizonColor("Horizon", Color) = (0.95, 0.68, 0.54, 1)
        _GroundColor("Ground", Color) = (0.25, 0.34, 0.30, 1)
        _SunColor("Sun", Color) = (1, 0.83, 0.52, 0)
        _SunDirection("Sun Direction", Vector) = (0.5, 0.3, -0.8, 0)
        _SunSize("Sun Size", Range(0.0005, 0.02)) = 0.0035
        _SunSoftness("Sun Softness", Range(0.0005, 0.02)) = 0.003
        _Exposure("Exposure", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            ZWrite Off
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _UpperColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                float4 _SunDirection;
                half _SunSize;
                half _SunSoftness;
                half _Exposure;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half altitude = direction.y;
                half skyHeight = saturate(altitude);

                half3 sky = lerp(_HorizonColor.rgb, _UpperColor.rgb, smoothstep(0.005h, 0.18h, skyHeight));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.24h, 0.88h, skyHeight));

                half groundMask = 1.0h - smoothstep(-0.08h, 0.015h, altitude);
                half groundDepth = saturate(-altitude * 2.2h);
                half3 ground = lerp(_HorizonColor.rgb * 0.55h, _GroundColor.rgb, groundDepth);
                half3 color = lerp(sky, ground, groundMask);

                half horizonHaze = exp2(-abs(altitude) * 28.0h);
                color = lerp(color, _HorizonColor.rgb, horizonHaze * 0.18h);

                half sunDot = dot(direction, normalize(_SunDirection.xyz));
                half sun = smoothstep(1.0h - _SunSize - _SunSoftness, 1.0h - _SunSize, sunDot);
                sun *= step(0.0h, altitude);
                color += _SunColor.rgb * sun * _SunColor.a;

                return half4(color * _Exposure, 1.0h);
            }
            ENDHLSL
        }
    }
}
