// The poppy field (PoppyField, GPU instancing): the Tripo plant at every distance. Wind and walkers are OzGrass's
// sums on the same numbers, so flowers and grass lean in the same gusts; height up the plant comes from the mesh
// (a 0.6 m plant) rather than a vertex colour. _PlantData: x rank (0..1, past _ThinStart only the lower ranks stay,
// the survivors a little bigger), y tint. Lit softly with the sun through the petals, stems dark at the root so
// the field has depth; petals pushed to the book's scarlet.
Shader "YBR/OzPoppy"
{
    Properties
    {
        _BaseMap ("Plant", 2D) = "white" {}
        _Scarlet ("Scarlet (petal channels multiplied by this)", Color) = (0.82, 0.3, 0.26, 1)
        _ScarletAmount ("Push", Range(0, 1)) = 0.85
        _Translucency ("Sun through the petals", Range(0, 2)) = 0.3
        _RootShade ("Root darkness", Range(0, 1)) = 0.62
        _WindStrength ("Sway (m at the tip)", Float) = 0.12
        _WindSpeed ("Wind speed", Float) = 1.3
        _WindDirection ("Wind direction (xz)", Vector) = (0.87, 0, 0.49, 0)
        _GustScale ("Gust size (m)", Float) = 14
        _GustStrength ("Gust bend (m at the tip)", Float) = 0.16
        _Flutter ("Head flutter (m)", Float) = 0.03
        _PushStrength ("Lean underfoot", Range(0, 1.5)) = 0.9
        _ThinStart ("Thinning starts (m)", Float) = 9
        _ThinEnd ("Thinning ends (m)", Float) = 48
        _FarKeep ("Share kept at the end", Range(0.02, 1)) = 0.14
        _FarGrow ("Size of the survivors far off", Float) = 1.9
        _FadeEnd ("Gone by (m)", Float) = 130
        [HideInInspector] _Share ("Share of the field drawn (PoppyField)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Scarlet;
            half _ScarletAmount;
            half _Translucency;
            half _RootShade;
            float _WindStrength;
            float _WindSpeed;
            float4 _WindDirection;
            float _GustScale;
            float _GustStrength;
            float _Flutter;
            half _PushStrength;
            float _ThinStart;
            float _ThinEnd;
            float _FarKeep;
            float _FarGrow;
            float _FadeEnd;
            float _Share;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        float4 _GrassPushers[8];
        float _GrassPusherCount;

        #if defined(UNITY_INSTANCING_ENABLED)
            UNITY_INSTANCING_BUFFER_START(Plants)
                UNITY_DEFINE_INSTANCED_PROP(float4, _PlantData)
            UNITY_INSTANCING_BUFFER_END(Plants)
            #define PLANT_DATA UNITY_ACCESS_INSTANCED_PROP(Plants, _PlantData)
        #else
            #define PLANT_DATA float4(0, 0.5, 0, 0)
        #endif

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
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

        float3 Place(Attributes input, float rank, out float height)
        {
            float3 rootWS = TransformObjectToWorld(float3(0, 0, 0));
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            height = saturate(input.positionOS.y / 0.6);

            float d = distance(rootWS, GetCameraPositionWS());
            float far = smoothstep(_ThinStart, _ThinEnd, d);
            float keep = _Share * lerp(1.0, _FarKeep, far);
            float grow = saturate((keep - rank) / 0.03) * lerp(1.0, _FarGrow, far) * saturate((_FadeEnd - d) / 12.0);
            positionWS = rootWS + (positionWS - rootWS) * grow;

            float2 dir = normalize(_WindDirection.xz + float2(1e-4, 0));
            float t = _Time.y * _WindSpeed;
            float2 gp = rootWS.xz / max(_GustScale, 0.1) - dir * t * 0.32;
            float g = Noise2(gp) * 0.65 + Noise2(gp * 2.3 + 7.1) * 0.35;
            float gust = smoothstep(0.35, 0.85, g);
            float sway = sin(t + dot(rootWS.xz, dir) * 0.35 + rootWS.x * 0.11) * 0.5 + 0.5;
            float h2 = height * height;
            float bend = (_WindStrength * (0.3 + 0.7 * sway) + _GustStrength * gust) * h2;
            // Each plant on its own beat.
            float seed = Hash21(rootWS.xz * 3.1) * 6.2832;
            float2 flutter = float2(sin(t * 2.7 + seed), cos(t * 2.3 + seed * 1.7)) * _Flutter * (0.5 + gust) * h2;
            float2 offset = dir * bend + flutter;

            float2 push = 0;
            float flatten = 0;
            int count = (int)_GrassPusherCount;
            for (int i = 0; i < 8; i++)
            {
                if (i >= count)
                    break;
                float4 walker = _GrassPushers[i];
                float2 away = rootWS.xz - walker.xz;
                float dist = length(away);
                float f = saturate(1.0 - dist / max(walker.w + 0.1, 0.05)) * step(abs(rootWS.y - walker.y), 1.2);
                f = f * f * (3.0 - 2.0 * f);
                push += away / max(dist, 0.05) * f;
                flatten = max(flatten, f);
            }
            offset += push * _PushStrength * 0.45 * height;
            positionWS.xz += offset;
            positionWS.y -= (length(offset) * 0.35 + flatten * _PushStrength * 0.2) * height;
            return positionWS;
        }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half2 extra : TEXCOORD3;      // height up the plant, tint
                half fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float4 data = PLANT_DATA;
                float height;
                output.positionWS = Place(input, data.x, height);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.extra = half2(height, data.y);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, half facing : VFACE) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                // Red petals to the book's scarlet ("so bright in colour they almost dazzled"), a little lighter or
                // deeper plant by plant; the black stamens, green stem and leaves are left alone.
                half red = saturate((albedo.r - max(albedo.g, albedo.b)) * 3.0);
                // Multiplied, not replaced: the painted strokes in the petals are what stop them going flat.
                half3 scarlet = albedo * _Scarlet.rgb * lerp(0.82, 1.1, input.extra.y);
                albedo = lerp(albedo, scarlet, red * _ScarletAmount);
                albedo *= lerp(1.0 - _RootShade, 1.0, smoothstep(0.0, 0.7, input.extra.x));

                // A soft mass, half way to lit from above, so a thin petal never goes black on its far side.
                half3 normal = normalize(lerp(normalize(input.normalWS) * (facing > 0 ? 1 : -1), half3(0, 1, 0), 0.3));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half wrap = saturate(dot(normal, mainLight.direction) * 0.6 + 0.4);
                half3 lit = mainLight.color * wrap * mainLight.shadowAttenuation + SampleSH(half3(0, 1, 0));
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half through = (0.35 + pow(saturate(dot(viewDir, -mainLight.direction)), 2.0)) * _Translucency * red * mainLight.shadowAttenuation;
                half3 result = albedo * lit + albedo * mainLight.color * through;
                return half4(MixFog(result, input.fogFactor), 1);
            }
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

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float height;
                return TransformWorldToHClip(Place(input, PLANT_DATA.x, height));
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }
}
