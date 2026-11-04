// Plants right in front of the camera dissolve (N-50: broad leaves and grass filled the view and hid the subtitles). A screen-door by eye depth, in the colour and depth passes and not the
// shadow pass, so a plant the camera has gone through still throws its shadow. By fragment rather than by plant: only the part of it that is in the way goes.
#ifndef YBR_OZ_NEAR_FADE_INCLUDED
#define YBR_OZ_NEAR_FADE_INCLUDED

#define OZ_NEAR_GONE 0.9    // m from the camera: nothing left of it nearer than this
#define OZ_NEAR_WHOLE 2.0   // m: all of it from here on
#define OZ_NEAR_BELOW 0.7   // m under the camera: from here down to 0.5 m more it stays whatever its distance

// positionCS as the fragment gets it: x, y in pixels and z the depth buffer's. Its w differs between graphics APIs, so the distance comes from z.
void OzNearFade(float4 positionCS)
{
    float eye = LinearEyeDepth(positionCS.z, _ZBufferParams);
    if (eye >= OZ_NEAR_WHOLE)
        return;
    float noise = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
    // Only what stands in the way: looking down from head height at the grass underfoot, it all stays (it left a bald patch at the foot of the frame).
    float3 world = ComputeWorldSpacePosition(positionCS.xy / _ScaledScreenParams.xy, positionCS.z, UNITY_MATRIX_I_VP);
    float below = GetCameraPositionWS().y - world.y;
    float keep = max(saturate((eye - OZ_NEAR_GONE) / (OZ_NEAR_WHOLE - OZ_NEAR_GONE)), saturate((below - OZ_NEAR_BELOW) / 0.5));
    clip(keep - noise);
}

#endif
