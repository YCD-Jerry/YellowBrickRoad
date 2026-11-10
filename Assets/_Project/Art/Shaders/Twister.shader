// The prologue's cyclone (Twister.cs builds the mesh and poses it). One mesh, a cone of rings: uv.x round (0..1), uv.y up (0 ground,
// 1 cloud), drawn in a few layers (core, wall, haze), each a renderer of its own with its own numbers in a property block.
// Vertex: the ring's radius flares from the ground to the cloud, the whole column bends and sways, every ring turns about its axis
// (faster low down) and its surface heaves with 3D noise taken round the circle, so there is no seam. Above the tip of a funnel
// that has not touched down yet the column narrows to a point.
// Each layer is drawn twice, its far side and then its near side (two renderers, Twister.cs), all the far sides before any near side: drawn
// both at once, which side covered which changed from ring to ring and drew level bands up the column.
// Pixel: streaks of dust wound up the column and rising, eaten away by noise so it reads as air and not a shell; a wall seen
// face on is thin and its edges dense, so the house inside shows through; dust brown low, cloud gray high, lit from the main
// light and the sky; soft into the ground and into the cloud; fog thins it no more than the clouds. Premultiplied, no depth write.
// Every frame is a pure function of _TwTime (set by Twister.cs, never _Time), so edit-mode shots sample it at fixed times.
Shader "YBR/Twister"
{
    Properties
    {
        _DustColor ("Dust colour (low)", Color) = (0.42, 0.36, 0.3, 1)
        _CloudColor ("Cloud colour (high)", Color) = (0.5, 0.5, 0.51, 1)
        _ShadeFloor ("Shade floor", Range(0, 1)) = 0.35
        _Brightness ("Brightness", Range(0, 3)) = 1
        _FogScale ("Fog on it (fraction of the scene's)", Range(0, 1)) = 0.07
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (Twister.cs draws the far side and the near side apart)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        ZWrite Off
        ZTest LEqual
        Cull [_Cull]
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "Twister"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DustColor;
                half4 _CloudColor;
                half _ShadeFloor;
                half _Brightness;
                half _FogScale;
            CBUFFER_END

            // Per renderer (Twister.cs, a property block): the shape, the layer, the clock.
            float _TwTime;
            float _TwPinch;     // 1: even on the ground it narrows to a point (the great shot: over the house, not round it)
            float4 _TwShape;    // height (m), radius at the ground, radius at the cloud, flare (power)
            float4 _TwLayer;    // radius scale, opacity, spin (rad/s at the ground), seed
            float4 _TwMove;     // lean x, lean z (m at the top), sway (m), reach (0 only the cloud's flare .. 1 down to the ground)
            float4 _TwLook;     // twist (rad up the column), lumps (share of the radius), erosion (0..1), rise (m/s of the streaks)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 data : TEXCOORD2;      // round (radians, turned), up (0..1), height (m), the tip's cut (0..1)
                float fog : TEXCOORD3;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                                 lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                                 lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                float sum = 0.5 * Noise(p);
                sum += 0.25 * Noise(p * 2.03 + 11.7);
                sum += 0.125 * Noise(p * 4.11 + 23.1);
                return sum / 0.875;
            }

            // Where the column's axis is at height `up` (0..1): leaning over with height, swaying most in the middle.
            float2 Axis(float up, float t, float seed)
            {
                float2 lean = _TwMove.xy * pow(saturate(up), 1.6);
                float sway = _TwMove.z * sin(up * 3.14159);
                return lean + sway * float2(sin(t * 0.37 + up * 2.3 + seed), cos(t * 0.29 + up * 1.7 + seed * 1.3));
            }

            float Radius(float up)
            {
                return lerp(_TwShape.y, _TwShape.z, pow(saturate(up), _TwShape.w)) * _TwLayer.x;
            }

            // Below the tip of a funnel that hasn't touched down, nothing; just above it the column comes to a point.
            float Cut() { return 1.0 - saturate(_TwMove.w); }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float t = _TwTime;
                float seed = _TwLayer.w;
                float up = input.uv.y;
                float round = input.uv.x * 6.2831853;
                float height = up * _TwShape.x;

                // Every ring turns at the same rate, with a fixed twist up the column. (Faster low down drifted apart without end: by a
                // minute and a half neighbouring rings were a third of a turn apart and the wall shredded into level bands.) The streaks
                // climbing round it in the pixel shader give the turning its sense of a spiral.
                float turned = round + _TwLook.x * up - t * _TwLayer.z;
                float2 dir = float2(cos(turned), sin(turned));

                // The surface heaves: noise round the circle (no seam) and up the column, rising.
                // One smooth octave: finer heaving drew scales on the wall where the layers crossed.
                float lumps = Noise(float3(cos(round) * 1.1, sin(round) * 1.1, height * 0.035 - t * 0.3) + seed * 7.1);
                float cut = Cut();
                float tip = smoothstep(cut, cut + 0.22, up);
                // Only a funnel still coming down ends in a point; on the ground it keeps its full width at the foot.
                float touched = smoothstep(0.95, 1.0, _TwMove.w) * (1.0 - _TwPinch);
                float r = Radius(up) * (1.0 + _TwLook.y * (lumps - 0.5) * 2.0) * lerp(lerp(0.08, 1.0, tip), 1.0, touched);

                float2 axis = Axis(up, t, seed);
                float3 positionOS = float3(axis.x + dir.x * r, height, axis.y + dir.y * r);
                float slope = (Radius(saturate(up + 0.02)) - Radius(saturate(up - 0.02))) / max(_TwShape.x * 0.04, 1e-3);
                float3 normalOS = normalize(float3(dir.x, -slope, dir.y));

                float3 positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.data = float4(turned, up, height, cut);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float t = _TwTime;
                float seed = _TwLayer.w;
                float turned = input.data.x;
                float up = input.data.y;
                float height = input.data.z;
                float cut = input.data.w;

                // Streaks wound round the column, drawn out sideways, rising: dust in a spinning wind.
                // Slanted: the streaks lean round the column as they climb, like wound thread, never level rings.
                float rise = height * 0.02 - t * _TwLook.w * 0.02;
                float slant = turned - height * 0.05;
                float2 c = float2(cos(slant), sin(slant));
                float broad = Fbm(float3(c * 5.0, rise * 2.5) + seed * 3.3);
                float2 c2 = float2(cos(slant * 2.0 + broad), sin(slant * 2.0 + broad));
                float fine = Fbm(float3(c2 * 9.0, rise * 6.0) + seed * 5.9);
                // Wisps: fine threads along the slant, the detail that holds up when the camera is at the wall (the great shot).
                float2 c3 = float2(cos(slant * 3.0 + fine * 2.0), sin(slant * 3.0 + fine * 2.0));
                float wisp = Noise(float3(c3 * 22.0, rise * 14.0) + seed * 2.7);
                float dust = saturate(broad * 0.6 + fine * 0.45 + (wisp - 0.5) * 0.55 - 0.05);
                float density = smoothstep(_TwLook.z, 1.0, dust);

                // A wall seen face on is thin; seen edge on (the column's sides) it is thick.
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 n = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                float edgeOn = 1.0 - abs(dot(n, viewDir));
                density *= lerp(0.5, 1.0, edgeOn);

                // Soft into the ground and into the cloud; nothing below the tip.
                density *= smoothstep(0.0, 2.5, height);
                density *= smoothstep(1.0, 0.82, up);
                density *= smoothstep(cut, cut + 0.06, up);
                density *= _TwLayer.y;
                if (density < 0.003)
                    discard;

                Light sun = GetMainLight();
                float3 outward = normalize(input.normalWS);
                float wrap = saturate(dot(outward, sun.direction) * 0.5 + 0.5);
                half3 sky = SampleSH(outward);
                half3 albedo = lerp(_DustColor.rgb, _CloudColor.rgb, smoothstep(0.05, 0.6, up));
                half3 light = max(sky, _ShadeFloor * Luminance(sun.color)) + sun.color * wrap * 0.55;
                half3 color = albedo * light * lerp(0.75, 1.1, fine) * _Brightness;

                #if defined(FOG_LINEAR)
                    float fogFactor = lerp(1.0, input.fog, _FogScale);
                #else
                    float fogFactor = input.fog * _FogScale;
                #endif
                color = MixFog(color, fogFactor);
                return half4(color * density, density);
            }
            ENDHLSL
        }
    }
}
