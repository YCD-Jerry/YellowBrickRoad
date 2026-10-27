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
    float worstFloat = 0, worstSink = 0; int bad = 0;
    foreach (UnityEngine.Transform bay in fencesRoot)
    {
        // sample along the bay: lowest point of the bay's bottom vs ground
        float fl = 99, sk = -99;
        for (int i = 0; i <= 4; i++)
        {
            var p = bay.TransformPoint(new UnityEngine.Vector3(0.5f * i, 0, 0));
            float g = YBR.Gameplay.OzLand.GroundHeight(p.x, p.z);
            float d = p.y - g; // + floating, - sunk
            fl = UnityEngine.Mathf.Min(fl, d); sk = UnityEngine.Mathf.Max(sk, d);
        }
        // the posts: at x=0 and x=2
        var a = bay.position; var e = bay.TransformPoint(new UnityEngine.Vector3(2f, 0, 0));
        float da = a.y - YBR.Gameplay.OzLand.GroundHeight(a.x, a.z), de = e.y - YBR.Gameplay.OzLand.GroundHeight(e.x, e.z);
        if (de > 0.04f || de < -0.04f) { bad++; if (bad < 8) sb.Append("bay " + a.ToString("0.0") + " startPost=" + da.ToString("0.00") + " endPost=" + de.ToString("0.00") + "\n"); }
        worstFloat = UnityEngine.Mathf.Max(worstFloat, de); worstSink = UnityEngine.Mathf.Min(worstSink, de);
    }
    // gates: nothing within 1.4 m of each farm house's path to the road
    foreach (var t in all)
    {
        if (t.name != "MunchkinHouse" || t.position.z > 0) continue;
        var door = t.position + t.TransformDirection(UnityEngine.Vector3.back) * 6.0f;
        int near = 0; foreach (UnityEngine.Transform bay in fencesRoot) { var mid = bay.TransformPoint(new UnityEngine.Vector3(1f,0,0)); if (UnityEngine.Vector3.Distance(new UnityEngine.Vector3(mid.x,0,mid.z), new UnityEngine.Vector3(door.x,0,door.z)) < 1.6f) near++; }
        sb.Append("gate of house " + t.position.ToString("0") + " blocked bays=" + near + " | ");
    }
    var keys = new System.Collections.Generic.HashSet<string>(); int dup = 0; foreach (UnityEngine.Transform bay in fencesRoot) if (!keys.Add(bay.position.ToString("0.0"))) dup++;
    sb.Append("\nduplicate bays=" + dup + " | ");
    sb.Append("fence end-post: worst float=" + worstFloat.ToString("0.00") + " worst sink=" + worstSink.ToString("0.00") + " bad=" + bad + "/" + fencesRoot.childCount + "\n");
    // figures, baked
    foreach (var t in all)
    {
        if (t.name != "WitchOfTheNorth" && !(t.name.StartsWith("Munchkin") && t.name.Length == 9) && t.name != "Player" && t.name != "Toto") continue;
        var smrs = t.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
        float lo = 99, hi = -99;
        foreach (var s in smrs)
        {
            var m = new UnityEngine.Mesh(); s.BakeMesh(m, true);
            foreach (var v in m.vertices) { var w = s.transform.TransformPoint(v); lo = UnityEngine.Mathf.Min(lo, w.y); hi = UnityEngine.Mathf.Max(hi, w.y); }
        }
        var vis = t.Find("Visual");
        float baseY = vis != null ? vis.position.y : t.position.y;
        sb.Append("FIG " + t.name + " smr=" + smrs.Length + " baked lo-visualRoot=" + (lo - baseY).ToString("0.000") + " height=" + (hi - lo).ToString("0.00") + "\n");
    }
    // what is near the sunflower in the trunk
    foreach (var t in all) if (t.parent != null && t.parent.name == "Trees" && UnityEngine.Vector3.Distance(t.position, new UnityEngine.Vector3(-15.7f, t.position.y, -149.3f)) < 2f) sb.Append("tree near: " + t.name + " " + t.position.ToString("0.0") + "\n");
}
finally
{
    if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
return sb.ToString();
