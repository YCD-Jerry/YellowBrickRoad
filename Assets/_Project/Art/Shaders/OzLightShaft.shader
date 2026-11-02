// A ray of sun through the crowns (Chapter 3, "a ray of sunshine that fell between the trees"): a soft quad along the
// sun's line that always turns its face to the camera about that line. Added light, with no hard edge anywhere: it fades
// across its width and at both ends, where it meets the ground or a trunk (scene depth), near the camera, and when
// looked at along its length, and against open sky, where it would be a stripe on the air (QUALITY_BAR D6): it is only
// seen in front of the wood. The quad's local Y is the ray, its scale the length and width. _Strength comes per renderer
// from Ch3SunShafts.
Shader "YBR/OzLightShaft"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.93, 0.72, 1)
        _Strength ("Strength", Range(0, 2)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Strength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half alongView : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 centre = TransformObjectToWorld(float3(0, 0, 0));
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0), false);
                float rayLength = sqrt(dot(up, up));
                float3 axis = up / max(rayLength, 0.001);
                float width = sqrt(dot(UNITY_MATRIX_M._m00_m10_m20, UNITY_MATRIX_M._m00_m10_m20));
                float3 view = normalize(GetCameraPositionWS() - centre);
                float3 side = normalize(cross(axis, view) + float3(1e-4, 0, 0));
                float3 positionWS = centre + axis * (input.uv.y - 0.5) * rayLength + side * (input.uv.x - 0.5) * width;
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                output.alongView = abs(dot(axis, view));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x, v = input.uv.y;
                float across = sin(u * PI);
                across *= across;
                // A few slow streaks inside the ray, so it reads as light through leaves and not a bar.
                float t = _Time.y;
                float streaks = 0.72 + 0.16 * sin(u * 19.0 + t * 0.21) + 0.12 * sin(u * 37.0 - t * 0.13 + 1.7);
                float ends = smoothstep(0.0, 0.16, v) * smoothstep(1.0, 0.55, v);

                float eye = distance(input.positionWS, GetCameraPositionWS());
                float2 screen = input.positionCS.xy / _ScaledScreenParams.xy;
                float scene = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                float fragment = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float soft = saturate((scene - fragment) / 1.6);
                float backed = 1.0 - smoothstep(55.0, 120.0, scene);
                float nearFade = saturate((eye - 1.5) / 6.0);
                float sideOn = 1.0 - smoothstep(0.72, 0.97, input.alongView);

                float a = across * streaks * ends * soft * backed * nearFade * sideOn * _Strength;
                return half4(_Color.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
