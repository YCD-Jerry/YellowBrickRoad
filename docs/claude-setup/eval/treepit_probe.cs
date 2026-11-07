if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// What else is drawn in the tree pit (建模, N-237): every renderer whose bounds take in a point inside the pit near the soil's
// height, with its path, mesh, materials and bounds. Read only.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity");
var at = YBR.Narrative.Ch7Director.k_TreeAt;
var info = "";
string Path(UnityEngine.Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
foreach (var p in new[] { at + new UnityEngine.Vector3(0.7f, 0f, 0.4f), at + new UnityEngine.Vector3(-0.6f, 0f, -0.5f), at + new UnityEngine.Vector3(0.2f, 0f, -0.9f) }) {
  info += "point " + p.ToString("F2") + "\n";
  foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) {
    var b = r.bounds;
    if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z || b.min.y > 0.06f || b.max.y < -0.08f) continue;
    var mats = new System.Collections.Generic.List<string>();
    foreach (var m in r.sharedMaterials) mats.Add(m == null ? "NULL" : m.name + "(" + (m.shader ? m.shader.name : "?") + ")");
    var mf = r.GetComponent<UnityEngine.MeshFilter>();
    info += "  " + Path(r.transform) + " [" + r.GetType().Name + "] mesh " + (mf && mf.sharedMesh ? mf.sharedMesh.name : "-") + " mats " + string.Join(",", mats)
          + " bounds y " + b.min.y.ToString("F3") + ".." + b.max.y.ToString("F3") + " size " + b.size.ToString("F2") + " active " + r.gameObject.activeInHierarchy + " enabled " + r.enabled + "\n";
  }
}
return info;
