// The still water in a fountain's bowl (OzProps6Water), ringed by what falls in it: rings of equally spaced landings, each
// sending out circles and whitening the water where it lands. _RingA, _RingB: x the ring's radius, y how many land on it,
// z the angle of the first (radians), w strength. A small pattern of ripples moves over the whole. Object space xz is metres.
Shader "YBR/OzFountainPool"
{
    Properties
    {
        _Shallow ("Water", Color) = (0.28, 0.62, 0.58, 1)
        _Sky ("Sky in it", Color) = (0.78, 0.9, 0.92, 1)
        _Foam ("Foam", Color) = (1, 1, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.78
        _RingA ("Ring A", Vector) = (0, 0, 0, 0)
        _RingB ("Ring B", Vector) = (0, 0, 0, 0)
        _WaveLength ("Circles' spacing (m)", Float) = 0.22
        _WaveSpeed ("Circles' speed (m/s)", Float) = 0.7
        _FoamSize ("Foam round a landing (m)", Float) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-1" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Sky;
                half4 _Foam;
                half _Opacity;
                float4 _RingA;
                float4 _RingB;
                float _WaveLength;
                float _WaveSpeed;
                float _FoamSize;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 local : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.local = positionOS.xz;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // The nearest landing of a ring: its circles' slope at this point (add to the normal), and its foam.
            void Ring(float2 at, float4 ring, inout float2 slope, inout float foam)
            {
                if (ring.w <= 0.0)
                    return;
                float angle = atan2(at.y, at.x);
                float sector = TWO_PI / max(ring.y, 1.0);
                // Folded into the first landing's sector, so one distance does for them all.
                float folded = fmod(angle - ring.z + sector * 100.5, sector) - sector * 0.5;
                float turned = angle - folded;
                float radius = length(at);
                float2 here = float2(radius * cos(folded), radius * sin(folded)) - float2(ring.x, 0.0);
                float d = length(here);
                float k = TWO_PI / _WaveLength;
                float wave = cos(d * k - _Time.y * _WaveSpeed * k) * exp(-d * 2.6) * ring.w;
                float2 away = here / max(d, 0.001);
                slope += float2(away.x * cos(turned) - away.y * sin(turned), away.x * sin(turned) + away.y * cos(turned)) * wave;
                float churn = Noise2(at * 26.0 + _Time.y * 2.2) * 0.6 + Noise2(at * 9.0 - _Time.y * 1.3) * 0.4;
                foam = max(foam, smoothstep(_FoamSize * (0.5 + churn), 0.0, d) * ring.w);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 slope = 0;
                float foam = 0;
                Ring(input.local, _RingA, slope, foam);
                Ring(input.local, _RingB, slope, foam);
                // Small ripples everywhere, by two drifting noises' differences.
                float2 p = input.local * 7.0;
                float t = _Time.y * 0.6;
                float n = Noise2(p + t) + Noise2(p * 1.9 - t * 1.3);
                slope += float2(Noise2(p + t + float2(0.3, 0.0)) + Noise2(p * 1.9 - t * 1.3 + float2(0.57, 0.0)) - n, Noise2(p + t + float2(0.0, 0.3)) + Noise2(p * 1.9 - t * 1.3 + float2(0.0, 0.57)) - n) * 0.9;

                half3 normal = normalize(half3(-slope.x * 0.34, 1.0, -slope.y * 0.34));
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half fresnel = 0.05 + 0.95 * pow(1.0 - saturate(dot(normal, viewDir)), 4.0);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half glint = pow(saturate(dot(normal, normalize(mainLight.direction + viewDir))), 180.0) * mainLight.shadowAttenuation;
                half3 ambient = SampleSH(half3(0, 1, 0)) + mainLight.color * mainLight.shadowAttenuation * 0.5;
                half3 colour = lerp(_Shallow.rgb * ambient, _Sky.rgb, fresnel) + mainLight.color * glint * 1.2;
                colour = lerp(colour, _Foam.rgb * ambient, foam);
                half alpha = saturate(lerp(_Opacity, 1.0, max(fresnel, foam)));
                return half4(MixFog(colour, input.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
}
