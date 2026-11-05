if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-review-20261105/r3/";
System.IO.Directory.CreateDirectory(root);
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
foreach (var r_ in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) r_.forceMatrixRecalculationPerRender = true;
foreach (var a_ in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None)) { if (a_.runtimeAnimatorController == null || !a_.gameObject.activeInHierarchy) continue; a_.Rebind(); foreach (var p_ in a_.parameters) if (p_.name == "Speed") a_.SetFloat("Speed", 0f); for (int i_ = 0; i_ < 30; i_++) a_.Update(0.1f); }
var info = "scene " + sc.name + "\n";
// people
var people = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
  if ((t.name.StartsWith("EC_") || t.name.StartsWith("OZ_")) && t.GetComponent<UnityEngine.CapsuleCollider>() != null || t.name.StartsWith("EC_Stander") || t.name == "EC_Maid") { if (!people.Contains(t)) people.Add(t); }
foreach (var p in people) info += "PERSON " + p.name + " active=" + p.gameObject.activeInHierarchy + " pos=" + p.position.ToString("F2") + " yaw=" + p.eulerAngles.y.ToString("F0") + "\n";
// colliders at the hall benches / columns
foreach (var c in new[] { new UnityEngine.Vector3(8f, 0.7f, 78.6f), new UnityEngine.Vector3(-8f, 0.7f, 78.6f), new UnityEngine.Vector3(8f, 0.7f, 85f), new UnityEngine.Vector3(-8f, 0.7f, 85f) }) {
  var hits = UnityEngine.Physics.OverlapBox(c, new UnityEngine.Vector3(0.6f, 0.5f, 1.9f), UnityEngine.Quaternion.identity, ~0, UnityEngine.QueryTriggerInteraction.Ignore);
  info += "COLL @" + c.ToString("F1") + ": ";
  foreach (var h in hits) info += h.name + "(" + h.GetType().Name + (h.enabled ? "" : ",off") + ") ";
  info += "\n";
}
// hall furniture: names of renderers inside hall bounds that look like a bench/divan/sofa
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None))
  if (r.name.IndexOf("Hall", System.StringComparison.OrdinalIgnoreCase) >= 0 || r.name.IndexOf("EC2_Hall") >= 0) info += "HALLRENDERER " + r.name + " enabled=" + r.enabled + " mats=" + r.sharedMaterials.Length + "\n";
// pairs of people closer than 0.7 m
for (int i = 0; i < people.Count; i++) for (int j = i + 1; j < people.Count; j++) { var d = UnityEngine.Vector3.Distance(people[i].position, people[j].position); if (d < 0.8f && people[i].gameObject.activeInHierarchy && people[j].gameObject.activeInHierarchy) info += "CLOSE " + people[i].name + " / " + people[j].name + " " + d.ToString("F2") + "\n"; }
people.Clear();
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", 1f);
UnityEngine.Rendering.Universal.ColorAdjustments adj = null; var vol = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Rendering.Volume>(); if (vol != null) vol.sharedProfile.TryGet(out adj);
var filter0 = adj != null ? adj.colorFilter.value : UnityEngine.Color.white; var sat0 = adj != null ? adj.saturation.value : 0f;
if (adj != null) { adj.colorFilter.value = new UnityEngine.Color(0.94f, 1f, 0.94f); adj.saturation.value = 10f; }
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 to, float fov = 60f) {
  cam.fieldOfView = fov; cam.transform.position = from; cam.transform.LookAt(to);
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.Delete(root + name + ".png"); System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE FAILED " + name + " " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
try {
  Shot("h1_hall_from_door", V(0f, 1.7f, 73.3f), V(0f, 2.8f, 90f), 72f);
  Shot("h2_hall_east", V(3f, 1.7f, 80f), V(8f, 1.2f, 78.6f), 62f);
  Shot("h3_hall_west", V(-3f, 1.7f, 80f), V(-8f, 1.2f, 78.6f), 62f);
  Shot("h4_hall_ceiling", V(0f, 1.7f, 76f), V(-8f, 6f, 85f), 70f);
  Shot("h5_hall_corner", V(-5f, 1.7f, 89f), V(-9.5f, 2f, 73.5f), 70f);
  Shot("g1_guest_a", V(-10f, 1.7f, 77f), V(-17f, 1.4f, 76.5f), 70f);
  Shot("g2_guest_b", V(-17.4f, 1.7f, 79f), V(-13f, 1f, 75.5f), 70f);
  Shot("g3_guest_wardrobe", V(-14.5f, 1.6f, 78f), V(-16.5f, 1.2f, 75.9f), 62f);
  Shot("t1_throne", V(0f, 1.7f, 94f), V(0f, 2.2f, 108f), 70f);
  Shot("t2_throne_floor", V(2f, 1.7f, 100f), V(0f, 0.1f, 104f), 70f);
  Shot("t3_throne_wall", V(0f, 1.7f, 104f), V(-10f, 6f, 108f), 70f);
  Shot("c1_corridor", V(0f, 1.7f, 91.2f), V(0f, 2f, 97f), 70f);
  Shot("c2_corridor_to_hall", V(0f, 1.7f, 97f), V(0f, 2f, 90f), 70f);
  int n = 0;
  foreach (var p in people) {
    if (!p.gameObject.activeInHierarchy) continue;
    bool maid = p.name == "EC_Maid"; bool fem = p.name.Contains("_F") || maid || p.name.Contains("Lady");
    if (!(maid || fem)) continue;
    var back = p.position - p.forward * 2.3f + UnityEngine.Vector3.up * 1.3f;
    var front = p.position + p.forward * 2.3f + UnityEngine.Vector3.up * 1.3f;
    Shot("p" + (n++) + "_" + p.name + "_back", back, p.position + UnityEngine.Vector3.up * 1.1f, 45f);
    if (maid) Shot("p_" + p.name + "_front", front, p.position + UnityEngine.Vector3.up * 1.1f, 45f);
  }
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", 0f); if (adj != null) { adj.colorFilter.value = filter0; adj.saturation.value = sat0; } }
// drop my sampling: reload from disk, so the scene is clean
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
System.IO.File.WriteAllText(root + "info.txt", info);
return info;
