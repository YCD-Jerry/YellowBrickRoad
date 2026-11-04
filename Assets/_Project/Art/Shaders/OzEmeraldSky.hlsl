// The Emerald City's sky as a function, so its glass can reflect the same sky it stands under without a cubemap.
// _EC_Spectacled (global, 0-1): Chapter 6's director raises it with the spectacles. Book XI: "even the sky above the City had a green tint".
// Without them: ART-090, a warm gold horizon into a soft blue, never navy. With them: ART-150, lime gold into sea green.
#ifndef YBR_OZ_EMERALD_SKY
#define YBR_OZ_EMERALD_SKY

float _EC_Spectacled;

half3 EmeraldSkyGradient(float3 dir)
{
    float y = max(dir.y, 0.0);
    float low = smoothstep(0.0, 0.2, y);
    float high = smoothstep(0.08, 1.0, y);
    half3 horizon = lerp(half3(1.0, 0.82, 0.46), half3(0.88, 0.88, 0.42), _EC_Spectacled);
    half3 middle = lerp(half3(0.55, 0.72, 0.84), half3(0.56, 0.84, 0.62), _EC_Spectacled);
    half3 zenith = lerp(half3(0.16, 0.38, 0.8), half3(0.17, 0.54, 0.6), _EC_Spectacled);
    half3 colour = lerp(lerp(horizon, middle, low), zenith, high);
    // Under the horizon only haze: the land hides it, and a reflection looking down sees a soft ground light.
    return lerp(colour, horizon * half3(0.62, 0.66, 0.5), smoothstep(0.0, -0.18, dir.y));
}

// The sun's glow in the air round it, warm; no disc.
half3 EmeraldSunGlow(float3 dir, float3 toSun)
{
    float d = saturate(dot(dir, toSun));
    return half3(1.0, 0.86, 0.6) * (0.22 * pow(d, 6.0) + 0.5 * pow(d, 48.0));
}

#endif
