// Oz's meadow grass and wildflowers (GrassField, GPU-instanced tufts) and the Prologue's prairie and the
// wheat (PrairieGrass and GrassField, the same atlas cards): alpha-cut cards from a grass atlas.
// Wind: broad gusts rolling across the field downwind (they bend the grass further and brighten the tips
// as they pass, so the waves show), a slow sway under them, and each blade fluttering on its own beat.
// Where Dorothy and her friends walk (_GrassPushers, set by GrassField) the grass leans aside and down.
// Colour: each card shades from the root to the tip; with _GroundBlend on (GrassField sets it, with the
// ground's own texture, colour and uv mapping) the roots melt into the ground under them, and far tufts
// fade toward the ground's colour as they thin out, so neither a card's bottom edge nor the thinning
// shows. Lit softly from all round, glowing where the low sun shines through toward the camera.
// Instanced tufts carry _TuftData (atlas cell offset xy, 1 + tint, 1 + rank; 0 = not a tuft): past _ThinStart only the
// lower ranks stay (down to _FarKeep at _FadeStart), the survivors a little bigger; then all dissolve by
// _FadeEnd. Mesh cards (the prairie) carry their cell in the uv and their tint in the vertex colour.
// Vertex colour: rgb tints the card, a is the height up the card (0 at the ground, 1 at the tip).
Shader "YBR/OzGrass"
{
    Properties
    {
        _BaseMap ("Atlas", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.45
        _WindStrength ("Sway (m at the tip)", Float) = 0.12
        _WindSpeed ("Wind speed", Float) = 1.3
        _WindDirection ("Wind direction (xz)", Vector) = (0.87, 0, 0.49, 0)
        _GustScale ("Gust size (m)", Float) = 14
        _GustStrength ("Gust bend (m at the tip)", Float) = 0.16
        _Flutter ("Blade flutter (m at the tip)", Float) = 0.035
        _WindSheen ("Gust sheen on the tips", Range(0, 1)) = 0.22
        _Translucency ("Light through the blades", Range(0, 2)) = 0.8
        _RootShade ("Root darkness", Range(0, 1)) = 0.5
        _TipTint ("Tip tint", Color) = (1.0, 1.02, 0.84, 1)
        _FadeStart ("Fade start (m)", Float) = 32
        _FadeEnd ("Fade end (m)", Float) = 46
        _ThinStart ("Thinning starts (m, instanced)", Float) = 10
        _FarKeep ("Share kept at the fade start (instanced)", Range(0.05, 1)) = 0.3
        _FarBlend ("Far tufts toward the ground", Range(0, 1)) = 0.55
        _RootBlend ("Root blend height (share of the card)", Range(0.05, 1)) = 0.4
        _PushStrength ("Lean underfoot", Range(0, 1.5)) = 0.9
        [HideInInspector] _GroundBlend ("Roots into the ground (set by GrassField)", Range(0, 1)) = 0
        [HideInInspector] _GroundMap ("Ground (set by GrassField)", 2D) = "white" {}
        [HideInInspector] _GroundColor ("Ground colour (set by GrassField)", Color) = (0.36, 0.5, 0.24, 1)
        [HideInInspector] _GroundU ("Ground u from world xz (set by GrassField)", Vector) = (0.1667, 0, 0, 0)
        [HideInInspector] _GroundV ("Ground v from world xz (set by GrassField)", Vector) = (0, 0.1667, 0, 0)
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
            float4 _WindDirection;
            float _GustScale;
            float _GustStrength;
            float _Flutter;
            half _WindSheen;
            half _Translucency;
            half _RootShade;
            half4 _TipTint;
            float _FadeStart;
            float _FadeEnd;
            float _ThinStart;
            half _FarKeep;
            half _FarBlend;
            half _RootBlend;
            half _PushStrength;
            half _GroundBlend;
            float4 _GroundMap_ST;
            half4 _GroundColor;
            float4 _GroundU;
            float4 _GroundV;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_GroundMap);
        SAMPLER(sampler_GroundMap);

        // The big map's seams (SeamBlend): z of each, the ground colour before and after, the band either side.
        // Within it the roots fade into the blended ground, as the ground strips are coloured.
        float4 _YBR_SeamZ[4];
        float4 _YBR_SeamBefore[4];
        float4 _YBR_SeamAfter[4];
        float _YBR_SeamBand;

        half3 SeamGround(float z, half3 own)
        {
            UNITY_UNROLL
            for (int i = 0; i < 4; i++)
            {
                float s = _YBR_SeamZ[i].x;
                if (abs(z - s) < _YBR_SeamBand)
                    return lerp(_YBR_SeamBefore[i].rgb, _YBR_SeamAfter[i].rgb, smoothstep(s - _YBR_SeamBand, s + _YBR_SeamBand, z));
            }
            return own;
        }

        // Walkers the grass leans away from (GrassField): feet xyz, radius.
        float4 _GrassPushers[8];
        float _GrassPusherCount;
        // One long stir through the whole wood (Ch3SunShafts, 0..1), with OzWind.
        float _YBR_WindBreath;
        // Above zero it is the wind's clock, for fixed-time samples in editor checks (OzWind.hlsl).
        float _YBR_WindClock;

        #if defined(UNITY_INSTANCING_ENABLED)
            UNITY_INSTANCING_BUFFER_START(Tufts)
                UNITY_DEFINE_INSTANCED_PROP(float4, _TuftData)
            UNITY_INSTANCING_BUFFER_END(Tufts)
            #define TUFT_DATA UNITY_ACCESS_INSTANCED_PROP(Tufts, _TuftData)
        #else
            #define TUFT_DATA float4(0, 0, 0, 0)
        #endif

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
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

        // One card vertex, placed: thinned by distance (instances), swayed by the wind, leaned aside by walkers.
        // Returns the world position; gust (0..1) for the sheen, and the tuft's root for the colour.
        float3 Place(Attributes input, float4 tuft, out half gust, out float3 rootWS)
        {
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            half height = input.color.a;
            bool instanced = tuft.w >= 1.0;
            float rank = tuft.w - 1.0;
            rootWS = instanced ? TransformObjectToWorld(float3(0, 0, 0)) : float3(positionWS.x, positionWS.y - height * 0.4, positionWS.z);
            float tuftHeight = instanced ? length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)) : 0.5;

            if (instanced)
            {
                // Far off only the lower ranks stay, a little bigger, so a few tufts still close the ground.
                float d = distance(rootWS, GetCameraPositionWS());
                float keep = lerp(1.0, _FarKeep, smoothstep(_ThinStart, _FadeStart, d));
                float grow = saturate((keep - rank) / 0.06) * lerp(1.0, 1.45, 1.0 - keep);
                positionWS = rootWS + (positionWS - rootWS) * grow;
                tuftHeight *= grow;
            }

            float2 dir = normalize(_WindDirection.xz + float2(1e-4, 0));
            float t = (_YBR_WindClock > 0.0 ? _YBR_WindClock : _Time.y) * _WindSpeed;
            // Broad gusts travelling downwind, and a slow sway under them.
            float2 gp = rootWS.xz / max(_GustScale, 0.1) - dir * t * 0.32;
            float g = Noise2(gp) * 0.65 + Noise2(gp * 2.3 + 7.1) * 0.35;
            gust = smoothstep(0.35, 0.85, g);
            float sway = sin(t + dot(rootWS.xz, dir) * 0.35 + rootWS.x * 0.11) * 0.5 + 0.5;
            float h2 = height * height;
            float bend = (_WindStrength * (0.3 + 0.7 * sway) + _GustStrength * gust) * h2 * (1.0 + _YBR_WindBreath * 1.8);
            // Each blade on its own beat: the card's corners flutter apart.
            float seed = Hash21(rootWS.xz * 3.1 + input.positionOS.xz * 17.0) * 6.2832;
            float2 flutter = float2(sin(t * 3.7 + seed), cos(t * 3.1 + seed * 1.7)) * _Flutter * (0.5 + gust) * h2;
            float2 offset = dir * bend + flutter;

            // Walkers push the grass away and down.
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
                float f = saturate(1.0 - dist / max(walker.w, 0.05)) * step(abs(rootWS.y - walker.y), 1.2);
                f = f * f * (3.0 - 2.0 * f);
                push += away / max(dist, 0.05) * f;
                flatten = max(flatten, f);
            }
            offset += push * _PushStrength * 0.5 * tuftHeight * height;

            positionWS.xz += offset;
            positionWS.y -= (length(offset) * 0.35 + flatten * _PushStrength * 0.45 * tuftHeight) * height;
            return positionWS;
        }

        #include "OzNearFade.hlsl"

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
                half3 extra : TEXCOORD4;      // gust, tint (or -1), distance to the camera
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float4 tuft = TUFT_DATA;
                half gust;
                float3 rootWS;
                float3 positionWS = Place(input, tuft, gust, rootWS);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv + tuft.xy, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.extra = half3(gust, tuft.z - 1.0, distance(rootWS, GetCameraPositionWS()));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                OzNearFade(input.positionCS);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(albedo.a * DistanceFade(input.positionWS) - _Cutoff);
                half height = input.color.a;
                half3 tint = input.extra.y >= 0 ? lerp(half3(0.74, 0.84, 0.62), half3(0.9, 0.88, 0.64), input.extra.y) : half3(1, 1, 1);
                half3 plant = albedo.rgb * input.color.rgb * tint * lerp(1.0 - _RootShade, 1.0, height) * lerp(half3(1, 1, 1), _TipTint.rgb, height);
                // Gusts brighten the tips as they pass, so the waves show across the field.
                plant *= 1.0 + _WindSheen * input.extra.x * height;

                // Roots into the ground under them; far tufts toward the ground's colour.
                float2 groundUV = float2(dot(_GroundU.xy, input.positionWS.xz) + _GroundU.z, dot(_GroundV.xy, input.positionWS.xz) + _GroundV.z);
                half3 ground = SAMPLE_TEXTURE2D(_GroundMap, sampler_GroundMap, groundUV).rgb * SeamGround(input.positionWS.z, _GroundColor.rgb);
                half rootMix = 1.0 - smoothstep(0.0, _RootBlend, height);
                half farMix = _FarBlend * smoothstep(_ThinStart, _FadeEnd, input.extra.z);
                half groundMix = _GroundBlend * max(rootMix, farMix);
                half3 colour = lerp(plant, ground, groundMix);

                // Lit as a soft mass rather than flat cards: the normal is mostly up. Where it is the ground,
                // lit like the ground (plain Lambert), so the roots meet it without a seam.
                half3 normal = half3(0, 1, 0);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = mainLight.shadowAttenuation;
                half ndotl = saturate(dot(normal, mainLight.direction));
                half wrap = saturate(ndotl * 0.5 + 0.5);
                half3 lit = mainLight.color * lerp(wrap, ndotl, groundMix) * shadow + SampleSH(normal);
                // Sun through the blades when looking toward it.
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                half through = pow(saturate(dot(viewDir, -mainLight.direction)), 3.0) * _Translucency * height * shadow * (1.0 - groundMix);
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
                float4 tuft = TUFT_DATA;
                half gust;
                float3 rootWS;
                float3 positionWS = Place(input, tuft, gust, rootWS);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv + tuft.xy, _BaseMap);
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                OzNearFade(input.positionCS);
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                clip(alpha * DistanceFade(input.positionWS) - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
