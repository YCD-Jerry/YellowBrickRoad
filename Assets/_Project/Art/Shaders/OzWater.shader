// Chapter 1's brook: clear running water you see straight through, as in The Little Prince's streams.
// The scene behind the water (URP opaque texture) is bent a little by the ripples and dimmed by how much
// water the light crosses (per-channel absorption, so shallows are glass-clear and deeper water turns a
// faint green-teal). Below the water the meadow's grass gives way to a wet bed of sand and pebbles, drawn
// here at the bed's own world position (from the depth texture), with a web of sunlight caustics on it.
// The surface adds the sky by Fresnel (little from above, a lot at grazing angles), small sun glints and
// a soft line of foam where it laps the banks and stones. Transparent, no collider. Needs the URP depth
// and opaque textures (on in both PC_RPAsset and Mobile_RPAsset).
Shader "YBR/OzWater"
{
    Properties
    {
        _Absorption ("Absorption per metre (RGB)", Vector) = (2.4, 0.75, 0.6, 0)
        _ScatterColor ("Scatter colour (light the water itself gives back)", Color) = (0.18, 0.42, 0.4, 1)
        _BedColor ("Bed sand", Color) = (0.62, 0.53, 0.38, 1)
        _PebbleColor ("Bed pebbles", Color) = (0.42, 0.4, 0.36, 1)
        _BedBlend ("Bed over grass (by depth, m)", Float) = 0.06
        _Caustics ("Caustics strength", Range(0, 2)) = 0.6
        _FlowSpeed ("Flow speed (m/s)", Float) = 0.45
        _RippleScale ("Ripple size (m)", Float) = 0.22
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.35
        _Refraction ("Refraction", Range(0, 0.1)) = 0.03
        _FoamColor ("Foam colour", Color) = (0.93, 0.96, 0.94, 1)
        _FoamDepth ("Foam where shallower than (m)", Float) = 0.035
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _SkyTint ("Sky reflection tint", Color) = (0.7, 0.82, 0.92, 1)
        _Streaks ("Sky in long streaks running downstream", Range(0, 1)) = 0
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
                float _BedBlend;
                half _Caustics;
                float _FlowSpeed;
                float _RippleScale;
                half _RippleStrength;
                half _Refraction;
                half4 _FoamColor;
                float _FoamDepth;
                half _Smoothness;
                half4 _SkyTint;
                half _Streaks;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            // Smooth value noise and its gradient, for ripples that need no texture.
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

            // Distance to the nearest and second-nearest cell point (Worley): pebbles and caustic webs.
            float2 Cells(float2 p, float t)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float d1 = 8.0, d2 = 8.0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y);
                    float2 o = Hash2(i + g);
                    o = 0.5 + 0.4 * sin(t + 6.2831 * o);
                    float d = length(g + o - f);
                    if (d < d1) { d2 = d1; d1 = d; }
                    else if (d < d2) d2 = d;
                }
                return float2(d1, d2);
            }

            // Ripples in the ribbon's own frame (x across, y downstream), two layers drifting at
            // different speeds so the surface never looks like a sliding picture.
            float2 Ripples(float2 uv, float width)
            {
                float2 p = float2(uv.x * width, uv.y * width) / _RippleScale;
                float t = _Time.y * _FlowSpeed / _RippleScale;
                float3 a = NoiseGrad(p * float2(1.0, 0.6) - float2(0.0, t));
                float3 b = NoiseGrad(p * float2(1.7, 1.1) + float2(3.1, -1.6 * t));
                return (a.yz * 0.6 + b.yz * 0.4) * _RippleStrength;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                // A barely-there swell running downstream.
                ws.y += 0.006 * sin(input.uv.y * 9.0 - _Time.y * 2.2);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = input.uv;
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 slope = Ripples(i.uv, 1.6);
                // The ribbon lies flat; ripples tilt its normal. Its frame turns with the stream, so take the
                // downstream direction from the uv derivative.
                float3 down = normalize(ddy(i.positionWS) * ddy(i.uv.y) + ddx(i.positionWS) * ddx(i.uv.y));
                float3 across = normalize(cross(float3(0, 1, 0), down));
                float3 n = normalize(float3(0, 1, 0) - (across * slope.x + down * slope.y));
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));

                // What lies below, bent by the ripples (never sampling something in front of the water).
                float2 screen = i.screenPos.xy / i.screenPos.w;
                float surfaceDepth = i.screenPos.w;
                float2 bent = screen + slope * _Refraction;
                float rawBent = SampleSceneDepth(bent);
                if (LinearEyeDepth(rawBent, _ZBufferParams) < surfaceDepth)
                {
                    bent = screen;
                    rawBent = SampleSceneDepth(screen);
                }
                half3 below = SampleSceneColor(bent);

                // The bed's world position, and how deep the water stands over it (straight down) and how much
                // water the view ray crosses to reach it.
                #if UNITY_REVERSED_Z
                    float rawForPos = rawBent;
                #else
                    float rawForPos = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawBent);
                #endif
                float3 bed = ComputeWorldSpacePosition(bent, rawForPos, UNITY_MATRIX_I_VP);
                float column = max(i.positionWS.y - bed.y, 0.0);
                float path = min(distance(i.positionWS, bed), 4.0);
                if (LinearEyeDepth(rawBent, _ZBufferParams) > 500.0)
                {
                    // Nothing behind (no depth texture): judge it from how far the point is from the banks.
                    column = (1.0 - abs(i.uv.x * 2.0 - 1.0)) * 0.3;
                    path = column / max(view.y, 0.2);
                    bed = i.positionWS - float3(0, column, 0);
                }

                // Wet sand and pebbles where the meadow's grass dips under the water, keeping the lighting and
                // shadows the scene already gave it (its brightness over the grass texture's own).
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float2 stones = Cells(bed.xz * 7.0, 0.0);
                half pebble = smoothstep(0.42, 0.3, stones.x) * step(0.5, Hash(floor(bed.xz * 7.0) + 7.0));
                half grain = NoiseGrad(bed.xz * 40.0).x;
                half3 bedAlbedo = lerp(_BedColor.rgb * (0.85 + 0.3 * grain), _PebbleColor.rgb * (0.8 + 0.4 * Hash(floor(bed.xz * 7.0))), pebble);
                half lightHere = dot(below, half3(0.3, 0.55, 0.15)) / 0.36;
                half3 bedLit = bedAlbedo * 0.7 * lightHere;
                // Only grass becomes bed: whatever else stands in the water (Dorothy's legs, Toto, stones) is
                // not green and stays as it is.
                half grassy = saturate((below.g / (below.r + below.g + below.b + 0.001) - 0.36) * 20.0);
                below = lerp(below, bedLit, saturate(column / _BedBlend) * grassy);

                // Sunlight focused by the ripples into a web on the bed: two cell layers. Held still here;
                // making it dance is motion, which is Codex's (CLAUDE.md, 2026-10-27).
                float2 cp = bed.xz * 4.5;
                float2 c1 = Cells(cp, 0.0);
                float2 c2 = Cells(cp * 1.37 + 4.1, 1.7);
                half web = pow(saturate(1.0 - (c1.y - c1.x) * 4.0), 8.0) * pow(saturate(1.0 - (c2.y - c2.x) * 2.0), 2.0) * 2.5;
                half causticFade = saturate(column / 0.05) * saturate(1.0 - column / 1.2);
                below += sun.color * web * _Caustics * 0.35 * causticFade * lightHere;

                // Light dims crossing the water, red first, and the water gives back a little of its own colour.
                float3 transmit = exp(-_Absorption.xyz * path);
                half3 colour = below * transmit + _ScatterColor.rgb * (1.0 - transmit) * 0.6;

                // Sky and sun off the surface, by Fresnel: water reflects 2% straight down, all of it at grazing.
                half ndv = saturate(dot(n, view));
                half fresnel = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                half3 reflected = GlossyEnvironmentReflection(reflect(-view, n), 1.0 - _Smoothness, 1.0) * _SkyTint.rgb;
                colour = lerp(colour, reflected, fresnel);
                // Long bands of sky sliding downstream: the surface reads as moving water even from above, where Fresnel gives
                // almost nothing. Off by default, so other chapters' water is unchanged.
                float streakFlow = _Time.y * _FlowSpeed;
                half streak = smoothstep(0.52, 0.8, NoiseGrad(float2(i.uv.x * 7.0, i.uv.y * 0.9 - streakFlow * 0.9)).x)
                    * smoothstep(0.3, 0.7, NoiseGrad(float2(i.uv.x * 3.0 + 5.0, i.uv.y * 0.4 - streakFlow * 0.5)).x);
                colour = lerp(colour, reflected, streak * _Streaks);
                float3 h = normalize(sun.direction + view);
                // Small, sharp sparkles; a broad sheen here washed the whole stream white against the low sun.
                half glint = pow(saturate(dot(n, h)), 900.0 * _Smoothness) * 1.2;
                colour += sun.color * glint * sun.shadowAttenuation;

                // Foam where the water is very shallow: along the banks and round stones.
                half foamLine = 1.0 - saturate(column / _FoamDepth);
                half foamNoise = NoiseGrad(i.uv * float2(6.0, 4.0) * 1.6 - float2(0.0, _Time.y * _FlowSpeed * 2.0)).x;
                half foam = saturate(foamLine * 1.4 - foamNoise * 0.6);
                colour = lerp(colour, _FoamColor.rgb * lerp(0.75, 1.0, sun.shadowAttenuation), foam * 0.7);

                // The water draws what lies behind it itself, so it is opaque except at the very edge, where it
                // fades into the bank.
                half alpha = saturate(column / 0.012);

                colour = MixFog(colour, i.fog);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
