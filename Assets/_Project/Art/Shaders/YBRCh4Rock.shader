// Chapter 4's gulf walls: rock mapped from world space (three projections, two scales), so no seam or repeat follows the mesh;
// grown over where a ledge faces the sky; and going down to pure black, after the fog, with the mesh's alpha (1 at the rim, 0 in
// the dark). The mesh's colour tints each stratum.
Shader "YBR/Ch4Rock"
{
    Properties
    {
        _BaseMap("Rock", 2D) = "white" {}
        [Normal] _BumpMap("Rock normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0, 2)) = 1.2
        _Tile("Metres per repeat", Float) = 6.3
        _MacroTile("Metres per large repeat", Float) = 23
        _MacroStrength("Large repeat strength", Range(0, 1)) = 0.55
        _MossColor("Moss", Color) = (0.2, 0.33, 0.12, 1)
        _MossFrom("Moss from (normal up)", Range(0, 1)) = 0.5
        _MossTo("Moss full (normal up)", Range(0, 1)) = 0.86
        _Brightness("Brightness", Range(0, 3)) = 1.55
        _Smoothness("Smoothness", Range(0, 1)) = 0.08
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float _BumpScale, _Tile, _MacroTile, _MacroStrength, _MossFrom, _MossTo, _Brightness, _Smoothness;
                half4 _MossColor;
                float4 _BaseMap_ST, _BumpMap_ST;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 SampleRock(float3 p, float3 w, float tile)
            {
                float s = 1.0 / tile;
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.zy * s).rgb * w.x
                     + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz * s).rgb * w.y
                     + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xy * s).rgb * w.z;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 w = pow(abs(n), 5.0);
                w /= w.x + w.y + w.z;
                // Offset per stratum-sized height so one repeat never lines up with the next along the wall.
                float3 p = input.positionWS;
                float3 q = p + float3(0.0, 0.35 * sin(p.x * 0.11) + 0.2 * sin(p.z * 0.17 + p.x * 0.05), 0.0);

                half3 rock = SampleRock(q, w, _Tile);
                half3 large = SampleRock(q.zyx * float3(1.0, 1.0, -1.0) + 3.7, w.zyx, _MacroTile);
                rock *= lerp(1.0, large * 2.0, _MacroStrength);

                // Detail normal, whiteout blend.
                float s = 1.0 / _Tile;
                half3 tx = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, q.zy * s), _BumpScale);
                half3 ty = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, q.xz * s), _BumpScale);
                half3 tz = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, q.xy * s), _BumpScale);
                tx = half3(tx.xy + n.zy, abs(tx.z) * n.x);
                ty = half3(ty.xy + n.xz, abs(ty.z) * n.y);
                tz = half3(tz.xy + n.xy, abs(tz.z) * n.z);
                float3 normalWS = normalize(tx.zyx * w.x + ty.xzy * w.y + tz.xyz * w.z);

                half3 albedo = rock * input.color.rgb * _Brightness;
                // Moss lies where a ledge faces up, patchy with the rock's own light and dark.
                half up = saturate((n.y - _MossFrom) / max(0.001, _MossTo - _MossFrom));
                half patch = saturate((rock.g * 2.2 + large.g - 0.9) * 2.0);
                albedo = lerp(albedo, _MossColor.rgb * (0.7 + rock.g), up * patch * input.color.a);

                InputData data = (InputData)0;
                data.positionWS = p;
                data.positionCS = input.positionCS;
                data.normalWS = normalWS;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(p);
                data.shadowCoord = TransformWorldToShadowCoord(p);
                data.bakedGI = SampleSH(normalWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;
                half4 lit = UniversalFragmentPBR(data, surface);
                lit.rgb = MixFog(lit.rgb, input.fog);
                // Into the dark, past the fog, which would otherwise lift it.
                lit.rgb *= input.color.a;
                lit.a = 1.0;
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
