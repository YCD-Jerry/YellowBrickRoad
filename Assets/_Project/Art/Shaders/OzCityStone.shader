// The Emerald City's buildings (SourceArt/blender/build/ec_city). One shader for all its materials, so they all answer to the
// ambient occlusion baked into the vertices: past the sun's 50 m shadow distance that is all the depth a far tower has.
// _TileSize > 0: the texture tiles by the world's metres, as OzWorldTile does. 0: it follows the mesh's UVs (dome scales, windows).
// _Fade flattens the marble's block-to-block tone; _Pale takes its green out so a tint can make ivory of it.
// _Glow is jade's light under the skin, stronger at grazing angles.
// _Breakup lets the stone's own veins roughen its shine, so a polished wall doesn't reflect like plastic.
// _Lift is light the city seems to give back to itself: no wall in the Emerald City falls to black, even with its back to the sun.
// _FogAmount: under 1, the glass keeps its colour through the haze that greys a far tower (ART-090's towers glow from miles off).
Shader "YBR/OzCityStone"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _TileSize ("Tile size (m), 0 = UVs", Float) = 5
        _Fade ("Flatten tone", Range(0, 1)) = 0
        _Pale ("Take out colour", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.55
        _Breakup ("Veins break up the shine", Range(0, 1)) = 0.25
        _Metallic ("Metallic", Range(0, 1)) = 0
        [HDR] _Emission ("Emission", Color) = (0, 0, 0, 0)
        [HDR] _Glow ("Glow at grazing angles", Color) = (0, 0, 0, 0)
        _GlowPower ("Glow falloff", Float) = 2
        _Ao ("Baked occlusion", Range(0, 1)) = 1
        _Lift ("Light from the city itself", Color) = (0.1, 0.16, 0.13, 0)
        _FogAmount ("How much fog it takes", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _TileSize;
            float _Fade;
            float _Pale;
            float _Smoothness;
            float _Breakup;
            float _Metallic;
            half4 _Emission;
            half4 _Glow;
            float _GlowPower;
            float _Ao;
            half4 _Lift;
            float _FogAmount;
        CBUFFER_END
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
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
                // A floor: a vertex buried in a joint bakes to 0, and a thin rail of such vertices draws as a black wire.
                output.occlusion = lerp(1.0, max(input.color.r, 0.35), _Ao);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS);
                float2 uv = input.uv;
                if (_TileSize > 0.0)
                {
                    float3 across = abs(n);
                    float2 world = across.y >= across.x && across.y >= across.z ? input.positionWS.xz
                        : across.x >= across.z ? input.positionWS.zy
                        : input.positionWS.xy;
                    uv = world / _TileSize;
                }
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                if (_Fade > 0.0)
                {
                    // Keep the veins, lose the patchwork: the local tone is swapped for the whole texture's.
                    half3 local = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, 6.0).rgb;
                    half3 whole = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, 12.0).rgb;
                    tex = lerp(tex, tex - local + whole, _Fade);
                }
                tex = lerp(tex, dot(tex, half3(0.3, 0.59, 0.11)).xxx, _Pale);
                half3 albedo = tex * _BaseColor.rgb;

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.normalWS = n;
                data.viewDirectionWS = view;
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.fogCoord = input.fog;
                data.bakedGI = SampleSH(n) + _Lift.rgb;
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = saturate(_Smoothness + (dot(tex, half3(0.3, 0.59, 0.11)) - 0.75) * _Breakup);
                surface.metallic = _Metallic;
                surface.occlusion = input.occlusion;
                surface.alpha = 1;
                float facing = 1.0 - saturate(dot(n, view));
                surface.emission = _Emission.rgb + _Glow.rgb * pow(facing, _GlowPower) * input.occlusion;

                half4 color = UniversalFragmentPBR(data, surface);
                // Baked occlusion also darkens direct light a little: past the shadow distance nothing else would.
                color.rgb *= lerp(1.0, input.occlusion, 0.55);
                color.rgb = lerp(color.rgb, MixFog(color.rgb, input.fog), _FogAmount);
                return color;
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
