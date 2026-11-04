// Chapter 5's broad river, clean and clear like the brook but deeper (the user, N-44; OzWater stretches its ripples by
// the mesh's uv, so it cannot hold on a surface this long). All by world metres. You see down to a bed of wet sand and
// pebbles with light playing on it; it dims with the water's real depth, red first, so the middle goes a deep clear
// blue-green. The surface adds the sky softly at a low angle, a soft darkening where trees stand over the far bank, and
// small sparks of sun. No hard shapes on the water. Transparent, no collider. Needs the URP depth and opaque textures.
Shader "YBR/OzRiver"
{
    Properties
    {
        _Absorption ("Absorption per metre (RGB)", Vector) = (0.5, 0.16, 0.12, 0)
        _ScatterColor ("Scatter colour", Color) = (0.16, 0.46, 0.5, 1)
        _BedColor ("Bed sand", Color) = (0.72, 0.62, 0.46, 1)
        _PebbleColor ("Bed pebbles", Color) = (0.58, 0.54, 0.47, 1)
        _Caustics ("Light on the bed", Range(0, 2)) = 0.5
        _SkyHorizon ("Sky at the horizon", Color) = (1, 0.76, 0.58, 1)
        _SkyZenith ("Sky overhead", Color) = (0.62, 0.54, 0.74, 1)
        _Trees ("Trees in the water", Color) = (0.3, 0.36, 0.26, 1)
        _Centre ("River's middle (world z)", Float) = 5
        _BankOff ("Bank from the middle (m)", Float) = 8.6
        _FlowSpeed ("Flow speed east (m/s)", Float) = 1.1
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.14
        _Refraction ("Refraction", Range(0, 0.1)) = 0.03
        _Glitter ("Sun sparks", Float) = 3
        _FoamColor ("Foam", Color) = (0.97, 0.94, 0.88, 1)
        _FoamDepth ("Foam where shallower than (m)", Float) = 0.05
        _FoamStrength ("Foam strength", Float) = 0.65
        _RaftShade ("Water against the raft", Color) = (0.07, 0.12, 0.12, 1)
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
                float4 _Absorption;
                half4 _ScatterColor;
                half4 _BedColor;
                half4 _PebbleColor;
                half _Caustics;
                half4 _SkyHorizon;
                half4 _SkyZenith;
                half4 _Trees;
                float _Centre;
                float _BankOff;
                float _FlowSpeed;
                half _RippleStrength;
                half _Refraction;
                float _Glitter;
                half4 _FoamColor;
                float _FoamDepth;
                float _FoamStrength;
                half4 _RaftShade;
            CBUFFER_END

            // Set by WaterContact while the raft is on the water; x of the half size is 0 when it isn't.
            float4x4 _RaftToLocal;
            float4 _RaftHalf;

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
            float2 Hash2(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }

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

            float2 Cells(float2 p, float t)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float d1 = 8.0, d2 = 8.0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y);
                    float2 o = 0.5 + 0.4 * sin(t + 6.2831 * Hash2(i + g));
                    float d = length(g + o - f);
                    if (d < d1) { d2 = d1; d1 = d; }
                    else if (d < d2) d2 = d;
                }
                return float2(d1, d2);
            }

            // Small ripples only, drawn out along the flow: long swells make hard shapes in what the water mirrors.
            float2 Ripples(float2 p, float t, float far, out float2 fine)
            {
                float3 b = NoiseGrad(p * float2(0.45, 1.1) + float2(-t * 0.4, 4.1));
                float3 c = NoiseGrad(p * float2(1.2, 2.8) + float2(-t * 1.0, 9.3));
                float3 d = NoiseGrad(p * float2(2.6, 5.0) + float2(-t * 2.2, 2.7));
                float3 e = NoiseGrad(p * float2(-3.3, 5.6) + float2(-t * 2.9, 7.7));
                fine = (d.yz + e.yz) * 0.5;
                return b.yz * 0.34 + c.yz * 0.34 * far + fine * 0.32 * far;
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
                float far = saturate(1.0 - eye / 80.0);
                float2 fine;
                float t = _Time.y * _FlowSpeed;
                float2 slope = Ripples(i.positionWS.xz, t, far, fine) * _RippleStrength;
                float3 n = normalize(float3(-slope.x, 1.0, -slope.y));

                // What lies below, bent a little (never something in front of the water).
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
                float path = min(distance(i.positionWS, bed), 7.0);

                // The meadow's grass under the water becomes wet sand and pebbles, in the light the scene gave it.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float2 stones = Cells(bed.xz * 4.5 + float2(NoiseGrad(bed.xz * 1.3).x, NoiseGrad(bed.zx * 1.3).x) * 1.2, 0.0);
                half pebble = smoothstep(0.34, 0.2, stones.x) * smoothstep(0.42, 0.62, NoiseGrad(bed.xz * 0.9 + 3.0).x);
                half grain = NoiseGrad(bed.xz * 18.0).x;
                half3 bedAlbedo = lerp(_BedColor.rgb * (0.85 + 0.3 * grain), _PebbleColor.rgb * (0.8 + 0.35 * grain), pebble);
                half lightHere = saturate(dot(below, half3(0.3, 0.55, 0.15)) / 0.3);
                half grassy = saturate((below.g / (below.r + below.g + below.b + 0.001) - 0.34) * 18.0);
                below = lerp(below, bedAlbedo * lerp(0.55, 1.0, lightHere), grassy * saturate(column / 0.05));

                // Sun on the bed, focused by the ripples, slowly moving.
                float2 wavy = bed.xz + 0.5 * sin(bed.zx * 1.3 + _Time.y * 0.3);
                float2 c1 = Cells(wavy * 1.1 + float2(-t * 0.25, 0.0), _Time.y * 0.7);
                float2 c2 = Cells(wavy.yx * 1.7 + float2(4.1 - t * 0.3, 2.0), _Time.y * 0.9);
                half web = (pow(saturate(1.0 - (c1.y - c1.x) * 2.4), 4.0) + pow(saturate(1.0 - (c2.y - c2.x) * 2.4), 4.0) * 0.6) * smoothstep(0.25, 0.7, NoiseGrad(bed.xz * 0.5 + _Time.y * 0.1).x);
                below += sun.color * web * _Caustics * 0.5 * saturate(column / 0.1) * exp(-column * 0.55);

                // Dimmed crossing the water, red first; the water gives back its own colour for what it took.
                float3 transmit = exp(-_Absorption.xyz * path);
                half3 colour = below * transmit + _ScatterColor.rgb * (1.0 - transmit);

                // The sky at a low angle, soft, and a soft shade where the far bank's trees stand over it.
                float3 r = reflect(-view, n);
                r.y = abs(r.y);
                half3 mirror = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, pow(saturate(r.y), 0.55));
                float3 toSun = sun.direction;
                float along = saturate(dot(r, toSun));
                mirror += sun.color * pow(along, 40.0) * 0.5;
                float side = r.z >= 0.0 ? 1.0 : -1.0;
                float reach = (_Centre + side * _BankOff - i.positionWS.z) / (abs(r.z) < 0.001 ? 0.001 * side : r.z);
                if (reach > 0.0)
                    mirror = lerp(mirror, _Trees.rgb, 0.8 * smoothstep(22.0, 3.0, r.y * reach));
                half ndv = saturate(dot(n, view));
                half fresnel = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                colour = lerp(colour, mirror, fresnel);

                // Small sparks of sun on the chop.
                float3 h = normalize(toSun + view);
                float3 sparkN = normalize(float3(-fine.x * 0.5, 1.0, -fine.y * 0.5));
                half glitter = pow(saturate(dot(sparkN, h)), 800.0) * smoothstep(0.4, 0.8, NoiseGrad(i.positionWS.xz * 6.0 + _Time.y * float2(-2.1, 0.7)).x);
                colour += sun.color * glitter * _Glitter * sun.shadowAttenuation * far;

                // A thin lap of foam at the very edge.
                half foamNoise = NoiseGrad(i.positionWS.xz * float2(1.5, 4.0) - float2(t * 0.8, 0.0)).x;
                half foamLine = 1.0 - saturate(column / (_FoamDepth * (0.35 + foamNoise * 1.3)));

                // Against the raft no foam: a dark waterline where the hull shows through, a little shade round it.
                half hull = 0.0;
                half shade = 0.0;
                if (_RaftHalf.x > 0.0)
                {
                    float2 onRaft = mul(_RaftToLocal, float4(i.positionWS, 1.0)).xz;
                    float off = length(max(abs(onRaft) - _RaftHalf.xy, 0.0));
                    hull = smoothstep(1.2, 0.8, off) * smoothstep(0.42, 0.3, column);
                    shade = smoothstep(0.7, 0.0, off) * 0.3;
                }
                colour = lerp(colour, _FoamColor.rgb, saturate(foamLine * 1.4 - foamNoise * 0.7) * _FoamStrength * (1.0 - hull));
                colour = lerp(colour, _RaftShade.rgb, max(hull * 0.7, shade));

                half alpha = saturate(column / 0.015);
                colour = MixFog(colour, i.fog);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
