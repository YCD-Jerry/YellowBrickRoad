// The cyclone's sky (ART-026 and the flight card): gray-brown cloud wound into a vortex round a pale eye overhead,
// turning, and wrapped all the way round and under the house. Drawn on a big sphere that follows the camera
// (WindController), inside out, over the sky and behind everything transparent; WindController fades it in with
// the storm. Procedural: value-noise fbm in a log spiral about the vertical axis, seamless round the axis because
// it is sampled on a circle. Its band round the horizon takes the scene's fog colour, so the fogged prairie meets it without a line.
Shader "YBR/StormVortex"
{
    Properties
    {
        _Alpha ("Alpha (the storm's strength)", Range(0, 1)) = 1
        _Dark ("Cloud shadow", Color) = (0.2, 0.16, 0.13, 1)
        _Mid ("Cloud body", Color) = (0.46, 0.37, 0.28, 1)
        _Light ("Cloud lit", Color) = (0.82, 0.7, 0.55, 1)
        _Eye ("Eye light", Color) = (0.95, 0.88, 0.72, 1)
        _Horizon ("Horizon (set to the fog colour)", Color) = (0.4, 0.35, 0.29, 1)
        _HorizonWidth ("Horizon band height", Range(0, 0.4)) = 0.09
        _Wind ("Spiral tightness", Float) = 2.6
        _Spin ("Spin (radians a second at the eye)", Float) = 0.35
        _Arms ("Arms round the circle", Float) = 3
        _Detail ("Noise scale", Float) = 3.4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        ZWrite Off
        ZTest LEqual
        Cull Front
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Vortex"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Alpha;
                half4 _Dark;
                half4 _Mid;
                half4 _Light;
                half4 _Eye;
                half4 _Horizon;
                half _HorizonWidth;
                float _Wind;
                float _Spin;
                float _Arms;
                float _Detail;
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

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y),
                    f.z);
            }

            float Fbm(float3 p)
            {
                float sum = 0.0, amplitude = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    sum += amplitude * Noise(p);
                    p = p * 2.03 + float3(1.7, 9.2, 3.4);
                    amplitude *= 0.5;
                }
                return sum;
            }

            // Billowy turbulence: round tops with creases between them, the way cumulus piles up.
            float Billow(float3 p)
            {
                float sum = 0.0, amplitude = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    sum += amplitude * abs(2.0 * Noise(p) - 1.0);
                    p = p * 2.03 + float3(1.7, 9.2, 3.4);
                    amplitude *= 0.5;
                }
                return sum;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                // r: 0 at the eye straight up, 1 straight down.
                float r = acos(clamp(d.y, -1.0, 1.0)) / PI;
                float angle = atan2(d.z, d.x);
                float logR = log(r + 0.04);
                // Wound into a spiral; the inner cloud turns faster, as in a real vortex.
                float wound = angle + _Wind * logR - _Time.y * _Spin / (0.35 + r * 2.0);
                float2 circle = float2(cos(wound), sin(wound));
                // Sampled on a circle, so it closes round the axis; r stretches it along the spiral into streaks.
                float3 p = float3(circle * _Detail, logR * _Detail * 2.4 + _Time.y * 0.03);
                float warp = Fbm(p * 0.7 + 4.0);
                float cloud = Fbm(p + warp * 0.45);
                // Billows along the bands, so it reads as cloud and not as motion blur.
                cloud += (Billow(p * 1.9 + warp * 0.4) - 0.3) * 0.5;
                // The arms: broad bands of thick and thin cloud.
                float arms = 0.5 + 0.5 * sin(wound * _Arms + warp * 3.0);
                float density = saturate((cloud - 0.28) * 1.9 + (arms - 0.5) * 0.35);

                half3 colour = lerp(_Dark.rgb, _Mid.rgb, saturate(density * 1.7));
                colour = lerp(colour, _Light.rgb, saturate((density - 0.55) * 2.2));

                // The eye's light, falling off along the bands.
                float eye = exp(-r * r * 70.0);
                float glow = exp(-r * r * 16.0) * (0.45 + 0.55 * density);
                colour = lerp(colour, _Light.rgb, saturate(glow));
                colour = lerp(colour, _Eye.rgb, saturate(eye));
                // Darker towards the base of the funnel.
                colour *= lerp(1.0, 0.62, smoothstep(0.5, 0.95, r));

                // The horizon band: the fog's colour, broken up a little by the cloud.
                float band = 1.0 - smoothstep(0.0, _HorizonWidth * (0.7 + cloud * 0.6), abs(d.y));
                colour = lerp(colour, _Horizon.rgb, band);
                return half4(colour, _Alpha);
            }
            ENDHLSL
        }
    }
}
