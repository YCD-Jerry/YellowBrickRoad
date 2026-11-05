// Every scene: meshes gone from MeshFilter, SkinnedMeshRenderer, MeshCollider, a particle system's mesh shape or its mesh particles. What the code makes at run
// time is listed apart (roads on RoadPath, crow and stork wings, the tornado's scar); everything else is LOST. Reads only; ends with World open.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
int totalLost = 0, totalScenes = 0;
foreach (var name in new[] { "MainMenu", "Ch0_Prologue", "Ch1_FirstDay", "World/Ch1_Tile", "Ch2_Scarecrow", "World/Ch2_Tile", "Ch3_TinWoodman", "World/Ch3_Tile", "Ch4_CowardlyLion", "World/Ch4_Tile", "Ch5_PoppyField", "Ch6_EmeraldCity", "World/World" })
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
    var scars = new System.Collections.Generic.HashSet<UnityEngine.Object>();
    foreach (var tornado in UnityEngine.Object.FindObjectsByType<YBR.Narrative.TornadoCutscene>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
        scars.Add(new UnityEditor.SerializedObject(tornado).FindProperty("m_Scar").objectReferenceValue);
    var lost = new System.Collections.Generic.SortedDictionary<string, int>();
    var made = new System.Collections.Generic.SortedDictionary<string, int>();
    void Note(UnityEngine.Component c, string kind, bool runTime)
    {
        var key = kind + " " + (c.transform.parent != null ? c.transform.parent.name + "/" : "") + System.Text.RegularExpressions.Regex.Replace(c.name, "[0-9_]+$", "");
        var into = runTime ? made : lost;
        into[key] = into.TryGetValue(key, out var n) ? n + 1 : 1;
    }
    bool Road(UnityEngine.Component c) => c.GetComponent<YBR.Gameplay.RoadPath>() != null;
    foreach (var root in scene.GetRootGameObjects())
    {
        foreach (var mf in root.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
            if (mf.sharedMesh == null)
            {
                bool wing = (mf.name == "WingLeft" || mf.name == "WingRight") && (mf.GetComponentInParent<YBR.Gameplay.CrowFlight>(true) != null || mf.GetComponentInParent<YBR.Gameplay.StorkFlight>(true) != null);
                Note(mf, "filter", Road(mf) || wing || scars.Contains(mf) || mf.GetComponent("WorldEmerald") != null);
            }
        foreach (var skin in root.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
            if (skin.sharedMesh == null) Note(skin, "skin", false);
        foreach (var col in root.GetComponentsInChildren<UnityEngine.MeshCollider>(true))
            if (col.sharedMesh == null) Note(col, "collider", Road(col));
        foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
        {
            var shape = ps.shape;
            if (shape.enabled && shape.shapeType == UnityEngine.ParticleSystemShapeType.Mesh && shape.mesh == null) Note(ps, "emitter", false);
            if (ps.TryGetComponent<UnityEngine.ParticleSystemRenderer>(out var pr) && pr.renderMode == UnityEngine.ParticleSystemRenderMode.Mesh && pr.mesh == null) Note(ps, "particle", false);
        }
    }
    int count = 0;
    foreach (var kv in lost) count += kv.Value;
    totalLost += count; totalScenes++;
    sb.AppendLine(name + ": " + (count == 0 ? "none lost" : "LOST " + count + ": " + string.Join(", ", System.Linq.Enumerable.Select(lost, kv => kv.Key + " x" + kv.Value)))
        + (made.Count == 0 ? "" : " | run time: " + string.Join(", ", System.Linq.Enumerable.Select(made, kv => kv.Key + " x" + kv.Value))));
}
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
sb.AppendLine("scan complete: scenes " + totalScenes + ", lost " + totalLost);
System.IO.File.WriteAllText("D:/GameDev/_eval/no_mesh_scan.txt", sb.ToString());
return "lost " + totalLost;
