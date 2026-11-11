// Balloon phase 0 (docs/design/balloon_ride.md 4.1): from 25, 35 and 45 m over each chapter, looking along the road, east, west,
// back north and down; and eye height for comparison. For each: a JPG, the render time (median of 5, each synced by a one-pixel
// ReadPixels), renderers and triangles in view. Lighting as WorldAtmosphere would set it (copied from world_road_shots.cs).
// Edit mode only, nothing saved. Own deadline: stops after ~150 s and says where; run again to go on (existing shots are skipped).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "World" || UnityEngine.SceneManagement.SceneManager.sceneCount < 6) return "run p0_open.cs first";
var deadline = System.DateTime.Now.AddSeconds(150);
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/balloon-phase0-20261111"; System.IO.Directory.CreateDirectory(dir);
var log = dir + "/numbers.tsv";
if (!System.IO.File.Exists(log)) System.IO.File.WriteAllText(log, "shot\tchapter\theight_m\tview\trender_ms_median\trenderers_in_view\ttris_in_view_k\n");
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
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox; cam.fieldOfView = 60f;   // the World rig's far clip (WorldBuilder.cs:295)
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.volumeLayerMask = ~0;
int W = 1280, H = 720; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var px1 = new UnityEngine.Texture2D(1, 1, UnityEngine.TextureFormat.RGB24, false);
var sb = new System.Text.StringBuilder();
float Band = YBR.WorldMap.SeamBlend.Band;
void Light(float z)
{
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
var renderers = UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None);
var indexCache = new System.Collections.Generic.Dictionary<UnityEngine.Mesh, long>();
long Tris(UnityEngine.Mesh m) { if (m == null) return 0; if (indexCache.TryGetValue(m, out var v)) return v; long c = 0; for (int s = 0; s < m.subMeshCount; s++) c += (long)m.GetIndexCount(s); c /= 3; indexCache[m] = c; return c; }
string Shot(string name, int chapter, float height, string view, UnityEngine.Vector3 from, UnityEngine.Quaternion look)
{
    var file = dir + "/" + name + ".jpg";
    if (System.IO.File.Exists(file)) return null;
    Light(from.z); UnityEngine.DynamicGI.UpdateEnvironment();
    cam.transform.SetPositionAndRotation(from, look); cam.targetTexture = rt;
    cam.Render(); cam.Render();
    var times = new double[5];
    for (int i = 0; i < 5; i++)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        cam.Render(); UnityEngine.RenderTexture.active = rt; px1.ReadPixels(new UnityEngine.Rect(0, 0, 1, 1), 0, 0); px1.Apply(); UnityEngine.RenderTexture.active = null;
        times[i] = sw.Elapsed.TotalMilliseconds;
    }
    System.Array.Sort(times);
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(file, tex.EncodeToJPG(88));
    var planes = UnityEngine.GeometryUtility.CalculateFrustumPlanes(cam);
    int inView = 0; long tris = 0;
    foreach (var r in renderers)
    {
        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
        if (!UnityEngine.GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
        inView++; var f = r.GetComponent<UnityEngine.MeshFilter>(); if (f != null) tris += Tris(f.sharedMesh);
    }
    var line = $"{name}\t{chapter}\t{height:F0}\t{view}\t{times[2]:F1}\t{inView}\t{tris / 1000}";
    System.IO.File.AppendAllText(log, line + "\n");
    return line;
}
// The yellow road's middle at a world z.
var lanes = new System.Collections.Generic.List<UnityEngine.Vector2[]>();
foreach (var road in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None))
{
    if (!road.name.Contains("Yellow")) continue;
    var chunk = road.GetComponentInParent<YBR.WorldMap.ChunkRoot>();
    var pts = road.Points; if (pts == null || pts.Length < 2) continue;
    var l = new UnityEngine.Vector2[pts.Length];
    for (int i = 0; i < pts.Length; i++) { var p3 = new UnityEngine.Vector3(pts[i].x, 0f, pts[i].y); if (chunk != null) p3 = chunk.ToWorld(p3); l[i] = new UnityEngine.Vector2(p3.x, p3.z); }
    lanes.Add(l);
}
float RoadX(float z) { float best = 1e9f, x = 0f; foreach (var pts in lanes) foreach (var p in pts) { float d = UnityEngine.Mathf.Abs(p.y - z); if (d < best) { best = d; x = p.x; } } return x; }
float Ground(float x, float z) { float y = 0f; foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, 200f, z), UnityEngine.Vector3.down, 400f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) if (h.collider.name == "Ground" && h.point.y > y) y = h.point.y; return y; }
float zTop = -1e9f, zBottom = 1e9f; foreach (var pts in lanes) foreach (var p in pts) { if (p.y > zTop) zTop = p.y; if (p.y < zBottom) zBottom = p.y; }
var zs = new float[6];
for (int n = 1; n <= 5; n++)
{
    float lo = n == 1 ? zBottom : YBR.WorldMap.WorldLayout.EntryWorldZ(n), hi = n == 5 ? zTop : YBR.WorldMap.WorldLayout.EntryWorldZ(n + 1);
    zs[n] = (lo + hi) / 2f;
}
sb.AppendLine($"lanes {lanes.Count}, road z {zBottom:F0}..{zTop:F0}, stops " + string.Join(" ", zs));
var oldFade = UnityEngine.LODGroup.crossFadeAnimationDuration; var oldAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
int made = 0; string stoppedAt = null;
try
{
    UnityEngine.LODGroup.crossFadeAnimationDuration = 0.001f; UnityEditor.ShaderUtil.allowAsyncCompilation = false;
    foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;
    for (int n = 5; n >= 1 && stoppedAt == null; n--)
    {
        float z = zs[n], x = RoadX(z) + 6f;   // a few metres off the road, so the road shows below
        // The balloon goes south (toward Chapter 1): "ahead" is -z.
        var views = new (string v, UnityEngine.Quaternion q)[]
        {
            ("ahead", UnityEngine.Quaternion.Euler(14f, 180f, 0f)),
            ("east", UnityEngine.Quaternion.Euler(16f, 90f, 0f)),
            ("west", UnityEngine.Quaternion.Euler(16f, 270f, 0f)),
            ("back", UnityEngine.Quaternion.Euler(10f, 0f, 0f)),
            ("down", UnityEngine.Quaternion.Euler(62f, 200f, 0f)),
        };
        foreach (var h in new[] { 35f, 25f, 45f })
            foreach (var (v, q) in views)
            {
                if (h != 35f && (v == "back" || v == "down")) continue;
                if (System.DateTime.Now > deadline) { stoppedAt = $"ch{n} {h} {v}"; break; }
                var r = Shot($"ch{n}_{h:F0}m_{v}", n, h, v, new UnityEngine.Vector3(x, Ground(x, z) + h, z), q);
                if (r != null) { sb.AppendLine(r); made++; }
            }
        if (stoppedAt == null && System.DateTime.Now <= deadline)
        {
            float ex = RoadX(z);
            var r = Shot($"ch{n}_eye_ahead", n, 1.6f, "eye", new UnityEngine.Vector3(ex, Ground(ex, z) + 1.6f, z), UnityEngine.Quaternion.Euler(2f, 180f, 0f));
            if (r != null) { sb.AppendLine(r); made++; }
        }
    }
}
finally
{
    UnityEngine.LODGroup.crossFadeAnimationDuration = oldFade; UnityEditor.ShaderUtil.allowAsyncCompilation = oldAsync;
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(px1);
}
sb.AppendLine($"made {made}" + (stoppedAt != null ? $", stopped at {stoppedAt}: run again" : ", all done"));
return sb.ToString();
