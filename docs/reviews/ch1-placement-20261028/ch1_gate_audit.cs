if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
var opened = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
bool wasOpen = opened.IsValid() && opened.isLoaded;
var scene = wasOpen ? opened : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
var sb = new System.Text.StringBuilder();
try
{
    var all = new System.Collections.Generic.List<UnityEngine.Transform>();
    foreach (var root in scene.GetRootGameObjects()) all.AddRange(root.GetComponentsInChildren<UnityEngine.Transform>(true));
    var fencesRoot = all.Find(x => x.name == "Fences");
    var boxes = new System.Collections.Generic.List<UnityEngine.BoxCollider>();
    foreach (UnityEngine.Transform bay in fencesRoot) boxes.Add(bay.GetComponent<UnityEngine.BoxCollider>());
    string s_last = "";
    YBR.Gameplay.RoadPath s_road = null;
    foreach (var t in all) { var rp = t.GetComponent<YBR.Gameplay.RoadPath>(); if (rp != null && (s_road == null || rp.Length > s_road.Length)) s_road = rp; }
    bool Hit(UnityEngine.Vector3 p, float pad)
    {
        foreach (var b in boxes)
        {
            var l = b.transform.InverseTransformPoint(p) - b.center;
            var h = b.size * 0.5f;
            if (UnityEngine.Mathf.Abs(l.x) < h.x + pad && UnityEngine.Mathf.Abs(l.z) < h.z + pad) { s_last = "bayAlong=" + s_road.Locate(b.transform.position, out _).ToString("0.0") + " " + b.transform.position.ToString("0.00") + " fwd=" + b.transform.right.ToString("0.00") + " local=" + l.ToString("0.00"); return true; }
        }
        return false;
    }
    var roads = new System.Collections.Generic.List<YBR.Gameplay.RoadPath>();
    foreach (var t in all) { var rp = t.GetComponent<YBR.Gameplay.RoadPath>(); if (rp != null) roads.Add(rp); }
    foreach (var t in all)
    {
        if (t.name != "MunchkinHouse" || t.position.z > 0) continue;
        // straight from the door (-z, 3 m out) to the nearest road point; also how wide the opening is there
        var door = t.position + t.TransformDirection(UnityEngine.Vector3.back) * 3f;
        float bestA = 999; UnityEngine.Vector3 bestP = door;
        foreach (var r in roads) { float al = r.Locate(door, out float ac); if (ac < bestA) { bestA = ac; bestP = r.PointAt(al); } }
        int hits = 0;
        for (float s = 0; s <= 1f; s += 0.02f) { var p = UnityEngine.Vector3.Lerp(door, bestP, s); p.y = 0.4f; p.y = YBR.Gameplay.OzLand.GroundHeight(p.x, p.z) + 0.4f; if (Hit(p, 0.35f)) hits++; }
        // opening width along the fence line: walk sideways from the crossing point
        sb.Append("house " + t.position.ToString("0") + " yardAlong=" + s_road.Locate(t.position, out _).ToString("0.0") + " door=" + door.ToString("0.0") + " road=" + bestP.ToString("0.0") + " blocked=" + hits + "/51 last=" + s_last + "\n");
    }
}
finally
{
    if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
return sb.ToString();
