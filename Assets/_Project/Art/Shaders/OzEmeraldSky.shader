// Chapter 6's sky (OzEmeraldSky.hlsl): a soft gradient, the sun's glow, thin high cirrus drifting. The shared OzSky.mat stays as it is for the
// other chapters: procedural atmosphere goes navy overhead, and over the Emerald City that made the streets feel shut under a dark lid.
Shader "YBR/OzEmeraldSky"
{
    Properties
    {
        _Exposure ("Exposure", Float) = 1
        _Cirrus ("High cirrus", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "OzEmeraldSky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
                float _Cirrus;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0, weight = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    sum += Noise(p) * weight;
                    p = p * 2.03 + float2(13.1, 7.7);
                    weight *= 0.5;
                }
                return sum;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dir);
                float3 toSun = _MainLightPosition.xyz;
                half3 colour = EmeraldSkyGradient(dir) + EmeraldSunGlow(dir, toSun);
                // The sun's disc, soft-edged: the bloom makes the rest.
                colour += half3(1.0, 0.92, 0.75) * smoothstep(0.9988, 0.9996, dot(dir, toSun)) * 6.0;
                if (dir.y > 0.005)
                {
                    // Cirrus: a sheet high above, stretched by the wind. Fades out at the horizon, where the sheet's perspective would alias.
                    float2 sheet = dir.xz / (dir.y + 0.12);
                    float2 wind = float2(_Time.y * 0.004, _Time.y * 0.0015);
                    float streaks = Fbm(sheet * float2(0.55, 1.9) + wind + 0.35 * Fbm(sheet * 0.7));
                    float cover = smoothstep(0.5, 0.82, streaks) * smoothstep(0.015, 0.2, dir.y) * _Cirrus;
                    half3 lit = lerp(half3(1.0, 0.95, 0.82), half3(1.0, 0.98, 0.9), saturate(dir.y * 2.0));
                    colour = lerp(colour, lit, cover);
                }
                return half4(colour * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }
}
