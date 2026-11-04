// The poppy field from far off (N-57, N-58): the ground's own shape a little above it, flower heads painted on in cells, in
// the same colours and light as YBR/OzPoppy, coming in by dots where PoppyField's plants thin out, so no line shows.
// Vertex colour: r the field's tint there (0 orange-red, 1 crimson, as PoppyField works it out), g how full the field is
// there (1 full, 0 none: its edges). Two layers of it, the upper with holes, so it has some depth at a low angle.
Shader "YBR/OzPoppyCarpet"
{
    Properties
    {
        _Orange ("Tint 0", Color) = (0.93, 0.24, 0.05, 1)
        _Crimson ("Tint 1", Color) = (0.62, 0.025, 0.05, 1)
        _Gain ("Brightness to match the plants", Float) = 0.66
        _Gaps ("Colour between the heads", Float) = 0.3
        _CellSize ("Flower cell (m)", Float) = 0.72
        _FadeFrom ("Starts to come in (m)", Float) = 20
        _FadeTo ("All in by (m)", Float) = 34
        _Coverage ("Share of the cells this layer keeps", Range(0, 1)) = 1
        _Translucency ("Sun through the petals", Range(0, 2)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Orange;
            half4 _Crimson;
            half _Gain;
            half _Gaps;
            float _CellSize;
            float _FadeFrom;
            float _FadeTo;
            float _Coverage;
            half _Translucency;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            half4 color : COLOR;
        };

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        // Flowers aren't on a grid: the cells' coordinate wanders.
        float2 CellSpace(float2 xz)
        {
            float2 at = xz / _CellSize;
            return at + 0.42 * sin(at.yx * 0.83 + float2(1.3, 4.1)) + 0.27 * sin(at.yx * 2.1 + float2(5.2, 0.7));
        }

        // Whether this point of the layer is there at all: by flower cell, so it comes in as flowers, not as a stipple.
        void ClipCarpet(float3 positionWS, half full)
        {
            float2 cell = floor(CellSpace(positionWS.xz));
            float d = distance(positionWS, GetCameraPositionWS());
            float come = smoothstep(_FadeFrom, _FadeTo, d);
            clip(min(come, full) * _Coverage - Hash21(cell + 17.3) * 0.999);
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half2 field : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.field = input.color.rg;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipCarpet(input.positionWS, input.field.g);
                float2 at = CellSpace(input.positionWS.xz);
                float2 cell = floor(at);
                float2 centre = cell + 0.5 + (float2(Hash21(cell), Hash21(cell + 3.7)) - 0.5) * 0.5;
                float across = length(at - centre);
                // Where a cell is smaller than a pixel the heads and gaps average out, to the same colour as seen near.
                // Beyond the plants the single heads can't be told apart anyway: drawn plainly they read as scales.
                float blur = max(min(saturate(length(fwidth(at)) * 1.2), 0.75), 0.7 * smoothstep(20.0, 46.0, distance(input.positionWS, GetCameraPositionWS())));
                half head = lerp(1.0 - smoothstep(0.3, 0.52, across), 0.62, blur);
                half own = Hash21(cell + 9.1);
                // Clumps and hollows, so from far off it still has the plants' mottle and not a painted floor.
                float2 clump = input.positionWS.xz * 0.42;
                float2 ci = floor(clump);
                float2 cf = frac(clump);
                cf = cf * cf * (3.0 - 2.0 * cf);
                half mottle = lerp(lerp(Hash21(ci), Hash21(ci + float2(1, 0)), cf.x), lerp(Hash21(ci + float2(0, 1)), Hash21(ci + float2(1, 1)), cf.x), cf.y);
                half tint = saturate(input.field.r + 0.1 + (lerp(own, 0.5, blur) - 0.5) * 0.5);
                half3 petal = lerp(_Orange.rgb, _Crimson.rgb, tint) * lerp(0.76 + own * 0.38, 0.95, blur) * lerp(0.74, 1.12, mottle);
                half3 albedo = petal * lerp(_Gaps, 1.0, head) * _Gain;

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half wrap = saturate(mainLight.direction.y * 0.6 + 0.4);
                half3 lit = mainLight.color * wrap * mainLight.shadowAttenuation + SampleSH(half3(0, 1, 0));
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half through = (0.12 + pow(saturate(dot(viewDir, -mainLight.direction) * 0.5 + 0.5), 3.0)) * _Translucency * 0.7;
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half full : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.full = input.color.g;
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                ClipCarpet(input.positionWS, input.full);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
