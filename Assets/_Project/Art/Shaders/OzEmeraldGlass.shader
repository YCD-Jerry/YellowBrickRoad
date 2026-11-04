// The Emerald City's glass: its crystal towers, the great dome, its window panes and every set emerald. Opaque, but drawn as if light went
// through it (ART-090: green glass glowing from miles off), with no transparency sorting and no grab pass, so it costs little and a hundred
// shards can't sort wrongly.
//   Body: deep at the foot to pale at the tip, by the height the kit puts in the vertices' green. Times _BaseMap, whose alpha is 0 on gold came.
//   Inside: two veils of fractures seen along the refracted ray, so they swim as she walks. _Depth is how deep.
//   Reflection: the same sky it stands under (OzEmeraldSky.hlsl), Fresnel-weighted; a hard sun glint per facet.
//   Through: facing the sun, light comes through; thin edges gather it (_Rim).
//   _Room > 0, the windows: a lit or dark room behind the pane, by the same parallax, so a street of windows has depth and some of them glow.
Shader "YBR/OzEmeraldGlass"
{
    Properties
    {
        [MainTexture] _BaseMap ("Panes (rgb), came where alpha is 0", 2D) = "white" {}
        [MainColor] _BaseColor ("Pane tint", Color) = (1, 1, 1, 1)
        _Gradient ("Height gradient instead of panes", Range(0, 1)) = 0
        _Deep ("Foot", Color) = (0.02, 0.28, 0.14, 1)
        _Mid ("Body", Color) = (0.05, 0.62, 0.3, 1)
        _Pale ("Tip", Color) = (0.55, 1, 0.72, 1)
        _Inner ("Inner fractures", 2D) = "gray" {}
        _InnerTile ("Fractures tile (m)", Float) = 24
        _Depth ("Depth of the fractures (m)", Float) = 3
        _InnerGain ("Fractures' light", Float) = 1
        _BodyGain ("Body's light", Float) = 1
        _Reflect ("Reflection", Float) = 1
        _Spec ("Sun glint", Float) = 6
        _SpecPower ("Glint sharpness", Float) = 700
        _Rim ("Light at the edges", Float) = 0.6
        _RimPower ("Edge falloff", Float) = 2.6
        _Through ("Facing the sun", Float) = 0.8
        _Came ("Gold came", Color) = (1, 0.72, 0.3, 1)
        [HDR] _Emission ("Glow of its own", Color) = (0, 0, 0, 0)
        _Room ("Room behind (windows)", Range(0, 1)) = 0
        [HDR] _RoomWarm ("Lit room", Color) = (1.6, 1.15, 0.55, 1)
        _RoomDark ("Dark room", Color) = (0.03, 0.08, 0.06, 1)
        _FogAmount ("How much fog it takes", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "OzEmeraldSky.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _Gradient;
            half4 _Deep;
            half4 _Mid;
            half4 _Pale;
            float _InnerTile;
            float _Depth;
            float _InnerGain;
            float _BodyGain;
            float _Reflect;
            float _Spec;
            float _SpecPower;
            float _Rim;
            float _RimPower;
            float _Through;
            half4 _Came;
            half4 _Emission;
            float _Room;
            half4 _RoomWarm;
            half4 _RoomDark;
            float _FogAmount;
        CBUFFER_END
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_Inner);
        SAMPLER(sampler_Inner);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fog : TEXCOORD3;
                half occlusion : TEXCOORD4;
                half height : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.occlusion = max(input.color.r, 0.4);
                output.height = input.color.g;
                return output;
            }

            float Veil(float3 q)
            {
                float2 a = q.xy * float2(1.0, 0.3) / _InnerTile;
                float2 b = q.zy * float2(1.0, 0.3) / _InnerTile + 0.37;
                return SAMPLE_TEXTURE2D(_Inner, sampler_Inner, a).r * SAMPLE_TEXTURE2D(_Inner, sampler_Inner, b).r * 2.2;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(dot(n, view));
                float fresnel = 0.04 + 0.96 * pow(1.0 - facing, 5.0);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 toSun = sun.direction;
                float lit = lerp(0.45, 1.0, sun.shadowAttenuation);
                float3 mirror = reflect(-view, n);
                half3 sky = EmeraldSkyGradient(mirror) + EmeraldSunGlow(mirror, toSun);
                half glint = pow(saturate(dot(mirror, toSun)), _SpecPower) * sun.shadowAttenuation;

                half4 map = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half came = 1.0 - map.a;
                half h = input.height;
                half3 climb = h < 0.55 ? lerp(_Deep.rgb, _Mid.rgb, h / 0.55) : lerp(_Mid.rgb, _Pale.rgb, (h - 0.55) / 0.45);
                half3 body = lerp(map.rgb * _BaseColor.rgb, climb * map.rgb, _Gradient);

                half3 ambient = SampleSH(n);
                half wrap = saturate(dot(n, toSun) * 0.8 + 0.28);
                half3 light = ambient * 0.62 + sun.color * wrap * lit * 0.62;
                half3 colour;
                if (_Room > 0.0)
                {
                    // A room a few metres behind the pane, each 3 x 3.4 m bay lit or dark at random, its lamp high in the middle.
                    float3 across = normalize(cross(float3(0.0, 1.0, 0.0), n) + float3(1e-4, 0.0, 0.0));
                    float2 wallPos = float2(dot(input.positionWS, across), input.positionWS.y);
                    float2 slant = float2(dot(view, across), view.y) / max(facing, 0.22);
                    float2 back = (wallPos - slant * 2.6) / float2(3.0, 3.4);
                    float2 bay = floor(back);
                    float2 inBay = frac(back) - float2(0.5, 0.72);
                    float on = step(0.72, Hash(bay + 0.5));
                    half lamp = exp(-dot(inBay, inBay) * 7.0);
                    half3 room = lerp(_RoomDark.rgb, _RoomWarm.rgb * (0.18 + lamp), on);
                    colour = (body * light * 0.55 + room * body * 2.2) * _Room + body * light * _BodyGain * (1.0 - _Room);
                }
                else
                {
                    float3 ray = refract(-view, n, 0.67);
                    float inner = Veil(input.positionWS + ray * _Depth) * 0.55 + Veil(input.positionWS + ray * _Depth * 2.6) * 0.75;
                    half through = pow(saturate(dot(-view, toSun) * 0.5 + 0.5), 3.0) * _Through;
                    half3 pale = lerp(body, _Pale.rgb, 0.35);
                    colour = body * light * _BodyGain;
                    colour += pale * max(inner - 0.35, 0.0) * _InnerGain * (light + through);
                    colour += body * through * 1.6;
                    colour += _Pale.rgb * pow(1.0 - facing, _RimPower) * _Rim * (0.6 + 0.4 * lit);
                }
                colour *= lerp(0.7, 1.0, input.occlusion);
                colour += sky * fresnel * _Reflect * input.occlusion;
                colour += sun.color * glint * _Spec;
                colour += _Emission.rgb;
                if (came > 0.001)
                {
                    half3 gold = _Came.rgb * (light * 0.5 + sky * (0.4 + 0.5 * fresnel)) + _Came.rgb * pow(saturate(dot(mirror, toSun)), 60.0) * sun.color * lit;
                    colour = lerp(colour, gold, came);
                }
                colour = lerp(colour, MixFog(colour, input.fog), _FogAmount);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target { return half4(normalize(input.normalWS), 0); }
            ENDHLSL
        }
    }
}
