if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
// The people stand in their idle, not their bind pose; without forceMatrixRecalculationPerRender a Camera.Render keeps the old skin.
foreach (var r_ in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) r_.forceMatrixRecalculationPerRender = true;
foreach (var a_ in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None)) { if (a_.runtimeAnimatorController == null || !a_.gameObject.activeInHierarchy) continue; a_.Rebind(); foreach (var p_ in a_.parameters) if (p_.name == "Speed") a_.SetFloat("Speed", 0f); for (int i_ = 0; i_ < 30; i_++) a_.Update(0.1f); }
var info = "";
var box = new UnityEngine.Bounds(new UnityEngine.Vector3(14f, 5f, 60f), new UnityEngine.Vector3(20f, 10f, 22f));
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) {
  if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
  if (!box.Intersects(r.bounds)) continue;
  var p = r.transform; var path = p.name; int up = 0; while (p.parent != null && up < 3) { p = p.parent; path = p.name + "/" + path; up++; }
  if (r.bounds.size.x > 200f) continue;
  if (path.Contains("Clouds")) continue;
  info += path + " c " + r.bounds.center.ToString("F1") + " s " + r.bounds.size.ToString("F1") + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : "null") + "\n";
}
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Collider>(UnityEngine.FindObjectsSortMode.None)) {
  if (!box.Intersects(c.bounds) || c.bounds.size.x > 200f) continue;
  info += "COLLIDER " + c.name + " " + c.GetType().Name + " c " + c.bounds.center.ToString("F1") + " s " + c.bounds.size.ToString("F1") + " trig " + c.isTrigger + "\n";
}
return info;
