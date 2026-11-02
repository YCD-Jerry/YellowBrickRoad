// A soft round glow on a quad (the light behind Oz's Head): brightest in the middle, nothing at the edge, added to the room.
Shader "YBR/OzHalo"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (0.7, 1, 0.8, 1)
        _Strength ("Strength", Float) = 0.9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Strength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float falloff = saturate(1.0 - length(input.uv));
                falloff = falloff * falloff * (3.0 - 2.0 * falloff);
                return half4(_BaseColor.rgb * falloff * falloff * _Strength, 1);
            }
            ENDHLSL
        }
    }
}
