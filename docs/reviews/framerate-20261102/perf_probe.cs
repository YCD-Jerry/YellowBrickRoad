// G-13 (2026-11-02): what one frame costs on this machine, in edit mode, nothing saved. Reads "<tag> <x|start> <z> <yaw> <w> <h>" from
// D:/GameDev/_eval/perf/args.txt. For each thing switched off, alternates base and variant renders of the same view (camera.Render, then a
// blocking GPU readback, so the time is CPU submit + GPU done) and writes the medians to perf/<tag>.txt; one 1280x720 shot per variant for pixel diffs.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = System.IO.File.ReadAllText("D:/GameDev/_eval/perf/args.txt").Trim().Split(' ');
string tag = a[0]; float yaw = float.Parse(a[3]); int W = int.Parse(a[4]), H = int.Parse(a[5]);
var wantScene = System.IO.File.ReadAllText("D:/GameDev/_eval/open_scene.txt").Trim(); if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != wantScene) return "WRONG SCENE: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
var only = a.Length > 6 ? new System.Collections.Generic.HashSet<string>(a[6].Split(',')) : null;
var outDir = "D:/GameDev/_eval/perf/" + tag; System.IO.Directory.CreateDirectory(outDir);
var log = new System.Text.StringBuilder();
float x0 = 0f, z0 = 0f;
if (a[1] == "start") { var pl = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.PlayerController>(); if (pl == null) return "no player"; x0 = pl.transform.position.x; z0 = pl.transform.position.z; }
else { x0 = float.Parse(a[1]); z0 = float.Parse(a[2]); }
var flat = new UnityEngine.Vector3(x0, 0f, z0);
float gy = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x0, 300f, z0), UnityEngine.Vector3.down, out var hit0, 600f, ~(1 << 2)) ? hit0.point.y : 0f;
var rp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.QualitySettings.renderPipeline;
var rd = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(rp.name.StartsWith("PC") ? "Assets/Settings/PC_Renderer.asset" : "Assets/Settings/Mobile_Renderer.asset");
var ssao = rd.rendererFeatures.Find(f => f != null && f.name.Contains("Ambient"));
var go = new UnityEngine.GameObject("PerfCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>();
cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f; cam.cullingMask = ~(1 << 31); cam.allowHDR = true;
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
go.transform.SetPositionAndRotation(new UnityEngine.Vector3(x0, gy + 1.5f, z0), UnityEngine.Quaternion.Euler(-4f, yaw, 0f));
var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32); var rtShot = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32);
var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None);
UnityEngine.Renderer[] Where(System.Func<UnityEngine.Renderer, bool> f) { var l = new System.Collections.Generic.List<UnityEngine.Renderer>(); foreach (var r in all) if (f(r)) l.Add(r); return l.ToArray(); }
bool Under(UnityEngine.Transform t, string name) { for (var p = t; p != null; p = p.parent) if (p.name == name) return true; return false; }
bool HasShader(UnityEngine.Renderer r, string s) { foreach (var m in r.sharedMaterials) if (m != null && m.shader.name == s) return true; return false; }
var trees = Where(r => r.name.Contains("SM_Tree") || Under(r.transform, "Trees"));
var under = Where(r => Under(r.transform, "Understorey") || Under(r.transform, "Bushes") || Under(r.transform, "Ferns") || Under(r.transform, "Flowers") || Under(r.transform, "FlowerBeds"));
var clouds = Where(r => HasShader(r, "YBR/OzCloud")); var water = Where(r => HasShader(r, "YBR/OzWater"));
var skinned = Where(r => r is UnityEngine.SkinnedMeshRenderer);
var grass = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.GrassField>(UnityEngine.FindObjectsSortMode.None); var grassLayers = new int[grass.Length]; for (int i = 0; i < grass.Length; i++) grassLayers[i] = grass[i].gameObject.layer;
var lights = UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None);
var addLights = new System.Collections.Generic.List<UnityEngine.Light>(); UnityEngine.Light sun = null; foreach (var l in lights) if (l.enabled && l.gameObject.activeInHierarchy) { if (l.type == UnityEngine.LightType.Directional && sun == null) sun = l; else addLights.Add(l); }
var vols = UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(UnityEngine.FindObjectsSortMode.None);
void VolumeSet<T>(bool on) where T : UnityEngine.Rendering.VolumeComponent { foreach (var v in vols) if (v.sharedProfile != null && v.sharedProfile.TryGet<T>(out var c)) c.active = on; }
void ForceOff(UnityEngine.Renderer[] rs, bool off) { foreach (var r in rs) r.forceRenderingOff = off; }
void SsaoProp(System.Action<UnityEditor.SerializedObject> edit) { var so = new UnityEditor.SerializedObject(ssao); edit(so); so.ApplyModifiedPropertiesWithoutUndo(); rd.SetDirty(); }
var cfg = new System.Collections.Generic.List<(string name, System.Action on, System.Action off)>();
void Add(string n, System.Action on, System.Action off) => cfg.Add((n, on, off));
Add("noGrass", () => { foreach (var g in grass) g.gameObject.layer = 31; }, () => { for (int i = 0; i < grass.Length; i++) grass[i].gameObject.layer = grassLayers[i]; });
Add("noTrees", () => ForceOff(trees, true), () => ForceOff(trees, false));
Add("noUnder", () => ForceOff(under, true), () => ForceOff(under, false));
Add("noClouds", () => ForceOff(clouds, true), () => ForceOff(clouds, false));
Add("noWater", () => ForceOff(water, true), () => ForceOff(water, false));
Add("noSkinned", () => ForceOff(skinned, true), () => ForceOff(skinned, false));
Add("noShadows", () => data.renderShadows = false, () => data.renderShadows = true);
int casc = rp.shadowCascadeCount, smRes = rp.mainLightShadowmapResolution; float sd = rp.shadowDistance;
Add("cascades2", () => rp.shadowCascadeCount = 2, () => rp.shadowCascadeCount = casc);
Add("shadowRes1024", () => rp.mainLightShadowmapResolution = 1024, () => rp.mainLightShadowmapResolution = smRes);
Add("shadowDist30", () => rp.shadowDistance = 30f, () => rp.shadowDistance = sd);
if (sun != null) { var ls = sun.shadows; Add("hardShadows", () => sun.shadows = UnityEngine.LightShadows.Hard, () => sun.shadows = ls); }
Add("noAddLights", () => { foreach (var l in addLights) l.enabled = false; }, () => { foreach (var l in addLights) l.enabled = true; });
if (ssao != null) {
  Add("noSSAO", () => { ssao.SetActive(false); rd.SetDirty(); }, () => { ssao.SetActive(true); rd.SetDirty(); });
  Add("ssaoHalfRes", () => SsaoProp(s => s.FindProperty("m_Settings.Downsample").boolValue = true), () => SsaoProp(s => s.FindProperty("m_Settings.Downsample").boolValue = false));
  Add("ssaoDepthSource", () => SsaoProp(s => s.FindProperty("m_Settings.Source").enumValueIndex = 0), () => SsaoProp(s => s.FindProperty("m_Settings.Source").enumValueIndex = 1));
}
Add("noOpaqueTex", () => data.requiresColorOption = UnityEngine.Rendering.Universal.CameraOverrideOption.Off, () => data.requiresColorOption = UnityEngine.Rendering.Universal.CameraOverrideOption.UsePipelineSettings);
Add("noPost", () => data.renderPostProcessing = false, () => data.renderPostProcessing = true);
Add("noBloom", () => VolumeSet<UnityEngine.Rendering.Universal.Bloom>(false), () => VolumeSet<UnityEngine.Rendering.Universal.Bloom>(true));
Add("noDoF", () => VolumeSet<UnityEngine.Rendering.Universal.DepthOfField>(false), () => VolumeSet<UnityEngine.Rendering.Universal.DepthOfField>(true));
Add("noFXAA", () => data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None, () => data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing);
Add("noHDR", () => cam.allowHDR = false, () => cam.allowHDR = true);
var dpm = rd.depthPrimingMode; Add("depthPrimingForced", () => rd.depthPrimingMode = UnityEngine.Rendering.Universal.DepthPrimingMode.Forced, () => rd.depthPrimingMode = dpm);
var rmode = rd.renderingMode; Add("forwardNotPlus", () => rd.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.Forward, () => rd.renderingMode = rmode);
float bias = UnityEngine.QualitySettings.lodBias; Add("lodBias2", () => UnityEngine.QualitySettings.lodBias = 2f, () => UnityEngine.QualitySettings.lodBias = bias); Add("lodBias1", () => UnityEngine.QualitySettings.lodBias = 1f, () => UnityEngine.QualitySettings.lodBias = bias);
var sky = UnityEngine.RenderSettings.skybox; Add("noSkybox", () => UnityEngine.RenderSettings.skybox = null, () => UnityEngine.RenderSettings.skybox = sky);
var grdMode = rp.gpuResidentDrawerMode; bool grdOcc = rp.gpuResidentDrawerEnableOcclusionCullingInCameras;
Add("GRD", () => rp.gpuResidentDrawerMode = UnityEngine.Rendering.GPUResidentDrawerMode.InstancedDrawing, () => rp.gpuResidentDrawerMode = grdMode);
Add("GRDocclusion", () => { rp.gpuResidentDrawerMode = UnityEngine.Rendering.GPUResidentDrawerMode.InstancedDrawing; rp.gpuResidentDrawerEnableOcclusionCullingInCameras = true; }, () => { rp.gpuResidentDrawerEnableOcclusionCullingInCameras = grdOcc; rp.gpuResidentDrawerMode = grdMode; });
if (ssao != null) Add("ssaoAfterOpaque", () => SsaoProp(s => { s.FindProperty("m_Settings.AfterOpaque").boolValue = true; s.FindProperty("m_Settings.Source").enumValueIndex = 0; }), () => SsaoProp(s => { s.FindProperty("m_Settings.AfterOpaque").boolValue = false; s.FindProperty("m_Settings.Source").enumValueIndex = 1; }));
Add("noWind", () => UnityEngine.Shader.SetGlobalFloat("_YBR_WindStill", 1f), () => UnityEngine.Shader.SetGlobalFloat("_YBR_WindStill", 0f));
var rtSmall = new UnityEngine.RenderTexture(W * 3 / 4, H * 3 / 4, 24, UnityEngine.RenderTextureFormat.ARGB32);
UnityEngine.RenderTexture target = rt;
Add("res75pct", () => target = rtSmall, () => target = rt);
var rt4k = new UnityEngine.RenderTexture(3840, 2160, 24, UnityEngine.RenderTextureFormat.ARGB32); var rtWin = new UnityEngine.RenderTexture(1440, 730, 24, UnityEngine.RenderTextureFormat.ARGB32); var rtWin2 = new UnityEngine.RenderTexture(2880, 1460, 24, UnityEngine.RenderTextureFormat.ARGB32);
Add("as3840x2160", () => target = rt4k, () => target = rt); Add("as2880x1460", () => target = rtWin2, () => target = rt); Add("as1440x730", () => target = rtWin, () => target = rt);

var pixel = new UnityEngine.Texture2D(1, 1, UnityEngine.TextureFormat.RGB24, false); // ReadPixels waits for the GPU and creates nothing (thousands of async readbacks in one blocked frame took the D3D12 device down, 2026-11-03)
(double total, double cpu) Time(int n) { var t = new double[n]; var c = new double[n]; var sw = new System.Diagnostics.Stopwatch(); cam.targetTexture = target; for (int i = 0; i < n; i++) { sw.Restart(); cam.Render(); c[i] = sw.Elapsed.TotalMilliseconds; var was = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = target; pixel.ReadPixels(new UnityEngine.Rect(0, 0, 1, 1), 0, 0); UnityEngine.RenderTexture.active = was; t[i] = sw.Elapsed.TotalMilliseconds; } System.Array.Sort(t); System.Array.Sort(c); return (t[n / 2], c[n / 2]); }
void Shot(string name) { cam.targetTexture = rtShot; cam.Render(); var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rtShot; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = old; System.IO.File.WriteAllBytes(outDir + "/" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); UnityEngine.Object.DestroyImmediate(tex); cam.targetTexture = target; }
bool asyncWas = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false;
try {
  log.AppendLine($"scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} at {x0:0} {gy:0} {z0:0} yaw {yaw} {W}x{H} rp {rp.name} bias {bias} api {UnityEngine.SystemInfo.graphicsDeviceType} gpu {UnityEngine.SystemInfo.graphicsDeviceName}");
  log.AppendLine($"renderers {all.Length} trees {trees.Length} under {under.Length} clouds {clouds.Length} water {water.Length} skinned {skinned.Length} grassFields {grass.Length} lights {lights.Length} addLights {addLights.Count} volumes {vols.Length}");
  int tufts = 0; foreach (var g in grass) tufts += g.TuftCount; log.AppendLine("tufts sown " + tufts);
  Time(6); Time(6);
  var (b0, c0) = Time(15); log.AppendLine($"BASE total {b0:0.0} ms, cpu submit {c0:0.0} ms, grass tufts drawn {YBR.Gameplay.GrassField.LastDrawn}");
  log.AppendLine($"UnityStats batches {UnityEditor.UnityStats.batches} draws {UnityEditor.UnityStats.drawCalls} setpass {UnityEditor.UnityStats.setPassCalls} tris {UnityEditor.UnityStats.triangles} verts {UnityEditor.UnityStats.vertices} shadowCasters {UnityEditor.UnityStats.shadowCasters}");
  Shot("base");
  string Stats() => $"batches {UnityEditor.UnityStats.batches} setpass {UnityEditor.UnityStats.setPassCalls} tris {UnityEditor.UnityStats.triangles / 1000}k casters {UnityEditor.UnityStats.shadowCasters}";
  foreach (var (name, on, off) in cfg) {
    if (only != null && !only.Contains(name)) continue;
    var dB = new System.Collections.Generic.List<double>(); var dV = new System.Collections.Generic.List<double>(); double vc = 0; string vStats = "";
    for (int round = 0; round < 2; round++) { var (bt, _) = Time(7); dB.Add(bt); on(); try { Time(1); var (vt, vcp) = Time(7); dV.Add(vt); vc = vcp; vStats = Stats(); } finally { off(); } }
    dB.Sort(); dV.Sort(); log.AppendLine($"{name,-20} base {dB[0],7:0.0}  variant {dV[0],7:0.0}  saves {dB[0] - dV[0],7:0.0} ms  (cpu {vc:0.0}) {vStats}");
    System.IO.File.WriteAllText(outDir + "/result.txt", log.ToString());
    Time(2); Shot(name + "_a"); on(); try { Time(1); Shot(name); } finally { off(); }
  }
  var (b1, _1) = Time(15); log.AppendLine($"BASE again {b1:0.0} ms");
} finally {
  UnityEditor.ShaderUtil.allowAsyncCompilation = asyncWas;
  cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(go); rt.Release(); rtShot.Release(); rtSmall.Release(); rt4k.Release(); rtWin.Release(); rtWin2.Release();
  rd.SetDirty();
}
System.IO.File.WriteAllText(outDir + "/result.txt", log.ToString());
return "perf done " + tag;
