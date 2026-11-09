// Wind for whole plants (YBR/OzFoliage): flowers, bushes, ferns, tree crowns, in step with the OzGrass meadow, whose
// gusts roll the same way at the same speed. A plant bends from its object origin (at its foot, the models and the
// Tripo trees alike) by the square of the height above it, so roots and low trunks stay put; all of it is worked out
// from that origin, so a tree's LOD levels bend alike and the switch shows no jump. Leaves also ripple, by a wave across
// the plant rather than per vertex (closed crowns do not tear), near the camera only (no shimmer far off).
// A tall tree is the exception (N-33, the user: 「树林里头那些树好像在抖动」): the square of the height threw the top of a 28 m tree 2 m, at
// 2 m/s when a gust came through. A crown moves slowly and little, the gusts come through it far slower than through the grass, as one
// wave, and the height counts by its cube and stops, so the trunk stands. Small plants keep the meadow's lively wind.
// With _WIND_APPEAR small plants grow up from their foot as the camera comes near and sink away as it goes, each at
// its own distance: the meadow flowers' way of appearing, without a pop. Vertices only, no extra draw.
#ifndef YBR_OZ_WIND_INCLUDED
#define YBR_OZ_WIND_INCLUDED

// Above zero it is the wind's clock, for fixed-time samples in editor checks (the editor's own time runs on between renders); nothing sets it in the game.
float _YBR_WindClock;
// The storm (WindController, 0..1): the plants bend further and move faster.
float _YBR_WindStorm;
// One long stir through the whole wood (Ch3SunShafts, 0..1), with OzGrass.
float _YBR_WindBreath;
// Per renderer (a property block): this one stays still, because something stands on it (the birds' tree).
float _YBR_WindStill;

#if defined(_WIND_TREE)
    #define WIND_REACH 14.0     // m above the foot where the bend below is reached
    #define WIND_SWAY 0.10      // m
    #define WIND_GUST 0.12
    #define WIND_RIPPLE 0.010
    #define WIND_BEAT 0.55
    #define WIND_GUST_PACE 0.3
    #define WIND_RIPPLE_X 1.4
    #define WIND_RIPPLE_Z 1.1
    #define WIND_BREATH 0.6
    #define APPEAR_NEAR 60.0
    #define APPEAR_FAR 85.0
#elif defined(_WIND_BUSH)
    #define WIND_REACH 1.2
    #define WIND_SWAY 0.045
    #define WIND_GUST 0.085
    #define WIND_RIPPLE 0.022
    #define WIND_BEAT 0.9
    #define WIND_GUST_PACE 1.0
    #define WIND_RIPPLE_X 3.1
    #define WIND_RIPPLE_Z 2.7
    #define WIND_BREATH 1.8
    #define APPEAR_NEAR 40.0
    #define APPEAR_FAR 62.0
#elif defined(_WIND_FLOWER)
    #define WIND_REACH 0.7
    #define WIND_SWAY 0.04
    #define WIND_GUST 0.075
    #define WIND_RIPPLE 0.016
    #define WIND_BEAT 1.25
    #define WIND_GUST_PACE 1.0
    #define WIND_RIPPLE_X 3.1
    #define WIND_RIPPLE_Z 2.7
    #define WIND_BREATH 1.8
    #define APPEAR_NEAR 15.0
    #define APPEAR_FAR 27.0
#endif

#if defined(_WIND_TREE) || defined(_WIND_BUSH) || defined(_WIND_FLOWER)
float OzWindHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float OzWindNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(OzWindHash(i), OzWindHash(i + float2(1, 0)), f.x), lerp(OzWindHash(i + float2(0, 1)), OzWindHash(i + float2(1, 1)), f.x), f.y);
}

float3 OzWindOS(float3 positionOS)
{
    if (_YBR_WindStill > 0.5)
        return positionOS;
    float3 p = TransformObjectToWorld(positionOS);
    float3 root = TransformObjectToWorld(float3(0, 0, 0));
    float seed = OzWindHash(root.xz * 0.37);
    float toCamera = distance(root, GetCameraPositionWS());

    #if defined(_WIND_APPEAR)
        float appearAt = lerp(APPEAR_NEAR, APPEAR_FAR, seed);
        float grown = 1.0 - smoothstep(appearAt - 5.0, appearAt + 5.0, toCamera);
        p = root + (p - root) * grown;
    #endif

    // The meadow's wind: OzGrass's direction, speed and gust size.
    const float2 dir = float2(0.871, 0.491);
    float t = (_YBR_WindClock > 0.0 ? _YBR_WindClock : _Time.y) * 1.3;
    float storm = 1.0 + _YBR_WindStorm * 2.5 + _YBR_WindBreath * WIND_BREATH;
    float2 gp = root.xz / 14.0 - dir * t * 0.32 * WIND_GUST_PACE;
    #if defined(_WIND_TREE)
        float gust = smoothstep(0.35, 0.85, OzWindNoise(gp));
    #else
        float gust = smoothstep(0.35, 0.85, OzWindNoise(gp) * 0.65 + OzWindNoise(gp * 2.3 + 7.1) * 0.35);
    #endif

    float height = max(p.y - root.y, 0.0) / WIND_REACH;
    #if defined(_WIND_TREE)
        float h2 = min(height * height * height, 1.6);
    #else
        float h2 = min(height * height, 4.0);
    #endif
    float beat = t * WIND_BEAT * (1.0 + _YBR_WindStorm);
    float sway = sin(beat + seed * 6.2832 + dot(root.xz, dir) * 0.12) * 0.5 + 0.5;
    float across = sin(beat * 0.63 + seed * 11.0) * 0.3;
    float bend = (WIND_SWAY * (0.25 + 0.75 * sway) + WIND_GUST * gust) * h2 * storm;
    float2 offset = (dir + float2(-dir.y, dir.x) * across) * bend;

    float near = saturate((38.0 - toCamera) / 16.0);
    float wave = dot(p, float3(2.3, 1.7, 3.1)) + seed * 6.2832;
    offset += float2(sin(beat * WIND_RIPPLE_X + wave), cos(beat * WIND_RIPPLE_Z + wave * 1.3)) * WIND_RIPPLE * (0.5 + gust) * min(height, 1.5) * near * storm;

    p.xz += offset;
    p.y -= length(offset) * 0.3 * min(height, 1.0);
    return TransformWorldToObject(p);
}

// URP names the vertex position differently per pass: DepthOnlyPass.hlsl says "position",
// the others "positionOS". A pass that differs defines OZ_WIND_POSITION before including this file.
#ifndef OZ_WIND_POSITION
    #define OZ_WIND_POSITION positionOS
#endif

#define OZ_WIND_VERTEX(name, inner) \
    Varyings name(Attributes input) \
    { \
        UNITY_SETUP_INSTANCE_ID(input); \
        input.OZ_WIND_POSITION.xyz = OzWindOS(input.OZ_WIND_POSITION.xyz); \
        return inner(input); \
    }
#else
#define OZ_WIND_VERTEX(name, inner) \
    Varyings name(Attributes input) \
    { \
        return inner(input); \
    }
#endif
#endif
