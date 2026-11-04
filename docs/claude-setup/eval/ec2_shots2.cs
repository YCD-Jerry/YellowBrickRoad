if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-look-20261105/";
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
  Shot("a_road_far", 0f, 2.2f, -60f, 4f, 40f, 60f, 60f);
  Shot("b_road_near", 0f, 1.7f, -18f, 2f, 18f, 30f, 60f);
  Shot("c_street", 0f, 1.7f, 12f, 0f, 16f, 60f, 62f);
  Shot("d_square", 0f, 1.7f, 53f, 0f, 20f, 80f, 66f);
  Shot("e_portal", 0f, 1.7f, 58f, 0f, 12f, 72f, 62f);
  Shot("f_door", 0f, 1.6f, 64f, 0f, 4f, 72f, 60f);
  Shot("g_side", -13f, 1.7f, 53f, 8f, 18f, 74f, 62f);
  Shot("h_far", -220f, 60f, -340f, 8f, 60f, 80f, 26f);
  Shot("i_fountain_court", -7f, 1.7f, 54f, 0f, 2.8f, 62f, 62f);
  Shot("j_fountain_street", -2.6f, 1.7f, 24f, 0f, 1.4f, 30f, 62f);
  Shot("k_walk_road", 0f, 1.6f, -60f, 0f, 40f, 105f, 56f);
  Shot("l_walk_street", 0f, 1.6f, 14f, 0f, 44f, 105f, 74f);
  Shot("m_walk_square", 0f, 1.6f, 44f, 0f, 44f, 105f, 80f);
  Shot("n_wall", 9f, 1.6f, -13f, -34f, 7f, 0f, 60f);
  Shot("o_crystal_tele", 0f, 30f, -60f, 62f, 70f, 124f, 18f);
  Shot("p_crystal_near", 30f, 3f, 88f, 62f, 40f, 112f, 70f);
  Shot("h_road_far", 0f, 1.7f, -180f, 8f, 40f, 80f, 40f);
  Shot("q_wall_close", -1.5f, 1.6f, 22f, -5.5f, 3.2f, 27f, 62f);
  Shot("r_floor_close", 0.5f, 1.6f, 30f, 0.2f, 0f, 34f, 62f);
  Shot("s_window_close", 2f, 1.6f, 34f, 6f, 3.6f, 38f, 62f);
  Shot("t_square_side", 12f, 1.6f, 54f, -6f, 16f, 80f, 70f);
  Shot("u_door_near", 0f, 1.6f, 64.5f, 0f, 3.2f, 72f, 60f);
  Shot("v_gate_near", 0f, 1.6f, -9f, 0f, 5f, 0f, 62f);
  Shot("v_gate_side", 5.5f, 1.6f, -5.5f, 0f, 4f, 0.5f, 62f);
  Shot("v_gate_far", 0f, 1.6f, -30f, 0f, 7f, 0f, 50f);
  Shot("v_bell", 3.2f, 1.6f, -3f, 4.5f, 2.6f, -0.7f, 62f);
  Shot("w_room_n", 0.3f, 1.6f, 2.2f, 0f, 3.4f, 7.75f, 78f);
  Shot("w_room_w", 2.2f, 1.6f, 6.9f, -3f, 3f, 3.6f, 78f);
  Shot("w_room_s", 0f, 1.6f, 6.9f, 0f, 4.2f, 1.1f, 78f);
  Shot("x_street_back", 2f, 1.6f, 19.5f, 0f, 6f, 8f, 66f);
  Shot("y_turret", 5.2f, 1.6f, -7f, 8.6f, 9f, -2.1f, 44f);
  Shot("y_arch_under", 0.5f, 1.6f, 16.5f, 0f, 8f, 13.5f, 70f);
  Shot("z_carts", 0f, 1.6f, 36f, 3.4f, 1f, 40f, 50f);
  Shot("u_jamb", -3.6f, 1.6f, 65f, 1f, 4f, 72f, 62f);
  Shot("u_panel", -8.5f, 1.6f, 60f, -8f, 6f, 66f, 62f);
  Shot("zz_road_clear", -4f, 3f, -92f, 6f, 46f, 60f, 44f);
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
