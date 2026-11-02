Shader "YBR/UI/LetteringGlow"
{
    // A soft light under a lettering picture, blurred here from the picture's own alpha: the picture is not touched.
    // The vertex colour is the light's colour; _Radius is the blur in uv, _Lod the mip that keeps it smooth (ChoiceLettering sets them).
    Properties
    {
        [PerRendererData] _MainTex ("Lettering", 2D) = "white" {}
        _Radius ("Radius (uv)", Vector) = (0.01, 0.01, 0, 0)
        _Lod ("Mip", Float) = 0
        _Gain ("Gain", Float) = 1.7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _Radius;
            float _Lod, _Gain;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // 48 taps on a sunflower spiral, gaussian-weighted. Outside the picture counts as empty.
                float sum = 0.0, weights = 0.0;
                for (int t = 0; t < 48; t++)
                {
                    float r = sqrt((t + 0.5) / 48.0);
                    float a = t * 2.39996;
                    float2 uv = i.uv + float2(cos(a), sin(a)) * r * _Radius.xy;
                    float w = exp(-2.0 * r * r);
                    float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                    sum += tex2Dlod(_MainTex, float4(uv, 0.0, _Lod)).a * inside * w;
                    weights += w;
                }
                float glow = saturate(sum / weights * _Gain);
                return float4(i.color.rgb, i.color.a * glow * glow * (3.0 - 2.0 * glow));
            }
            ENDHLSL
        }
    }
}
