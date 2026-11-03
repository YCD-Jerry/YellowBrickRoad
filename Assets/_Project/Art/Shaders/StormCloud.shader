// The prologue's storm clouds: YBR/OzCloud with _Lift (N-26). OzCloud takes each cloud's drift phase from a hash of the object's world position,
// so moving the transform every frame re-rolls every cloud's phase every frame: 62% of the sky's pixels jumped per frame when the storm pressed
// them down by moving the root. _Lift raises them in the vertex shader instead, and the transform stays put. Stays within the meshes' drift-padded bounds.
// Fair-weather cumulus for every chapter's sky (OzClouds builds the meshes). Each cloud is one mesh of soft
// camera-facing puffs: every vertex carries its puff's centre (position), its corner (uv0, -1..1), its
// radius, height in the cloud (0 base, 1 top) and the cloud's base height (uv1), and the puff's outward
// direction from the cloud's core (normal) for the cloud-scale shading. The pixel shader breaks each disc
// up with a few octaves of value noise (soft, see-through edges), shades it from the main light (lit side
// in the sun's colour, the side away in the chapter's ambient sky light, a little cool grey-blue, with a
// silver rim against the sun), keeps the base flat, and lets fog thin the far clouds without washing them
// out. In the vertex shader the clouds drift slowly with the wind and their puffs swell and settle, so they
// change shape over minutes; a drifting cloud fades out at the end of its run and back in at the start.
// Transparent, unlit by URP (lit here), no shadows, one draw per cloud.
Shader "YBR/StormCloud"
{
    Properties
    {
        _LitColor ("Sunlit tint", Color) = (1, 0.98, 0.95, 1)
        _ShadeColor ("Shaded tint (times the ambient sky)", Color) = (0.78, 0.84, 0.98, 1)
        _ShadeFloor ("Shade floor (keeps the underside light)", Range(0, 1)) = 0.5
        _Brightness ("Brightness", Range(0, 3)) = 1.15
        _Silver ("Silver lining against the sun", Range(0, 2)) = 0.8
        _Softness ("Edge softness", Range(0.05, 1)) = 0.55
        _NoiseScale ("Noise scale (per puff)", Float) = 1.6
        _Opacity ("Opacity", Range(0, 1)) = 0.95
        _BaseFade ("Flat base fade (m)", Float) = 6
        _FogScale ("Fog on clouds (fraction of the scene's)", Range(0, 1)) = 0.35
        _Wind ("Wind (xz, m/s)", Vector) = (0.35, 0, 0.12, 0)
        _DriftRun ("Drift run before a cloud fades and returns (m)", Float) = 160
        _Morph ("Puff swell", Range(0, 0.3)) = 0.08
        _Lift ("Extra height (m)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        ZWrite Off
        ZTest LEqual
        Cull Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "Cloud"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _LitColor;
                half4 _ShadeColor;
                half _ShadeFloor;
                half _Brightness;
                half _Silver;
                half _Softness;
                float _NoiseScale;
                half _Opacity;
                float _BaseFade;
                half _FogScale;
                float4 _Wind;
                float _DriftRun;
                half _Morph;
                float _Lift;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;     // the puff's centre
                float3 normalOS : NORMAL;         // the puff's direction out from the cloud's core
                float2 corner : TEXCOORD0;        // -1..1
                float4 puff : TEXCOORD1;          // radius, height in the cloud (0..1), base height (object y), seed
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 outwardWS : TEXCOORD2;
                float4 data : TEXCOORD3;          // height in the cloud, base height (world y), seed, fade
                float fog : TEXCOORD4;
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

            Varyings vert(Attributes input)
            {
                Varyings output;
                float radius = input.puff.x;
                float seed = input.puff.w;
                float t = _Time.y;

                // The whole cloud drifts with the wind (every puff of a cloud shares the cloud's phase, carried
                // in the object's origin), fading out at the end of its run and back in at the start.
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                float phase = frac(t * length(_Wind.xz) / max(_DriftRun, 1.0) + Hash(originWS * 0.013));
                float3 drift = float3(_Wind.x, 0, _Wind.z) / max(length(_Wind.xz), 1e-4) * (phase - 0.5) * _DriftRun;
                float fade = smoothstep(0.0, 0.12, phase) * smoothstep(1.0, 0.88, phase);

                // Puffs swell and settle slowly, each on its own beat.
                radius *= 1.0 + _Morph * sin(t * 0.07 + seed * 6.2831);
                float3 centreWS = TransformObjectToWorld(input.positionOS.xyz) + drift;
                centreWS.y += _Lift + _Morph * radius * 0.5 * sin(t * 0.05 + seed * 4.1);

                // Face the camera.
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float3 positionWS = centreWS + (right * input.corner.x + up * input.corner.y) * radius;

                output.positionCS = TransformWorldToHClip(positionWS);
                output.corner = input.corner;
                output.positionWS = positionWS;
                output.outwardWS = normalize(TransformObjectToWorldDir(input.normalOS));
                float baseWS = TransformObjectToWorld(float3(0, input.puff.z, 0)).y + _Lift;
                output.data = float4(input.puff.y, baseWS, seed, fade);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float r2 = dot(input.corner, input.corner);
                if (r2 > 1.0)
                    discard;
                float seed = input.data.z;

                // A soft, lumpy disc: noise eats the edge, more so near the rim.
                float3 np = float3(input.corner * _NoiseScale, seed * 37.0) + float3(0, 0, _Time.y * 0.012);
                float n = Fbm(np * 1.7);
                float r = sqrt(r2);
                float edge = r + (n - 0.5) * 0.55;
                float density = smoothstep(1.0, 1.0 - _Softness, edge) * saturate(0.8 + (n - 0.5) * 0.9);
                // The base stays flat: fade out under the cloud's base height.
                density *= smoothstep(input.data.y - 0.5, input.data.y + _BaseFade, input.positionWS.y);
                density *= _Opacity * input.data.w;
                if (density < 0.003)
                    discard;

                // Shading normal: the puff's own sphere (seen from here) bent towards the cloud's outward direction.
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float3 sphere = normalize(right * input.corner.x + up * input.corner.y + viewDir * sqrt(saturate(1.0 - r2)));
                float3 normal = normalize(lerp(sphere, input.outwardWS, 0.55) + (n - 0.5) * 0.6 * sphere);

                Light sun = GetMainLight();
                float3 L = sun.direction;
                float wrap = saturate(dot(normal, L) * 0.5 + 0.5);
                float lit = pow(wrap, 1.6);
                // Tops catch more sun than bellies.
                float height = input.data.x;
                lit *= lerp(0.5, 1.15, saturate(height));

                half3 sky = SampleSH(normal);
                half3 shade = max(sky * _ShadeColor.rgb * 1.25, _ShadeFloor * _ShadeColor.rgb * Luminance(sun.color));
                half3 sunlit = sun.color * _LitColor.rgb;
                half3 color = lerp(shade, sunlit, lit);
                // Light through the thin edges when looking towards the sun.
                float towardsSun = pow(saturate(dot(-viewDir, L)), 6.0);
                color += sun.color * _Silver * towardsSun * (1.0 - density) * 1.5;
                color *= _Brightness;

                // Fog thins far clouds without turning them into fog.
                #if defined(FOG_LINEAR)
                    float fogFactor = lerp(1.0, input.fog, _FogScale);
                #else
                    float fogFactor = input.fog * _FogScale;     // exp / exp2: the factor scales with distance
                #endif
                color = MixFog(color, fogFactor);
                return half4(color * density, density);
            }
            ENDHLSL
        }
    }
}
