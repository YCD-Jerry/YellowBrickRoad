// Chapter 1's meadow grass and wildflowers: alpha-cut cards from the grass atlas, bent by the wind
// (more at the tips, in slow travelling waves with gusts), lit softly from all round, glowing where
// the low sun shines through them toward the camera, darker at the roots, and dissolving far off.
// Vertex colour: rgb tints the card, a is the height up the card (0 at the ground, 1 at the tip).
Shader "YBR/OzGrass"
{
    Properties
    {
        _BaseMap ("Atlas", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.45
        _WindStrength ("Wind strength (m at the tip)", Float) = 0.12
        _WindSpeed ("Wind speed", Float) = 1.3
        _Translucency ("Light through the blades", Range(0, 2)) = 0.8
        _RootShade ("Root darkness", Range(0, 1)) = 0.5
        _FadeStart ("Fade start (m)", Float) = 32
        _FadeEnd ("Fade end (m)", Float) = 46
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half _Cutoff;
            float _WindStrength;
            float _WindSpeed;
            half _Translucency;
            half _RootShade;
            float _FadeStart;
            float _FadeEnd;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Sways a world position by the wind: slow waves rolling across the meadow, with gusts.
        float3 Wind(float3 positionWS, half height)
        {
            float t = _Time.y * _WindSpeed;
            float wave = sin(t + positionWS.x * 0.35 + positionWS.z * 0.22);
            float gust = 0.55 + 0.45 * sin(t * 0.37 + positionWS.x * 0.045 - positionWS.z * 0.03);
            float flutter = sin(t * 3.1 + positionWS.x * 2.3 + positionWS.z * 1.7) * 0.25;
            float bend = (wave * gust + flutter) * _WindStrength * height * height;
            positionWS.xz += float2(0.8, 0.45) * bend;
            positionWS.y -= abs(bend) * 0.25 * height;
            return positionWS;
        }

        half DistanceFade(float3 positionWS)
        {
            float d = distance(positionWS, GetCameraPositionWS());
            return saturate((_FadeEnd - d) / max(_FadeEnd - _FadeStart, 0.001));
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
                half4 color : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 positionWS = Wind(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(albedo.a * DistanceFade(input.positionWS) - _Cutoff);
                half height = input.color.a;
                half3 colour = albedo.rgb * input.color.rgb * lerp(1.0 - _RootShade, 1.0, height);

                // Lit as a soft mass rather than flat cards: the normal is mostly up.
                half3 normal = half3(0, 1, 0);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = mainLight.shadowAttenuation;
                half wrap = saturate(dot(normal, mainLight.direction) * 0.5 + 0.5);
                half3 lit = mainLight.color * wrap * shadow + SampleSH(normal);
                // Sun through the blades when looking toward it.
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half through = pow(saturate(dot(viewDir, -mainLight.direction)), 3.0) * _Translucency * height * shadow;
                half3 result = colour * lit + colour * mainLight.color * through;
                result = MixFog(result, input.fogFactor);
                return half4(result, 1);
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 positionWS = Wind(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                clip(alpha * DistanceFade(input.positionWS) - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
