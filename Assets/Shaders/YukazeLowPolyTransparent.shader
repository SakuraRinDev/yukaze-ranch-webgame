Shader "Yukaze/LowPoly Transparent"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1, 1, 1, 0.6)
        _ShadeStrength("Shade Strength", Range(0, 1)) = 0.25
        _Brightness("Brightness", Range(0.5, 2)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _ShadeStrength;
                half _Brightness;
            CBUFFER_END

            half4 _YukazeTint;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = positionInputs.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half diffuse = saturate((dot(normalWS, mainLight.direction) + 0.22h) / 1.22h);
                half3 ambient = max(SampleSH(normalWS), 0.16h);
                half3 direct = mainLight.color * (0.34h + diffuse * 0.66h);
                half3 illumination = ambient * 0.85h + direct * 0.72h;
                half3 shade = lerp(1.0h.xxx, illumination, _ShadeStrength);
                half3 color = _BaseColor.rgb * _YukazeTint.rgb * shade * _Brightness;
                color = MixFog(color, input.fogFactor);
                return half4(color, _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
