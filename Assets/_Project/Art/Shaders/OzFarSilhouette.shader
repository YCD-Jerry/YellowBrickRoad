// Chapter 5's far country (OzProps5.Ch5FarCountry): ribbons of hills and tree crowns round the horizon, a flat colour
// each, melting at the foot into the haze. Unlit, no fog of its own: the colours are chosen as the haze would leave them.
// uv.y: 0 at the foot, 1 at the top of the ribbon.
Shader "YBR/OzFarSilhouette"
{
    Properties
    {
        _Top ("Crest", Color) = (0.5, 0.42, 0.62, 1)
        _Foot ("Foot, in the haze", Color) = (0.98, 0.8, 0.6, 1)
        _FootHeight ("How far up the haze reaches", Range(0.05, 1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Foot;
                half _FootHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float height : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.height = input.uv.y;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(lerp(_Foot.rgb, _Top.rgb, smoothstep(0.0, _FootHeight, input.height)), 1);
            }
            ENDHLSL
        }
    }
}
