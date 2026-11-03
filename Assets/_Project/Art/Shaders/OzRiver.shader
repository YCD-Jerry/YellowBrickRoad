// Chapter 5's broad river: a body of water, not a sheet. Everything goes by world metres, so it holds on a surface 140 m
// long (OzWater, the brook's, stretches its ripples by the mesh's uv). Colour runs from clear shallows at the banks to
// dark water down the middle, by the real depth; the current is four layers of ripples drawn out along the flow; at a low
// angle the surface mirrors the evening sky, the sun's long path of glitter, and the two banks (worked out by where the
// reflected ray meets each bank, so a mirrored shore wobbles with the ripples). Foam laps the shallows and the stones.
// Transparent, no collider. Needs the URP depth and opaque textures.
Shader "YBR/OzRiver"
{
    Properties
    {
        _Shallow ("Shallow water", Color) = (0.34, 0.58, 0.5, 1)
        _Deep ("Deep water", Color) = (0.12, 0.3, 0.4, 1)
        _DepthScale ("Metres to the deep colour", Float) = 0.9
        _Absorption ("Absorption per metre (RGB)", Vector) = (2.2, 1.1, 0.8, 0)
        _SkyHorizon ("Sky at the horizon", Color) = (1, 0.74, 0.56, 1)
        _SkyZenith ("Sky overhead", Color) = (0.58, 0.48, 0.72, 1)
        _BankNorth ("North bank in the water", Color) = (0.82, 0.42, 0.26, 1)
        _BankSouth ("South bank in the water", Color) = (0.34, 0.42, 0.22, 1)
        _Trees ("Trees in the water", Color) = (0.32, 0.36, 0.28, 1)
        _Centre ("River's middle (world z)", Float) = 5
        _BankOff ("Bank from the middle (m)", Float) = 8.6
        _BankHigh ("Bank over the water (m)", Float) = 1.2
        _TreeHigh ("Trees over the water (m)", Float) = 10
        _FlowSpeed ("Flow speed east (m/s)", Float) = 1.3
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.11
        _Refraction ("Refraction", Range(0, 0.1)) = 0.035
        _Glitter ("Sun glitter", Float) = 5
        _FoamColor ("Foam", Color) = (0.97, 0.9, 0.82, 1)
        _FoamDepth ("Foam where shallower than (m)", Float) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Deep;
                float _DepthScale;
                float4 _Absorption;
                half4 _SkyHorizon;
                half4 _SkyZenith;
                half4 _BankNorth;
                half4 _BankSouth;
                half4 _Trees;
                float _Centre;
                float _BankOff;
                float _BankHigh;
                float _TreeHigh;
                float _FlowSpeed;
                half _RippleStrength;
                half _Refraction;
                float _Glitter;
                half4 _FoamColor;
                float _FoamDepth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float3 NoiseGrad(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float2 du = 6.0 * f * (1.0 - f);
                float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + float2(1, 1));
                float v = a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
                float2 g = du * float2(b - a + (a - b - c + d) * u.y, c - a + (a - b - c + d) * u.x);
                return float3(v, g);
            }

            // The slope of the surface: long swells to fine chop, each drawn out along the flow and each moving at its own speed.
            float2 Ripples(float2 p, float t, float far, out float2 fine)
            {
                float2 s = float2(0.28, 0.75);
                float3 a = NoiseGrad(p * s * 0.32 - float2(t * 0.09, 0));
                float3 b = NoiseGrad(p * s * 0.95 + float2(-t * 0.27, 4.1));
                float3 c = NoiseGrad(p * s * 2.6 + float2(-t * 0.74, 9.3));
                float3 d = NoiseGrad(p * float2(2.2, 4.4) + float2(-t * 2.2, 2.7));
                float3 e = NoiseGrad(p * float2(-3.1, 5.3) + float2(-t * 2.9, 7.7));
                fine = (d.yz + e.yz) * 0.5;
                return a.yz * 0.32 + b.yz * 0.3 + c.yz * 0.26 * far + fine * 0.14 * far;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                float eye = distance(i.positionWS, GetCameraPositionWS());
                float far = saturate(1.0 - eye / 90.0);                 // the fine layers go first, or they shimmer far off
                float2 fine;
                float2 slope = Ripples(i.positionWS.xz, _Time.y * _FlowSpeed, far, fine) * _RippleStrength;
                float3 n = normalize(float3(-slope.x, 1.0, -slope.y));

                // What lies below, bent by the ripples (never something in front of the water).
                float2 screen = i.screenPos.xy / i.screenPos.w;
                float2 bent = screen + slope * _Refraction * far;
                float rawBent = SampleSceneDepth(bent);
                if (LinearEyeDepth(rawBent, _ZBufferParams) < i.screenPos.w)
                {
                    bent = screen;
                    rawBent = SampleSceneDepth(screen);
                }
                half3 below = SampleSceneColor(bent);
                #if UNITY_REVERSED_Z
                    float rawForPos = rawBent;
                #else
                    float rawForPos = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawBent);
                #endif
                float3 bed = ComputeWorldSpacePosition(bent, rawForPos, UNITY_MATRIX_I_VP);
                float column = max(i.positionWS.y - bed.y, 0.0);
                float path = min(distance(i.positionWS, bed), 6.0);

                // The water's own colour by how deep it stands; what is under it dims red first.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, 1.0 - exp(-column / _DepthScale));
                float3 transmit = exp(-_Absorption.xyz * path);
                half3 colour = below * transmit + body * (1.0 - transmit);

                // The mirror. Up it goes: the sky, or a bank and the trees on it, if the ray meets one first.
                float3 r = reflect(-view, n);
                r.y = abs(r.y);
                half3 mirror = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, pow(saturate(r.y), 0.55));
                float3 toSun = sun.direction;
                float along = saturate(dot(r, toSun));
                mirror += sun.color * (pow(along, 24.0) * 0.45 + pow(along, 220.0) * 1.6);
                float side = r.z >= 0.0 ? 1.0 : -1.0;
                float reach = (_Centre + side * _BankOff - i.positionWS.z) / (abs(r.z) < 0.001 ? 0.001 * side : r.z);
                if (reach > 0.0)
                {
                    float3 hit = i.positionWS + r * reach;
                    float lumps = NoiseGrad(float2(hit.x * 0.09, side * 3.0)).x;
                    float treeTop = _BankHigh + _TreeHigh * (0.45 + 0.6 * lumps);
                    float height = hit.y - i.positionWS.y;
                    mirror = lerp(mirror, _Trees.rgb, smoothstep(treeTop + 2.5, treeTop - 2.5, height));
                    mirror = lerp(mirror, side > 0.0 ? _BankNorth.rgb : _BankSouth.rgb, smoothstep(_BankHigh + 1.2, _BankHigh - 0.6, height));
                }
                half ndv = saturate(dot(n, view));
                half fresnel = 0.06 + 0.94 * pow(1.0 - ndv, 3.0);
                colour = lerp(colour, mirror, fresnel);

                // The sun's path: a sharp spark on every wavelet that faces it, twinkling as the chop runs past.
                float3 h = normalize(toSun + view);
                float3 sparkN = normalize(float3(-fine.x * 0.55, 1.0, -fine.y * 0.55));
                half glitter = pow(saturate(dot(sparkN, h)), 700.0) * smoothstep(0.35, 0.8, NoiseGrad(i.positionWS.xz * 6.0 + _Time.y * float2(-2.1, 0.7)).x);
                colour += sun.color * glitter * _Glitter * sun.shadowAttenuation * far;

                // Foam where it laps the banks and stones, broken and carried along.
                float t = _Time.y * _FlowSpeed;
                half foamLine = 1.0 - saturate(column / _FoamDepth);
                half foamNoise = NoiseGrad(i.positionWS.xz * float2(0.9, 2.6) - float2(t * 0.8, 0.0)).x * 0.6 + NoiseGrad(i.positionWS.xz * float2(3.0, 7.0) - float2(t * 1.4, 0.0)).x * 0.4;
                half foam = saturate(foamLine * 1.7 - foamNoise * 1.1);
                colour = lerp(colour, _FoamColor.rgb * lerp(0.7, 1.0, sun.shadowAttenuation), foam * 0.8);

                half alpha = saturate(column / 0.02);
                colour = MixFog(colour, i.fog);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
