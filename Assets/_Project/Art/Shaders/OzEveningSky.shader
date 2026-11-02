// Chapter 5's evening sky (the journey page's painting, ART-085): blue-violet overhead, lilac and rose in the
// middle, gold along the horizon with a warm glow round the low sun. Below the horizon it stays the horizon's
// colour, so land that ends against the sky never meets a green ground band as Skybox/Procedural's does.
Shader "YBR/OzEveningSky"
{
    Properties
    {
        _Zenith ("Overhead", Color) = (0.27, 0.36, 0.72, 1)
        _Middle ("Middle of the sky", Color) = (0.8, 0.66, 0.8, 1)
        _Horizon ("Horizon", Color) = (1.0, 0.82, 0.6, 1)
        _Glow ("Glow round the sun", Color) = (1.0, 0.72, 0.38, 1)
        _SunDirection ("Toward the sun (set by the builder)", Vector) = (-0.9, 0.34, 0.3, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
                half4 _Middle;
                half4 _Horizon;
                half4 _Glow;
                float4 _SunDirection;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float up = saturate(d.y);
                half3 sky = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(0.0, 0.3, up));
                sky = lerp(sky, _Zenith.rgb, smoothstep(0.22, 0.78, up));
                float sun = saturate(dot(d, normalize(_SunDirection.xyz)));
                sky += _Glow.rgb * (pow(sun, 6.0) * 0.3 + pow(sun, 64.0) * 0.4 + pow(sun, 1600.0) * 3.0);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
