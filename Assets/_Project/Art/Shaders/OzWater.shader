// Chapter 1's brook: clear running water. The bed shows through, bent a little by the ripples and tinted
// deeper green-blue where the water is deeper (scene depth); small ripples run downstream along the
// ribbon (uv.y follows the stream, uv.x crosses it); the sky and the low sun glint off it, more at
// grazing angles; a soft pale line of foam where it laps the banks and round stones. Transparent, no
// collider. Needs the URP depth and opaque textures (on in PC_RPAsset); without them it falls back to a
// tinted, see-through surface with the banks found from uv.x.
Shader "YBR/OzWater"
{
    Properties
    {
        _ShallowColor ("Shallow colour", Color) = (0.55, 0.78, 0.74, 1)
        _DeepColor ("Deep colour", Color) = (0.09, 0.32, 0.38, 1)
        _DepthRange ("Depth for the deep colour (m)", Float) = 0.45
        _Clarity ("Clarity (0 murky, 1 clear)", Range(0, 1)) = 0.75
        _FlowSpeed ("Flow speed (m/s)", Float) = 0.45
        _RippleScale ("Ripple size (m)", Float) = 0.22
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.35
        _Refraction ("Refraction", Range(0, 0.1)) = 0.025
        _FoamColor ("Foam colour", Color) = (0.93, 0.96, 0.94, 1)
        _FoamDepth ("Foam where shallower than (m)", Float) = 0.06
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _SkyTint ("Sky reflection tint", Color) = (0.62, 0.78, 0.92, 1)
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
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthRange;
                half _Clarity;
                float _FlowSpeed;
                float _RippleScale;
                half _RippleStrength;
                half _Refraction;
                half4 _FoamColor;
                float _FoamDepth;
                half _Smoothness;
                half4 _SkyTint;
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

                float2 screen = i.screenPos.xy / i.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                float surfaceDepth = i.screenPos.w;
                float waterDepth = sceneDepth - surfaceDepth;
                // No depth texture (or nothing behind): judge depth from how far the point is from the banks.
                float bankDepth = (1.0 - abs(i.uv.x * 2.0 - 1.0)) * _DepthRange;
                float depth = waterDepth > 0.0 && waterDepth < 50.0 ? waterDepth : bankDepth;

                // What lies below, bent by the ripples (never sampling something in front of the water).
                float2 bent = screen + slope * _Refraction;
                float bentDepth = LinearEyeDepth(SampleSceneDepth(bent), _ZBufferParams);
                if (bentDepth < surfaceDepth)
                    bent = screen;
                half3 below = SampleSceneColor(bent);

                half deep = saturate(depth / _DepthRange);
                half3 tint = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep);
                half3 colour = lerp(tint, below * tint * 1.6, _Clarity * (1.0 - deep * 0.7));

                // Sky and sun off the surface.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                half fresnel = pow(1.0 - saturate(dot(n, view)), 4.0);
                half3 reflected = GlossyEnvironmentReflection(reflect(-view, n), 1.0 - _Smoothness, 1.0) * _SkyTint.rgb;
                colour = lerp(colour, reflected, 0.06 + 0.4 * fresnel);
                float3 h = normalize(sun.direction + view);
                // Small, sharp sparkles; a broad sheen here washed the whole stream white against the low sun.
                half glint = pow(saturate(dot(n, h)), 900.0 * _Smoothness) * 1.2;
                colour += sun.color * glint * sun.shadowAttenuation;
                colour *= lerp(0.75, 1.0, sun.shadowAttenuation);

                // Foam where the water is very shallow: along the banks and round stones.
                half foamLine = 1.0 - saturate(depth / _FoamDepth);
                half foamNoise = NoiseGrad(i.uv * float2(6.0, 4.0) * 1.6 - float2(0.0, _Time.y * _FlowSpeed * 2.0)).x;
                half foam = saturate(foamLine * 1.4 - foamNoise * 0.6);
                colour = lerp(colour, _FoamColor.rgb, foam * 0.8);

                // Fade in at the very edge so the water meets the bank softly.
                half alpha = saturate(0.55 + deep * 0.4 + fresnel * 0.3);
                alpha *= saturate(depth / 0.015);
                alpha = max(alpha, foam * 0.85);

                colour = MixFog(colour, i.fog);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
