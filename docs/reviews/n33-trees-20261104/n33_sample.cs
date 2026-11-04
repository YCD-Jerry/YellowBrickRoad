// N-33: how much the woods move, at fixed time steps (_YBR_WindClock), in the World with tiles 3 and 4. Never saved.
// 0.1 s a frame, 20 frames, at two road stops looking up into the crowns: mean change per frame and how much of the picture changes,
// with shadows and without, and a repeat with the clock held (anything else that moves: LOD, the shader's own time).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/n33_tag.txt").Trim();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
for (int n = 3; n <= 4; n++) UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch" + n + "_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.Physics.SyncTransforms();
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
if (active != "World") return "active scene is " + active;
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/n33-trees-20261104/" + tag; System.IO.Directory.CreateDirectory(dir);
var sb = new System.Text.StringBuilder();
var atm = new YBR.WorldMap.ChunkAtmosphere[5]; var rot = new UnityEngine.Quaternion[5];
foreach (var a in UnityEngine.Object.FindObjectsByType<YBR.WorldMap.ChunkAtmosphere>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{ int ch = a.gameObject.scene.name[2] - '0'; atm[ch] = a; rot[ch] = a.transform.rotation; }
var sun = UnityEngine.GameObject.Find("Sun").GetComponent<UnityEngine.Light>();
var volA = UnityEngine.GameObject.Find("ChapterLightA").GetComponent<UnityEngine.Rendering.Volume>();
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox; cam.fieldOfView = 60f;
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.volumeLayerMask = ~0;
int W = 960, H = 540; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var oldFade = UnityEngine.LODGroup.crossFadeAnimationDuration;
int k_Clock = UnityEngine.Shader.PropertyToID("_YBR_WindClock");
foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;

// ---- What the trees are ----
{
    var heights = new System.Collections.Generic.List<float>();
    var trees = new System.Collections.Generic.HashSet<UnityEngine.Transform>();
    int moved = 0;
    foreach (var lod in UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsSortMode.None))
    {
        if (lod.gameObject.scene.name != "Ch3_Tile") continue;
        var levels = lod.GetLODs(); if (levels.Length == 0) continue;
        foreach (var r in levels[0].renderers)
        {
            if (r == null) continue;
            bool wind = false; foreach (var m in r.sharedMaterials) if (m != null && m.IsKeywordEnabled("_WIND_TREE")) wind = true;
            if (!wind) continue;
            moved++;
            heights.Add(r.bounds.max.y - r.transform.position.y);
            break;
        }
    }
    heights.Sort();
    if (heights.Count > 0) sb.AppendLine($"tile 3 wind trees {moved}; height above their origin m: min {heights[0]:F1} median {heights[heights.Count / 2]:F1} p90 {heights[heights.Count * 9 / 10]:F1} max {heights[heights.Count - 1]:F1}");
    sb.AppendLine("breath global now " + UnityEngine.Shader.GetGlobalFloat("_YBR_WindBreath") + ", storm " + UnityEngine.Shader.GetGlobalFloat("_YBR_WindStorm"));
}

void Light(int ch)
{
    var A = atm[ch];
    sun.transform.rotation = rot[ch] * A.SunRotation; sun.color = A.SunColor; sun.intensity = A.SunIntensity; sun.shadowStrength = A.ShadowStrength;
    UnityEngine.RenderSettings.ambientMode = A.AmbientMode; UnityEngine.RenderSettings.ambientSkyColor = A.AmbientSky; UnityEngine.RenderSettings.ambientEquatorColor = A.AmbientEquator; UnityEngine.RenderSettings.ambientGroundColor = A.AmbientGround;
    UnityEngine.RenderSettings.fog = A.Fog; UnityEngine.RenderSettings.fogMode = A.FogMode; UnityEngine.RenderSettings.fogColor = A.FogColor; UnityEngine.RenderSettings.fogDensity = A.FogDensity;
    volA.sharedProfile = A.Profile; volA.weight = 1f;
    UnityEngine.DynamicGI.UpdateEnvironment();
}
UnityEngine.Color32[] Grab()
{
    cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    return tex.GetPixels32();
}
void Run(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float step, bool save)
{
    cam.transform.position = from; cam.transform.LookAt(at);
    UnityEngine.Shader.SetGlobalFloat(k_Clock, 100f); cam.targetTexture = rt; cam.Render(); cam.Render(); cam.targetTexture = null;
    UnityEngine.Color32[] last = null; float sum = 0f, peak = 0f, pctSum = 0f; int frames = 0;
    var heat = new byte[W * H];
    for (int i = 0; i <= 20; i++)
    {
        UnityEngine.Shader.SetGlobalFloat(k_Clock, 100f + i * step);
        var px = Grab();
        if (save && (i == 0 || i == 10)) System.IO.File.WriteAllBytes(dir + "/" + name + "_f" + i + ".png", tex.EncodeToPNG());
        if (last != null)
        {
            long d = 0; int moved = 0;
            for (int p = 0; p < px.Length; p++)
            {
                int dd = (System.Math.Abs(px[p].r - last[p].r) + System.Math.Abs(px[p].g - last[p].g) + System.Math.Abs(px[p].b - last[p].b)) / 3;
                d += dd; if (dd > 8) moved++;
                if (dd > heat[p]) heat[p] = (byte)UnityEngine.Mathf.Min(dd, 255);
            }
            float mean = d / (float)px.Length; sum += mean; if (mean > peak) peak = mean; pctSum += 100f * moved / px.Length; frames++;
        }
        last = px;
    }
    sb.AppendLine($"{name} step {step:F2}: mean change {sum / frames:F2}/255 a frame, peak {peak:F2}, {pctSum / frames:F1}% of pixels change by more than 8");
    if (save)
    {
        var shown = new UnityEngine.Color32[W * H];
        for (int p = 0; p < shown.Length; p++) { byte v = (byte)UnityEngine.Mathf.Min(heat[p] * 4, 255); shown[p] = new UnityEngine.Color32(v, v, v, 255); }
        var h = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); h.SetPixels32(shown); h.Apply();
        System.IO.File.WriteAllBytes(dir + "/" + name + "_heat.png", h.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(h);
    }
}
float Ground(float x, float z) { float y = 0f; foreach (var hit in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(x, 200f, z), UnityEngine.Vector3.down, 400f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) if (hit.collider.name == "Ground" && hit.point.y > y) y = hit.point.y; return y; }
try
{
    UnityEngine.LODGroup.crossFadeAnimationDuration = 0.001f;
    var stops = new[] { ("ch3", 3, 2f, 344f), ("ch4", 4, 0f, 445f) };
    foreach (var (name, ch, x, z) in stops)
    {
        Light(ch);
        float y = Ground(x, z) + 1.6f;
        var from = new UnityEngine.Vector3(x, y, z); var at = new UnityEngine.Vector3(x + 4f, y + 9f, z + 25f);
        var shadows = sun.shadows;
        UnityEngine.Shader.SetGlobalFloat("_YBR_WindStorm", 0f);
        Run(name + "_held", from, at, 0f, false);
        Run(name + "_wind", from, at, 0.1f, true);
        sun.shadows = UnityEngine.LightShadows.None;
        Run(name + "_wind_noshadow", from, at, 0.1f, false);
        sun.shadows = shadows;
        UnityEngine.Shader.SetGlobalFloat("_YBR_WindStorm", 1f);
        Run(name + "_wind_stale_storm", from, at, 0.1f, true);
        UnityEngine.Shader.SetGlobalFloat("_YBR_WindStorm", 0f);
    }
}
finally
{
    UnityEngine.Shader.SetGlobalFloat(k_Clock, 0f);
    UnityEngine.LODGroup.crossFadeAnimationDuration = oldFade;
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
}
System.IO.File.WriteAllText(dir + "/numbers.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "done";
