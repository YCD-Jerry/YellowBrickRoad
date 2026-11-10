// N-290: one tree of each kind on Chapter 4's tile, drawn alone (moved to layer 31, camera sees only that) in each quality tier, from
// 10 to 120 m, and with each LOD forced at 40 m: how many pixels it covers. Which level goes missing in which tier. Restores the tier and layers.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder(); var started = System.DateTime.Now; bool Late() => (System.DateTime.Now - started).TotalSeconds > 150;
int keep = UnityEngine.QualitySettings.GetQualityLevel();
var trees = new System.Collections.Generic.Dictionary<string, UnityEngine.LODGroup>();
foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
    if (g.name.StartsWith("SM_Tree_") || g.name.StartsWith("SM_Rock") || g.name == "SM_UG_Shrub") if (!trees.ContainsKey(g.name)) trees[g.name] = g;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.black; cam.cullingMask = 1 << 31;
var sun = new UnityEngine.GameObject("TmpSun").AddComponent<UnityEngine.Light>(); sun.type = UnityEngine.LightType.Directional; sun.intensity = 1.5f; sun.transform.rotation = UnityEngine.Quaternion.Euler(50f, 30f, 0f);
var rt = new UnityEngine.RenderTexture(256, 256, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(256, 256, UnityEngine.TextureFormat.RGB24, false); cam.targetTexture = rt;
int Pixels() { cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 256, 256), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; int n = 0; foreach (var c in tex.GetPixels32()) if (c.r + c.g + c.b > 6) n++; return n; }
foreach (var kv in trees)
{
    if (Late()) { sb.Append("stopped at 150 s" + System.Environment.NewLine); break; }
    var g = kv.Value; var layers = new System.Collections.Generic.Dictionary<UnityEngine.GameObject, int>();
    foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) { layers[t.gameObject] = t.gameObject.layer; t.gameObject.layer = 31; }
    var lods = g.GetLODs(); var mid = g.transform.TransformPoint(g.localReferencePoint);
    sb.Append(kv.Key + " (" + lods.Length + " levels; materials " + string.Join(" / ", lods.Select(l => string.Join("+", l.renderers.Where(r => r != null).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.shader.name).Distinct()))) + ")\n");
    for (int q = 0; q < UnityEngine.QualitySettings.names.Length; q++)
    {
        UnityEngine.QualitySettings.SetQualityLevel(q, true);
        sb.Append("  " + UnityEngine.QualitySettings.names[q] + " (bias " + UnityEngine.QualitySettings.lodBias + "):");
        foreach (var d in new[] { 10f, 20f, 30f, 45f, 60f, 90f, 120f })
        {
            cam.transform.position = mid + new UnityEngine.Vector3(0f, 1f, -d); cam.transform.LookAt(mid);
            sb.Append(" " + d + "m " + Pixels());
        }
        sb.Append(" | forced at 40 m:");
        cam.transform.position = mid + new UnityEngine.Vector3(0f, 1f, -40f); cam.transform.LookAt(mid);
        for (int l = 0; l < lods.Length; l++) { g.ForceLOD(l); sb.Append(" LOD" + l + " " + Pixels()); }
        g.ForceLOD(-1);
        sb.Append("\n");
    }
    foreach (var kv2 in layers) kv2.Key.layer = kv2.Value;
}
UnityEngine.QualitySettings.SetQualityLevel(keep, true);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(sun.gameObject); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
System.IO.Directory.CreateDirectory("D:/GameDev/_wip/n290");
System.IO.File.WriteAllText("D:/GameDev/_wip/n290/lod_test.txt", sb.ToString());
return "written, tier back to " + UnityEngine.QualitySettings.names[UnityEngine.QualitySettings.GetQualityLevel()];
