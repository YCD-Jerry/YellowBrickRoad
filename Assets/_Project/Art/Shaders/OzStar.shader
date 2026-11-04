// The star on the Emerald City's tip (ART-090): a soft glint with four long rays and four short, breathing slowly. The quad's origin is the star: the vertex stage turns it to the camera
// and grows it with distance, so it still reads from the far end of the road. Drawn over the sky and behind what stands in front of it. No fog: it is what you see through the haze.
Shader "YBR/OzStar"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (9, 9, 6.4, 1)
        _Size ("Half size near (m)", Float) = 8
        _Grow ("Growth with distance", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Star"
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Size;
                float _Grow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // The object's scale is the star's own size.
                float scale = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                float3 centre = TransformObjectToWorld(float3(0, 0, 0));
                float3 view = TransformWorldToView(centre);
                float half_ = scale * (_Size + _Grow * length(view));
                output.uv = input.uv * 2.0 - 1.0;
                view.xy += output.uv * half_;
                output.positionCS = TransformWViewToHClip(view);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv;
                float d = length(p);
                float core = exp(-d * d * 90.0);
                float glow = exp(-d * 5.5) * 0.14;
                float rays = exp(-abs(p.x) * 70.0) * exp(-abs(p.y) * 3.4) + exp(-abs(p.y) * 70.0) * exp(-abs(p.x) * 3.4);
                float2 q = float2(p.x + p.y, p.x - p.y) * 0.7071;
                float small = (exp(-abs(q.x) * 90.0) * exp(-abs(q.y) * 9.0) + exp(-abs(q.y) * 90.0) * exp(-abs(q.x) * 9.0)) * 0.45;
                float edge = saturate(1.0 - d);
                float breathe = 0.86 + 0.14 * sin(_Time.y * 0.9);
                return half4(_Color.rgb * (core + glow + rays * 0.8 + small) * edge * breathe, 1.0);
            }
            ENDHLSL
        }
    }
}
