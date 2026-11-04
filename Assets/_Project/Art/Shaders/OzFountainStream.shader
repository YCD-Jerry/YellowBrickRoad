// A fountain's jets and spills (OzProps6Water): water as a tube along its fall, streaks running down it at the water's own
// speed, the middle clear and the edges catching the light, breaking a little at the ends. uv: x round the tube, y metres
// along it. Vertex colour a: 1 along the stream, down to 0 at its end. Not lit by shadows: a thin bright thing against stone.
Shader "YBR/OzFountainStream"
{
    Properties
    {
        _Deep ("Through the water", Color) = (0.62, 0.86, 0.86, 1)
        _Bright ("Streaks", Color) = (1, 1, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.85
        _Speed ("Run (m/s)", Float) = 2.2
        _Wobble ("Wobble (m)", Float) = 0.012
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Bright;
                half _Opacity;
                float _Speed;
                float _Wobble;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half end : TEXCOORD3;
                half fogFactor : TEXCOORD4;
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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float flow = input.uv.y * 5.0 - _Time.y * _Speed * 5.0;
                float3 wobbled = input.positionOS.xyz + input.normalOS * _Wobble * (Noise2(float2(flow, input.positionOS.x * 7.0)) * 2.0 - 1.0) * saturate(input.uv.y * 4.0);
                output.positionWS = TransformObjectToWorld(wobbled);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.end = input.color.a;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _Speed;
                // Long streaks running down, finer ones over them; the coordinate round the tube wraps at 6 cells.
                float2 coarse = float2(input.uv.x * 6.0, (input.uv.y - t) * 1.6);
                float2 fine = float2(input.uv.x * 12.0, (input.uv.y - t * 1.3) * 4.5);
                float streak = Noise2(coarse) * 0.6 + Noise2(fine) * 0.4;
                half3 normal = normalize(input.normalWS);
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half edge = 1.0 - abs(dot(normal, viewDir));
                Light mainLight = GetMainLight();
                half glint = pow(saturate(dot(normal, normalize(mainLight.direction + viewDir))), 24.0);
                // Air gets into it as it falls: whiter toward the end.
                half bright = saturate(smoothstep(0.42, 0.78, streak) + edge * edge * 0.7 + (1.0 - input.end) * 0.6 + saturate(input.uv.y * 0.35) * 0.25);
                half3 lit = mainLight.color * 0.55 + SampleSH(half3(0, 1, 0));
                half3 colour = lerp(_Deep.rgb, _Bright.rgb, bright) * lit + mainLight.color * glint * 0.8;
                // Near its end it breaks up, the holes opening with the flow.
                half broken = smoothstep(0.0, 0.5, input.end - (1.0 - streak) * (1.0 - input.end));
                half alpha = _Opacity * lerp(0.55, 1.0, bright) * broken;
                return half4(MixFog(colour, input.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
}
