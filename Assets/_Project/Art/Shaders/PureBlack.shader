// A hole with nothing in it (N-28): nothing lights it, no fog, a black that reaches the screen as 0. Opaque for the walls and the floor of the
// pit; with _Alpha and alpha blending, the veils that take away whatever goes down it, so the ladder, Em and Toto go into the dark by degrees.
Shader "YBR/PureBlack"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 0
        [Toggle] _ZWrite ("Depth write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "Black"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Alpha;
            CBUFFER_END

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag() : SV_Target { return half4(0, 0, 0, _Alpha); }
            ENDHLSL
        }
    }
}
