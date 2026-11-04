// Droplets and mist off a fountain (OzProps6Water, particle systems): a soft round spot in the particle's colour, lit by the
// sun and sky as the streams are. Alpha blended, no depth written.
Shader "YBR/OzWaterSpray"
{
    Properties
    {
        _Softness ("Edge softness", Range(0.05, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Softness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half across = length(input.uv - 0.5) * 2.0;
                half spot = 1.0 - smoothstep(1.0 - _Softness, 1.0, across);
                half3 lit = GetMainLight().color * 0.55 + SampleSH(half3(0, 1, 0));
                return half4(MixFog(input.color.rgb * lit, input.fogFactor), input.color.a * spot);
            }
            ENDHLSL
        }
    }
}
