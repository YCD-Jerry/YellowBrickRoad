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
    UnityEngine.Bounds RB(UnityEngine.Transform t)
    {
        var rs = t.GetComponentsInChildren<UnityEngine.Renderer>();
        if (rs.Length == 0) return new UnityEngine.Bounds(t.position, UnityEngine.Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    var roads = new System.Collections.Generic.List<YBR.Gameplay.RoadPath>();
    foreach (var t in all) { var rp = t.GetComponent<YBR.Gameplay.RoadPath>(); if (rp != null) roads.Add(rp); }
    sb.Append("roads=" + roads.Count + "\n");
    float RoadGap(UnityEngine.Vector3 p) { float best = 999f; foreach (var r in roads) { r.Locate(p, out float a); best = UnityEngine.Mathf.Min(best, a - r.HalfWidth); } return best; }
    // solid colliders
    var solids = new System.Collections.Generic.List<UnityEngine.Collider>();
    foreach (var t in all) foreach (var c in t.GetComponents<UnityEngine.Collider>()) if (!c.isTrigger && c.enabled && !(c is UnityEngine.MeshCollider) && !t.name.StartsWith("Wall")) solids.Add(c);
    sb.Append("solid colliders=" + solids.Count + "\n");
    // houses
    foreach (var t in all)
    {
        if (t.name != "MunchkinHouse") continue;
        var b = RB(t); var p = t.position;
        float gMin = 99, gMax = -99;
        foreach (var dx in new[]{-2.5f,0f,2.5f}) foreach (var dz in new[]{-2.5f,0f,2.5f}) { float g = YBR.Gameplay.OzLand.GroundHeight(p.x+dx,p.z+dz); gMin = UnityEngine.Mathf.Min(gMin,g); gMax = UnityEngine.Mathf.Max(gMax,g); }
        var cap = t.GetComponent<UnityEngine.CapsuleCollider>();
        sb.Append("HOUSE " + p.ToString("0.0") + " yaw=" + t.eulerAngles.y.ToString("0") + " size=" + b.size.ToString("0.00") + " minY-pos=" + (b.min.y - p.y).ToString("0.00") + " groundSpread=" + gMin.ToString("0.00") + ".." + gMax.ToString("0.00") + " posY=" + p.y.ToString("0.00") + " cap r=" + (cap? cap.radius:0).ToString("0.0") + " roadGap=" + RoadGap(p).ToString("0.0") + " scale=" + t.lossyScale.x.ToString("0.00") + "\n");
        // the -z side faces where?
        var door = t.TransformDirection(UnityEngine.Vector3.back);
        sb.Append("   doorDir(-z)=" + door.ToString("0.0"));
        // nearest road point direction
        float bestA = 999; UnityEngine.Vector3 bestP = p;
        foreach (var r in roads) { float al = r.Locate(p, out float ac); if (ac < bestA) { bestA = ac; bestP = r.PointAt(al); } }
        var toRoad = (bestP - p); toRoad.y = 0; sb.Append(" toRoad=" + toRoad.normalized.ToString("0.0") + "\n");
        foreach (var c in solids)
        {
            if (c.transform.IsChildOf(t)) continue;
            if (cap != null && c.bounds.Intersects(cap.bounds)) sb.Append("   overlaps " + c.transform.parent?.name + "/" + c.name + " at " + c.transform.position.ToString("0.0") + "\n");
        }
    }
    // fences
    var fencesRoot = all.Find(x => x.name == "Fences");
    if (fencesRoot != null)
    {
        int onRoad = 0, floating = 0, sunk = 0, overlapTree = 0; float minGap = 99;
        foreach (UnityEngine.Transform bay in fencesRoot)
        {
            var b = RB(bay);
            // check both ends' ground
            var a = bay.position; var e = bay.TransformPoint(new UnityEngine.Vector3(2f,0,0));
            float ga = YBR.Gameplay.OzLand.GroundHeight(a.x,a.z), ge = YBR.Gameplay.OzLand.GroundHeight(e.x,e.z);
            if (a.y - ga > 0.05f || e.y - ge > 0.12f) floating++;
            if (ge - e.y > 0.3f) sunk++;
            float gap = UnityEngine.Mathf.Min(RoadGap(a), RoadGap(e), RoadGap((a+e)/2));
            minGap = UnityEngine.Mathf.Min(minGap, gap); if (gap < 0.2f) { onRoad++; sb.Append("   fence on road at " + a.ToString("0.0") + " gap=" + gap.ToString("0.00") + "\n"); }
            var col = bay.GetComponent<UnityEngine.BoxCollider>();
            foreach (var c in solids) if (c != col && !c.transform.IsChildOf(fencesRoot) && col != null && c.bounds.Intersects(col.bounds)) { overlapTree++; if (overlapTree < 12) sb.Append("   fence " + a.ToString("0.0") + " hits " + c.transform.parent?.name + "/" + c.name + "\n"); }
        }
        var first = fencesRoot.GetChild(0); var fb = RB(first);
        sb.Append("FENCES n=" + fencesRoot.childCount + " size0=" + fb.size.ToString("0.00") + " onRoad=" + onRoad + " floatingEnd=" + floating + " sunkEnd=" + sunk + " hits=" + overlapTree + " minRoadGap=" + minGap.ToString("0.0") + "\n");
    }
    var sunRoot = all.Find(x => x.name == "Sunflowers");
    if (sunRoot != null)
    {
        int onRoad = 0, inSolid = 0; float hmin = 99, hmax = 0;
        foreach (UnityEngine.Transform f in sunRoot)
        {
            var b = RB(f); hmin = UnityEngine.Mathf.Min(hmin, b.size.y); hmax = UnityEngine.Mathf.Max(hmax, b.size.y);
            if (RoadGap(f.position) < 0.3f) { onRoad++; sb.Append("   sunflower on road " + f.position.ToString("0.0") + "\n"); }
            var stem = new UnityEngine.Bounds(f.position + UnityEngine.Vector3.up * 0.5f, new UnityEngine.Vector3(0.2f, 1f, 0.2f));
            foreach (var c in solids) if (c.bounds.Intersects(stem) && c.GetComponent<UnityEngine.BoxCollider>() == null) { inSolid++; sb.Append("   sunflower " + f.position.ToString("0.0") + " in " + c.transform.parent?.name + "/" + c.name + "\n"); }
            float g = YBR.Gameplay.OzLand.GroundHeight(f.position.x, f.position.z); if (UnityEngine.Mathf.Abs(f.position.y - g) > 0.05f) sb.Append("   sunflower off ground " + (f.position.y-g).ToString("0.00") + "\n");
        }
        sb.Append("SUNFLOWERS n=" + sunRoot.childCount + " height " + hmin.ToString("0.00") + ".." + hmax.ToString("0.00") + " onRoad=" + onRoad + " inSolid=" + inSolid + "\n");
    }
    // figures
    foreach (var t in all)
    {
        if (!(t.name.StartsWith("Munchkin") && t.name != "MunchkinHouse") && !t.name.StartsWith("Witch") && t.name != "Player" && t.name != "Toto") continue;
        if (t.parent != null && (t.parent.name.StartsWith("Munchkin") || t.parent.name.StartsWith("Witch"))) continue;
        var b = RB(t); var cap = t.GetComponent<UnityEngine.CapsuleCollider>(); var cc = t.GetComponent<UnityEngine.CharacterController>();
        float g = YBR.Gameplay.OzLand.GroundHeight(t.position.x, t.position.z);
        sb.Append("FIG " + t.name + " pos=" + t.position.ToString("0.0") + " active=" + t.gameObject.activeInHierarchy + " h=" + b.size.y.ToString("0.00") + " feet-ground=" + (b.min.y - g).ToString("0.00") + " root-ground=" + (t.position.y - g).ToString("0.00") + " cap=" + (cap? cap.height.ToString("0.0") + "/" + cap.radius.ToString("0.00") : cc ? "cc" : "none") + " rb=" + (t.GetComponent<UnityEngine.Rigidbody>() ? (t.GetComponent<UnityEngine.Rigidbody>().isKinematic ? "kin" : "dyn") : "no") + "\n");
    }
    // birds
    foreach (var t in all)
    {
        if (!t.name.StartsWith("Bird") || t.name == "BirdSong") continue;
        var b = RB(t);
        sb.Append("BIRD " + t.name + " pos=" + t.position.ToString("0.0") + " size=" + b.size.ToString("0.00") + " col=" + (t.GetComponentInChildren<UnityEngine.Collider>() != null) + "\n");
    }
    // tree near bird spot
    foreach (var t in all)
    {
        if (t.parent == null || t.parent.name != "Trees") continue;
        if (UnityEngine.Vector2.Distance(new UnityEngine.Vector2(t.position.x, t.position.z), new UnityEngine.Vector2(8, -9)) > 1.5f || t.name.StartsWith("Bird")) continue;
        var b = RB(t); sb.Append("BIRDTREE " + t.name + " bounds min=" + b.min.ToString("0.0") + " max=" + b.max.ToString("0.0") + "\n");
    }
    // the big house
    foreach (var t in all) if (t.name == "House" || t.name == "SM_House" || t.name == "Cabin") { var b = RB(t); sb.Append("CABIN " + t.name + " pos=" + t.position.ToString("0.0") + " size=" + b.size.ToString("0.0") + "\n"); }
}
finally
{
    if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
return sb.ToString();
