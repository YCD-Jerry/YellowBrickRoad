if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
var s = "";
foreach (var p in new[] { new UnityEngine.Vector3(0f, 1.7f, 73.3f), new UnityEngine.Vector3(0f, 1.7f, 76f), new UnityEngine.Vector3(0f, 2.8f, 78f) }) {
  s += "POINT " + p + "\n";
  foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None))
    if (r.enabled && r.gameObject.activeInHierarchy && r.bounds.Contains(p)) { var par = r.transform.parent; s += "  in " + r.name + " (parent " + (par != null ? par.name : "-") + ") bounds " + r.bounds.size.ToString("F1") + " shadowOnly=" + (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) + "\n"; }
}
foreach (var h in UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(0f, 1.7f, 73.3f), UnityEngine.Vector3.forward, 20f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) s += "RAY " + h.collider.name + " d=" + h.distance.ToString("F2") + "\n";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
return s;
