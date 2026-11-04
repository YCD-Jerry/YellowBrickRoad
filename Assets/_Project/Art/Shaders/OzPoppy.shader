// The poppy field (PoppyField, GPU instancing), the same shader for each of its models. _Tier: x to y the distance this
// model draws at, each plant changing at its own (z: how far that wanders), so no line shows. Wind and walkers are OzGrass's
// sums on the same numbers, so flowers and grass lean in the same gusts; height up the plant comes from the mesh
// (a 0.6 m plant) rather than a vertex colour. _PlantData: x rank (0..1, past _ThinStart only the lower ranks stay,
// the survivors a little bigger), y tint (0 orange-red, 1 crimson), z brightness, w how far the stem is stretched
// (the head keeps its size). Petals: the plant's tint, deep round the stamens and light at the rim, the painted
// strokes kept, the low sun glowing through them; low plants darker under the taller, stems dark at the root.
Shader "YBR/OzPoppy"
{
    Properties
    {
        _BaseMap ("Plant", 2D) = "white" {}
        _Orange ("Tint 0", Color) = (0.93, 0.24, 0.05, 1)
        _Crimson ("Tint 1", Color) = (0.62, 0.025, 0.05, 1)
        _HeadCentre ("Flower's middle (object space, set by the builder)", Vector) = (0, 0.46, 0, 0)
        _Translucency ("Sun through the petals", Range(0, 2)) = 0.9
        _RootShade ("Root darkness", Range(0, 1)) = 0.62
        _WindStrength ("Sway (m at the tip)", Float) = 0.12
        _WindSpeed ("Wind speed", Float) = 1.3
        _WindDirection ("Wind direction (xz)", Vector) = (0.87, 0, 0.49, 0)
        _GustScale ("Gust size (m)", Float) = 14
        _GustStrength ("Gust bend (m at the tip)", Float) = 0.16
        _Flutter ("Head flutter (m)", Float) = 0.03
        _PushStrength ("Lean underfoot", Range(0, 1.5)) = 0.9
        _ThinStart ("Thinning starts (m)", Float) = 14
        _ThinEnd ("Thinning ends (m)", Float) = 34
        _FarKeep ("Share kept at the end", Range(0.02, 1)) = 0.3
        _FarGrow ("Size of the survivors far off", Float) = 1.75
        _FadeEnd ("Gone by (m), the carpet in by then", Float) = 44
        [HideInInspector] _Tier ("This model's range (PoppyField)", Vector) = (-100, 1000, 0, 0)
        [HideInInspector] _Share ("Share of the field drawn (PoppyField)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "OzNearFade.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Orange;
            half4 _Crimson;
            float4 _HeadCentre;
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
            float4 _Tier;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        float4 _GrassPushers[8];
        float _GrassPusherCount;
        // Set by Chapter 5's director: where she is (xyz) and how drowsy (w). The flowers lean to her and breathe.
        float4 _PoppySleeper;

        #if defined(UNITY_INSTANCING_ENABLED)
            UNITY_INSTANCING_BUFFER_START(Plants)
                UNITY_DEFINE_INSTANCED_PROP(float4, _PlantData)
            UNITY_INSTANCING_BUFFER_END(Plants)
            #define PLANT_DATA UNITY_ACCESS_INSTANCED_PROP(Plants, _PlantData)
        #else
            #define PLANT_DATA float4(0, 0.5, 1, 1)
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

        float3 Place(Attributes input, float4 plant, out float height)
        {
            float rank = plant.x;
            float3 rootWS = TransformObjectToWorld(float3(0, 0, 0));
            // A longer or shorter stem under the same head.
            float3 stretched = input.positionOS.xyz;
            // The head larger on its stem, as the picture's are.
            float headPart = smoothstep(0.33, 0.42, stretched.y);
            stretched = float3(0, 0.36, 0) + (stretched - float3(0, 0.36, 0)) * (1.0 + 0.76 * headPart);
            stretched.y += min(stretched.y, 0.36) * (plant.w - 1.0);
            float3 positionWS = TransformObjectToWorld(stretched);
            height = saturate(stretched.y / 0.6);

            float d = distance(rootWS, GetCameraPositionWS());
            float far = smoothstep(_ThinStart, _ThinEnd, d);
            float keep = _Share * lerp(1.0, _FarKeep, far);
            float own = d + (Hash21(rootWS.xz * 7.3) - 0.5) * _Tier.z;
            float grow = saturate((keep - rank) / 0.03) * lerp(1.0, _FarGrow, far) * saturate((_FadeEnd - d) / 12.0);
            grow *= step(_Tier.x, own) * step(own, _Tier.y);
            positionWS = rootWS + (positionWS - rootWS) * grow;

            float2 dir = normalize(_WindDirection.xz + float2(1e-4, 0));
            float t = _Time.y * _WindSpeed;
            float2 gp = rootWS.xz / max(_GustScale, 0.1) - dir * t * 0.32;
            // Far off one noise does, and nobody walks there to lean from (_Tier.w).
            float g = _Tier.w > 0.5 ? Noise2(gp) : Noise2(gp) * 0.65 + Noise2(gp * 2.3 + 7.1) * 0.35;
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
                if (i >= count || _Tier.w > 0.5)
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
            if (_PoppySleeper.w > 0.001)
            {
                float2 toHer = _PoppySleeper.xz - rootWS.xz;
                float herDistance = length(toHer);
                float close = saturate(1.0 - herDistance / 9.0);
                float breath = sin(_Time.y * 1.1 - herDistance * 0.9) * 0.5 + 0.5;
                offset += toHer / max(herDistance, 0.3) * close * _PoppySleeper.w * (0.1 + 0.26 * breath) * h2;
                offset += dir * _PoppySleeper.w * 0.07 * sin(_Time.y * 0.8 + dot(rootWS.xz, dir) * 0.45) * h2;
            }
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
            // One shadow tap (no soft filter): among so many petals nobody can see an edge, and it was a third of the frame.
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            // Past the real plants all the light is worked out at the vertices.
            #pragma multi_compile_local _ OZ_POPPY_CHEAP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half4 extra : TEXCOORD3;      // height up the plant, tint, brightness, stem
                half fogFactor : TEXCOORD4;
                float3 positionOS : TEXCOORD5;
                half4 vertexLight : TEXCOORD6;  // OZ_POPPY_CHEAP: rgb the light, a the sun through the petals
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float4 data = PLANT_DATA;
                float height;
                output.positionWS = Place(input, data, height);
                output.positionOS = input.positionOS.xyz;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.extra = half4(height, data.y, data.z, data.w);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.vertexLight = 0;
                #if defined(OZ_POPPY_CHEAP)
                    Light mainLight = GetMainLight(TransformWorldToShadowCoord(output.positionWS));
                    half wrap = saturate(dot(normalize(lerp(output.normalWS, half3(0, 1, 0), 0.5)), mainLight.direction) * 0.6 + 0.4);
                    output.vertexLight.rgb = mainLight.color * wrap * mainLight.shadowAttenuation + SampleSH(half3(0, 1, 0));
                    half3 viewDir = normalize(GetCameraPositionWS() - output.positionWS);
                    output.vertexLight.a = (0.12 + pow(saturate(dot(viewDir, -mainLight.direction) * 0.5 + 0.5), 3.0)) * _Translucency;
                #endif
                return output;
            }

            half4 Frag(Varyings input, half facing : VFACE) : SV_Target
            {
                OzNearFade(input.positionCS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                // Red petals to the book's scarlet ("so bright in colour they almost dazzled"), a little lighter or
                // deeper plant by plant; the black stamens, green stem and leaves are left alone.
                half red = saturate((albedo.r - max(albedo.g, albedo.b)) * 3.0);
                // A head far off is all petal: its few triangles would show the stamens and stem as black and green dashes.
                red = _Tier.w > 0.5 ? 1.0 : red;
                half across = saturate(distance(input.positionOS, _HeadCentre.xyz) / 0.17);
                half3 tint = lerp(_Orange.rgb, _Crimson.rgb, input.extra.y);
                // Deep round the stamens, light at the rim; the painted strokes kept, the rim a little more orange.
                half3 petal = tint * lerp(0.42, 1.12, smoothstep(0.12, 0.8, across)) + half3(0.05, 0.05, 0) * smoothstep(0.65, 1.0, across);
                petal *= 0.58 + albedo.r * 0.62;
                // Stems and leaves a fresher green: the warm light would turn them to straw.
                albedo = lerp(albedo * half3(0.82, 1.12, 0.66), petal, red);
                albedo *= input.extra.z * lerp(1.0 - _RootShade, 1.0, smoothstep(0.0, 0.7, input.extra.x));
                // The low plants stand in the shade of the taller.
                albedo *= lerp(0.6, 1.0, saturate((input.extra.w - 0.72) / 0.5));

                #if defined(OZ_POPPY_CHEAP)
                    // Stems and leaves stay down in the shade: on these few triangles they would catch the eye as bright shards.
                    albedo *= lerp(0.38, 1.0, red);
                    half3 cheap = albedo * input.vertexLight.rgb + albedo * half3(1.0, 0.72, 0.5) * _MainLightColor.rgb * input.vertexLight.a * red * lerp(0.35, 1.0, across);
                    return half4(MixFog(cheap, input.fogFactor), 1);
                #endif
                // A soft mass, half way to lit from above, so a thin petal never goes black on its far side.
                half3 normal = normalize(lerp(normalize(input.normalWS) * (facing > 0 ? 1 : -1), half3(0, 1, 0), 0.3));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half wrap = saturate(dot(normal, mainLight.direction) * 0.6 + 0.4);
                half3 lit = mainLight.color * wrap * mainLight.shadowAttenuation + SampleSH(half3(0, 1, 0));
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half through = (0.12 + pow(saturate(dot(viewDir, -mainLight.direction) * 0.5 + 0.5), 3.0)) * _Translucency * red * lerp(0.35, 1.0, across);
                half3 result = albedo * lit + albedo * half3(1.0, 0.72, 0.5) * mainLight.color * through;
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
                return TransformWorldToHClip(Place(input, PLANT_DATA, height));
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                OzNearFade(positionCS);
                return positionCS.z;
            }
            ENDHLSL
        }
    }
}
