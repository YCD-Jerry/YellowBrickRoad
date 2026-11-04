// The Kansas evening after ART-004: a peach horizon under mauve banks of cloud, gold where the low sun catches them, and the sun itself
// just above the prairie. Procedural, so the clouds drift and the sun follows the scene's light. WindController dims it with the storm
// storm's own gradient (_Storm): gray and heavy, a little warmth left low down; the storm's clouds are real ones (OzClouds) in front of it.
Shader "YBR/GoldenSky"
{
    Properties
    {
        _SkyTint ("Tint (the storm's)", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Float) = 1
        _Horizon ("Horizon", Color) = (1, 0.74, 0.5, 1)
        _Middle ("Middle sky", Color) = (0.78, 0.63, 0.62, 1)
        _Zenith ("Zenith", Color) = (0.42, 0.44, 0.6, 1)
        _Glow ("Glow towards the sun", Color) = (1, 0.62, 0.3, 1)
        _CloudShade ("Cloud shadow", Color) = (0.52, 0.43, 0.47, 1)
        _CloudLit ("Cloud lit", Color) = (1, 0.8, 0.58, 1)
        _Cover ("Cloud cover", Range(0.3, 0.8)) = 0.47
        _Drift ("Cloud drift", Float) = 0.004
        _Storm ("Storm", Range(0, 1)) = 0
        _StormHorizon ("Storm horizon", Color) = (0.2, 0.14, 0.13, 1)
        _StormMiddle ("Storm middle sky", Color) = (0.1, 0.14, 0.17, 1)
        _StormZenith ("Storm zenith", Color) = (0.07, 0.09, 0.15, 1)
        _StormBelow ("Storm below the horizon", Color) = (0.03, 0.04, 0.09, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTint;
                float _Exposure;
                half4 _Horizon;
                half4 _Middle;
                half4 _Zenith;
                half4 _Glow;
                half4 _CloudShade;
                half4 _CloudLit;
                float _Cover;
                float _Drift;
                float _Storm;
                half4 _StormHorizon;
                half4 _StormMiddle;
                half4 _StormZenith;
                half4 _StormBelow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0, amplitude = 0.5;
                for (int i = 0; i < 6; i++)
                {
                    sum += amplitude * Noise(p);
                    p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 7.3;
                    amplitude *= 0.5;
                }
                return sum;
            }

            float Cloud(float2 uv)
            {
                float warp = Fbm(uv * 0.6 + 3.1);
                return Fbm(uv + warp * 0.7);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float3 sun = normalize(_MainLightPosition.xyz);
                float up = saturate(d.y);

                half3 colour = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(0.0, 0.2, up));
                colour = lerp(colour, _Zenith.rgb, smoothstep(0.12, 0.7, up));

                // How far round towards the sun this bit of sky is.
                float toward = dot(normalize(d.xz + 1e-4), normalize(sun.xz + 1e-4)) * 0.5 + 0.5;
                colour += _Glow.rgb * pow(toward, 3.0) * (1.0 - smoothstep(0.0, 0.42, up)) * 0.55;

                // Clouds on a plane overhead; long banks, lying across the sky as in ART-004.
                float h = up + 0.09;
                float2 uv = d.xz / h * float2(0.8, 1.5) + _Time.y * _Drift;
                float2 sunward = normalize(sun.xz + 1e-4) * float2(0.8, 1.5);
                // Billows on the banks, so they read as cumulus and not as cirrus.
                float puffs = abs(2.0 * Fbm(uv * 3.3 + 11.0) - 1.0);
                float body = Cloud(uv) + (puffs - 0.25) * 0.12;
                float towardSun = Cloud(uv + sunward * 0.12);
                float cover = smoothstep(_Cover - 0.02, _Cover + 0.11, body);
                // Thinner towards the horizon, where the plane squeezes them into a haze.
                cover *= smoothstep(0.0, 0.1, up) * 0.96;
                float lit = saturate(0.42 + (body - towardSun) * 6.5);
                half3 cloud = lerp(_CloudShade.rgb, _CloudLit.rgb, lit * lit);
                // Their undersides catch the gold on the sun's side.
                cloud += _Glow.rgb * pow(toward, 4.0) * lit * 0.5;
                colour = lerp(colour, cloud, cover);

                // The sun, a soft disc over its halo, dimmed where a cloud crosses it.
                float aligned = saturate(dot(d, sun));
                float disc = smoothstep(0.99915, 0.9996, aligned);
                float halo = pow(aligned, 900.0) * 0.8 + pow(aligned, 90.0) * 0.3 + pow(aligned, 12.0) * 0.12;
                colour += half3(1.0, 0.8, 0.52) * (disc * 2.2 * (1.0 - cover * 0.7) + halo * (1.0 - cover * 0.5)) * (1.0 - smoothstep(0.0, 0.55, _Storm));

                // Below the horizon: the prairie's far haze.
                colour = lerp(_Horizon.rgb * 0.9, colour, smoothstep(-0.02, 0.0, d.y));

                // The storm's sky under its clouds: a band of warmer gray low down, heavy gray over it, darker below.
                half3 storm = lerp(_StormHorizon.rgb, _StormMiddle.rgb, smoothstep(0.0, 0.3, up));
                storm = lerp(storm, _StormZenith.rgb, smoothstep(0.12, 0.6, up));
                storm = lerp(_StormBelow.rgb, storm, smoothstep(-0.25, 0.0, d.y));
                colour = lerp(colour, storm, _Storm);
                return half4(colour * _SkyTint.rgb * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }
}
