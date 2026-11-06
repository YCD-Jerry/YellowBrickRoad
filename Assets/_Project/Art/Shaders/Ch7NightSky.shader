// Chapter 7's night over the Witch's yard (N-194): stars and the moon in one mesh, one draw. Each quad's four corners share its centre (the vertex position), uv is the corner (-1..1),
// uv2 = (angular half size, twinkle phase, 1 for the moon). The vertex stage turns each to the camera and sizes it by its distance, so it keeps its size in the sky wherever she stands.
// Drawn over the sky and behind the walls; no fog: the sky is clear.
Shader "YBR/Ch7NightSky"
{
    Properties
    {
        [HDR] _StarColor ("Star colour", Color) = (2.2, 2.3, 2.6, 1)
        [HDR] _MoonColor ("Moon colour", Color) = (2.4, 2.3, 1.9, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Night"
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _StarColor;
                half4 _MoonColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 info : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 info : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 view = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                view.xy += input.uv * input.info.x * length(view);
                output.positionCS = TransformWViewToHClip(view);
                output.uv = input.uv;
                output.info = input.info;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float d = length(input.uv);
                if (input.info.z > 0.5)
                {
                    // A pale disc with a soft edge, a little darker towards one side, and a wide faint glow round it.
                    float disc = smoothstep(0.42, 0.39, d);
                    float shade = 0.86 + 0.14 * saturate(0.5 + input.uv.x + input.uv.y * 0.4);
                    float glow = exp(-d * 4.0) * 0.22;
                    return half4(_MoonColor.rgb * (disc * shade + glow) * saturate(1.0 - d), 1.0);
                }
                // A soft point, each at its own slow twinkle.
                float core = exp(-d * d * 9.0);
                float twinkle = 0.72 + 0.28 * sin(_Time.y * (0.8 + input.info.y * 0.25) + input.info.y * 6.2831);
                return half4(_StarColor.rgb * core * twinkle * saturate(1.0 - d), 1.0);
            }
            ENDHLSL
        }
    }
}
