// Balloon phase 1, motion-lab fixed-time samples (edit mode, nothing saved): the ride as BalloonRideDirector flies it with no key held
// (speed 3.5 m/s eased in over 6 s, SmoothDamp 1.8 s, yaw turning at most 4 deg/s, its sway and slow bob; past the end 13 s of climb),
// simulated at 1/30 s and rendered from the camera's starting place (behind Dorothy, 6.5 m, 12 deg down, never turned by the player).
// MODE "lapse": one frame per second of ride time; "start" / "end": 6 s at 15 fps for the ease-in and the climb. Resumable: files there are skipped.
const string MODE = "lapse";
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
if (UnityEngine.SceneManagement.SceneManager.sceneCount < 7) return "run p1_open.cs first";
var deadline = System.DateTime.Now.AddSeconds(150);
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/balloon-phase1-20261111/motion_" + MODE; System.IO.Directory.CreateDirectory(dir);
var rideRoot = UnityEngine.GameObject.Find("BalloonRide");
var director = rideRoot.GetComponent<YBR.WorldMap.BalloonRideDirector>();
var woods = rideRoot.GetComponentInChildren<YBR.WorldMap.BalloonRideWoods>();
var balloon = rideRoot.transform.Find("Balloon"); var stand = balloon.Find("Stand");
var rig = UnityEngine.Object.FindFirstObjectByType<YBR.WorldMap.WorldRig>();
// ---- the flight, simulated ----
const float dt = 1f / 30f, speed = 3.5f, easeIn = 6f, smooth = 1.8f, turn = 4f, climbHeight = 32f, outro = 13f;
float length = director.Length;
var ats = new System.Collections.Generic.List<float>(); var yaws = new System.Collections.Generic.List<float>(); var climbs = new System.Collections.Generic.List<float>();
float at = 0f, v = 0f, acc = 0f, clock = 0f; director.PointAt(0f, out var a0); float yaw = UnityEngine.Mathf.Atan2(a0.x, a0.z) * UnityEngine.Mathf.Rad2Deg;
float endOfWay = -1f;
while (true)
{
    float climb = 0f;
    if (at < length)
    {
        float target = speed * UnityEngine.Mathf.SmoothStep(0f, 1f, clock / easeIn);
        v = UnityEngine.Mathf.SmoothDamp(v, target, ref acc, smooth, float.PositiveInfinity, dt);
        at = UnityEngine.Mathf.Min(at + v * dt, length);
        if (at >= length) endOfWay = clock;
    }
    else
    {
        float t = clock - endOfWay;
        if (t > outro) break;
        v = UnityEngine.Mathf.MoveTowards(v, speed * 0.35f, dt);
        at += v * dt;
        climb = climbHeight * UnityEngine.Mathf.SmoothStep(0f, 1f, t / outro);
    }
    director.PointAt(at, out var ahead);
    yaw = UnityEngine.Mathf.MoveTowardsAngle(yaw, UnityEngine.Mathf.Atan2(ahead.x, ahead.z) * UnityEngine.Mathf.Rad2Deg, turn * dt);
    ats.Add(at); yaws.Add(yaw); climbs.Add(climb);
    clock += dt;
}
float total = ats.Count * dt;
var sb = new System.Text.StringBuilder();
sb.AppendLine($"way {length:F0} m, end of way at {endOfWay:F1} s, ride {total:F1} s");
// ---- rendering ----
var atm = new YBR.WorldMap.ChunkAtmosphere[6]; var chunkRot = new UnityEngine.Quaternion[6];
foreach (var a in UnityEngine.Object.FindObjectsByType<YBR.WorldMap.ChunkAtmosphere>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{ int ch = a.gameObject.scene.name[2] - '0'; if (ch >= 1 && ch <= 5) { atm[ch] = a; chunkRot[ch] = a.transform.rotation; } }
var worldAtm = UnityEngine.Object.FindFirstObjectByType<YBR.WorldMap.WorldAtmosphere>();
var oneSky = (UnityEngine.Material)new UnityEditor.SerializedObject(worldAtm).FindProperty("m_Sky").objectReferenceValue;
var sun = UnityEngine.GameObject.Find("Sun").GetComponent<UnityEngine.Light>();
var volA = UnityEngine.GameObject.Find("ChapterLightA").GetComponent<UnityEngine.Rendering.Volume>();
var volB = UnityEngine.GameObject.Find("ChapterLightB").GetComponent<UnityEngine.Rendering.Volume>();
var gradeVol = UnityEngine.GameObject.Find("Grade").GetComponent<UnityEngine.Rendering.Volume>();
var gradeClone = UnityEngine.Object.Instantiate(gradeVol.sharedProfile);
gradeClone.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var gradeAdj); gradeAdj.saturation.value = YBR.Narrative.Ch1DoorLight.k_OzSaturation; gradeVol.sharedProfile = gradeClone;
float Band = YBR.WorldMap.SeamBlend.Band;
void Light(float z)
{
    z = UnityEngine.Mathf.Clamp(z, -50f, 760f);
    int here = YBR.WorldMap.WorldLayout.ChapterAt(z), a = here, b = here; float w = 0f;
    if (YBR.WorldMap.SeamBlend.SeamAfter(here, out float after) && z > after - Band) { b = here + 1; w = YBR.WorldMap.SeamBlend.Weight(z, after); }
    else if (YBR.WorldMap.SeamBlend.SeamAfter(here - 1, out float before) && z < before + Band) { a = here - 1; w = YBR.WorldMap.SeamBlend.Weight(z, before); }
    var A = atm[a]; var B = atm[b];
    float sunW = w; if (a == 1 && b == 2 && YBR.WorldMap.SeamBlend.SeamAfter(1, out float first)) sunW = UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.InverseLerp(first, first + 28f, z));
    sun.transform.rotation = UnityEngine.Quaternion.Slerp(chunkRot[a] * A.SunRotation, chunkRot[b] * B.SunRotation, sunW);
    sun.color = UnityEngine.Color.Lerp(A.SunColor, B.SunColor, w); sun.intensity = UnityEngine.Mathf.Lerp(A.SunIntensity, B.SunIntensity, w); sun.shadowStrength = UnityEngine.Mathf.Lerp(A.ShadowStrength, B.ShadowStrength, w);
    var lead = w < 0.5f ? A : B;
    UnityEngine.RenderSettings.ambientMode = lead.AmbientMode;
    UnityEngine.RenderSettings.ambientSkyColor = UnityEngine.Color.Lerp(A.AmbientSky, B.AmbientSky, w);
    UnityEngine.RenderSettings.ambientEquatorColor = UnityEngine.Color.Lerp(A.AmbientEquator, B.AmbientEquator, w);
    UnityEngine.RenderSettings.ambientGroundColor = UnityEngine.Color.Lerp(A.AmbientGround, B.AmbientGround, w);
    UnityEngine.RenderSettings.fog = lead.Fog; UnityEngine.RenderSettings.fogMode = lead.FogMode;
    UnityEngine.RenderSettings.fogColor = UnityEngine.Color.Lerp(A.FogColor, B.FogColor, w);
    UnityEngine.RenderSettings.fogDensity = UnityEngine.Mathf.Lerp(A.FogDensity, B.FogDensity, w);
    UnityEngine.RenderSettings.skybox = oneSky != null ? oneSky : lead.Skybox;
    volA.sharedProfile = A.Profile; volB.sharedProfile = B.Profile; bool same = A.Profile == B.Profile; volA.weight = same ? 1f : 1f - w; volB.weight = same ? 0f : w;
}
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = YBR.WorldMap.BalloonRideDirector.FarClip; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox; cam.fieldOfView = 60f;
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.volumeLayerMask = ~0;
int W = 960, H = 540; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var oldAsync = UnityEditor.ShaderUtil.allowAsyncCompilation; var oldFade = UnityEngine.LODGroup.crossFadeAnimationDuration;
int made = 0; string stopped = null;
var times = new System.Collections.Generic.List<float>();
if (MODE == "lapse") for (float t = 0f; t < total; t += 1f) times.Add(t);
else if (MODE == "start") for (float t = 0f; t < 6f; t += 1f / 15f) times.Add(t);
else for (float t = UnityEngine.Mathf.Max(0f, endOfWay - 1f); t < UnityEngine.Mathf.Min(total, endOfWay + 12f); t += 1f / 15f) times.Add(t);
try
{
    UnityEditor.ShaderUtil.allowAsyncCompilation = false; UnityEngine.LODGroup.crossFadeAnimationDuration = 0.001f;
    foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;
    var player = rig.Player.transform;
    bool posed = false;
    float camYaw = yaws[0];
    for (int f = 0; f < times.Count; f++)
    {
        var file = $"{dir}/f{f:D4}.jpg";
        if (System.IO.File.Exists(file)) continue;
        if (System.DateTime.Now > deadline) { stopped = $"frame {f}"; break; }
        float t = times[f]; int i = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.RoundToInt(t / dt), 0, ats.Count - 1);
        var p = director.PointAt(ats[i], out _);
        p.y += climbs[i] + 0.3f * UnityEngine.Mathf.Sin(t * 0.35f);
        balloon.SetPositionAndRotation(p, UnityEngine.Quaternion.Euler(1.6f * UnityEngine.Mathf.Sin(t * 0.8f), yaws[i], 1.2f * UnityEngine.Mathf.Sin(t * 0.6f)));
        player.SetPositionAndRotation(stand.position, stand.rotation);
        if (rig.Toto != null) rig.Toto.transform.SetPositionAndRotation(player.TransformPoint(new UnityEngine.Vector3(0f, 0.72f, 0.3f)), player.rotation * UnityEngine.Quaternion.Euler(0f, 80f, 0f));
        if (!posed) { foreach (var an in player.GetComponentsInChildren<UnityEngine.Animator>()) if (an.runtimeAnimatorController != null) { an.Rebind(); an.Update(0.5f); } posed = true; }
        // The orbit keeps its world yaw (the player turns it, nothing else): behind her as the ride began.
        var q = UnityEngine.Quaternion.Euler(12f, camYaw, 0f);
        var pivot = player.position + UnityEngine.Vector3.up * 1.2f;
        cam.transform.SetPositionAndRotation(pivot - q * UnityEngine.Vector3.forward * 6.5f, q);
        Light(p.z); UnityEngine.DynamicGI.UpdateEnvironment();
        cam.targetTexture = rt; woods.Draw(cam); cam.Render(); woods.Draw(cam); cam.Render();
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        System.IO.File.WriteAllBytes(file, tex.EncodeToJPG(85));
        System.IO.File.AppendAllText(dir + "/frames.tsv", $"{f}\t{t:F2}\t{ats[i]:F1}\t{p.x:F1}\t{p.y:F1}\t{p.z:F1}\t{yaws[i]:F1}\n");
        made++;
    }
}
finally
{
    UnityEditor.ShaderUtil.allowAsyncCompilation = oldAsync; UnityEngine.LODGroup.crossFadeAnimationDuration = oldFade;
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
}
sb.AppendLine($"{MODE}: {times.Count} frames, made {made}" + (stopped != null ? $", stopped at {stopped}: run again" : ", all done"));
return sb.ToString();
