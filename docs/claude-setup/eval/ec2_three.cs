if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var round_ = System.IO.File.ReadAllText("D:/GameDev/_eval/ec2_round_name.txt").Trim();
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-compare-20261105/";
System.IO.Directory.CreateDirectory(root);
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
// The people stand in their idle, not their bind pose; without forceMatrixRecalculationPerRender a Camera.Render keeps the old skin.
foreach (var r_ in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) r_.forceMatrixRecalculationPerRender = true;
foreach (var a_ in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None)) { if (a_.runtimeAnimatorController == null || !a_.gameObject.activeInHierarchy) continue; a_.Rebind(); foreach (var p_ in a_.parameters) if (p_.name == "Speed") a_.SetFloat("Speed", 0f); for (int i_ = 0; i_ < 30; i_++) a_.Update(0.1f); }
var info = "scene " + sc.name + "\n";
var skyline = UnityEngine.GameObject.Find("Skyline2");
info += "skyline children " + (skyline != null ? skyline.transform.childCount : -1) + "\n";
foreach (var n in new[] { "EC2_PalacePortal", "SM_EC_PalaceFacade_Frame", "EC2_GrandSpire" }) {
  var g = UnityEngine.GameObject.Find(n);
  if (g == null) { info += n + " MISSING\n"; continue; }
  var rs = g.GetComponentsInChildren<UnityEngine.Renderer>();
  var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
  info += n + " renderers " + rs.Length + " lod " + (g.GetComponent<UnityEngine.LODGroup>() != null) + " x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + " y " + b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1") + " z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1") + "\n";
}
// A shader not yet compiled draws flat cyan: wait for it, or the shot shows a placeholder and looks like a broken shader.
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Rendering.Universal.ColorAdjustments adj = null;
var vol = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Rendering.Volume>();
if (vol != null) vol.sharedProfile.TryGet(out adj);
var filter0 = adj != null ? adj.colorFilter.value : UnityEngine.Color.white;
var sat0 = adj != null ? adj.saturation.value : 0f;
void Shot(string name, float x, float y, float z, float tx, float ty, float tz, float fov = 50f) {
  bool spec = z >= -1f;
  UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", spec ? 1f : 0f);
  if (adj != null) { adj.colorFilter.value = spec ? new UnityEngine.Color(0.94f, 1f, 0.94f) : UnityEngine.Color.white; adj.saturation.value = spec ? 10f : 0f; }
  cam.fieldOfView = fov; cam.transform.position = new UnityEngine.Vector3(x, y, z); cam.transform.LookAt(new UnityEngine.Vector3(tx, ty, tz));
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  // Something holds old images mapped now and then (error 1224): delete first, and a failure costs one image, not the rest of the round.
  try { System.IO.File.Delete(root + name + ".png"); System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "\nSAVE FAILED " + name + " " + e.Message; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
try {
  Shot(round_ + "_street", 0f, 1.7f, 12f, 0f, 16f, 60f, 62f);
  Shot(round_ + "_square", -13f, 1.7f, 53f, 8f, 18f, 74f, 62f);
  Shot(round_ + "_far", 0f, 2.2f, -60f, 4f, 40f, 60f, 60f);
  // What a frame costs at 1080p on this machine: Render and the wait for the GPU (a one-pixel ReadPixels), fastest of ten, the first few thrown away.
  var costs_ = "";
  foreach (var (n_, x_, y_, z_, tx_, ty_, tz_) in new[] { ("street", 0f, 1.7f, 12f, 0f, 16f, 60f), ("square", -13f, 1.7f, 53f, 8f, 18f, 74f), ("far", 0f, 2.2f, -60f, 4f, 40f, 60f), ("throne", 0f, 1.6f, 95f, 0f, 6f, 110f) }) {
    cam.fieldOfView = 62f; cam.transform.position = new UnityEngine.Vector3(x_, y_, z_); cam.transform.LookAt(new UnityEngine.Vector3(tx_, ty_, tz_));
    var rt_ = new UnityEngine.RenderTexture(1920, 1080, 24); var px_ = new UnityEngine.Texture2D(1, 1, UnityEngine.TextureFormat.RGB24, false);
    cam.targetTexture = rt_; UnityEngine.RenderTexture.active = rt_; var all_ = new System.Collections.Generic.List<double>();
    for (int k_ = 0; k_ < 14; k_++) { var w_ = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); px_.ReadPixels(new UnityEngine.Rect(0, 0, 1, 1), 0, 0); px_.Apply(false); w_.Stop(); if (k_ >= 4) all_.Add(w_.Elapsed.TotalMilliseconds); } all_.Sort();
    UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt_.Release(); UnityEngine.Object.DestroyImmediate(px_);
    costs_ += n_ + " best " + all_[0].ToString("F1") + " median " + all_[all_.Count / 2].ToString("F1") + " ms; ";
  }
  System.IO.File.AppendAllText(root + "frame_ms.txt", round_ + ": " + costs_ + "\n");
  info += costs_;
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", 0f); if (adj != null) { adj.colorFilter.value = filter0; adj.saturation.value = sat0; } }
var spire = UnityEngine.GameObject.Find("EC2_GrandSpire");
if (spire != null) {
  var lodg = spire.GetComponent<UnityEngine.LODGroup>();
  foreach (var r in spire.GetComponentsInChildren<UnityEngine.MeshRenderer>()) {
    var mesh = r.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    var uv = mesh.uv; float umax = 0f, vmax = 0f; foreach (var t in uv) { umax = UnityEngine.Mathf.Max(umax, UnityEngine.Mathf.Abs(t.x)); vmax = UnityEngine.Mathf.Max(vmax, UnityEngine.Mathf.Abs(t.y)); }
    var cols = mesh.colors; float cmin = 1f, cmax = 0f; foreach (var c in cols) { cmin = UnityEngine.Mathf.Min(cmin, c.r); cmax = UnityEngine.Mathf.Max(cmax, c.r); }
    info += r.name + " tris " + mesh.triangles.Length / 3 + " uvmax " + umax.ToString("F2") + "," + vmax.ToString("F2") + " colours " + cols.Length + " r " + cmin.ToString("F2") + ".." + cmax.ToString("F2") + " mats";
    foreach (var m in r.sharedMaterials) info += " " + (m != null ? m.name + "(" + (m.mainTexture != null ? m.mainTexture.name : "none") + ")" : "null");
    info += "\n";
  }
}
info += "fog " + UnityEngine.RenderSettings.fog + " " + UnityEngine.RenderSettings.fogMode + " colour " + UnityEngine.RenderSettings.fogColor + " density " + UnityEngine.RenderSettings.fogDensity + " start " + UnityEngine.RenderSettings.fogStartDistance + " end " + UnityEngine.RenderSettings.fogEndDistance + " ambient " + UnityEngine.RenderSettings.ambientMode + " " + UnityEngine.RenderSettings.ambientLight + "\n";
// What stands either side of the palace door: anything whose box takes in a point there, whatever its size.
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) {
  if (!r.enabled) continue;
  var hit = false;
  foreach (var z in new[] { 69f, 70f, 71f, 71.6f }) foreach (var x in new[] { -2.9f, -2.5f, 2.5f, 2.9f }) foreach (var y in new[] { 0.8f, 3f, 6f }) if (r.bounds.Contains(new UnityEngine.Vector3(x, y, z))) hit = true;
  if (!hit) continue;
  var path = r.name; var up = r.transform.parent; while (up != null) { path = up.name + "/" + path; up = up.parent; }
  info += "door side: " + path + " c " + r.bounds.center + " s " + r.bounds.size + " " + r.sharedMaterial?.name + "\n";
}
try { System.IO.File.Delete(root + "info.txt"); System.IO.File.WriteAllText(root + "info.txt", info); } catch { }
return info;
