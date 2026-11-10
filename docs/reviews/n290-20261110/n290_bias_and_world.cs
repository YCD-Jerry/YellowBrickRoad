// N-290: the Mobile tier's LOD bias to 3, the PC tier's (the commander's decision, 2026-11-10: quality first, no cut for the web), written
// through the QualitySettings API and saved. Then the World scene with Chapter 4's tile, its own sun and fog, from the user's spot at the first
// gulf and 10 and 30 m back, in both tiers. Restores the active tier. Stops after 150 s.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var started = System.DateTime.Now; bool Late() => (System.DateTime.Now - started).TotalSeconds > 150;
var sb = new System.Text.StringBuilder();
int keep = UnityEngine.QualitySettings.GetQualityLevel();
UnityEngine.QualitySettings.SetQualityLevel(0, false);
sb.Append("Mobile lodBias was " + UnityEngine.QualitySettings.lodBias);
UnityEngine.QualitySettings.lodBias = 3f;
UnityEngine.QualitySettings.SetQualityLevel(keep, false);
UnityEditor.AssetDatabase.SaveAssets();
var qs = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
var levels = qs.FindProperty("m_QualitySettings");
for (int i = 0; i < levels.arraySize; i++) sb.Append(", " + levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue + " " + levels.GetArrayElementAtIndex(i).FindPropertyRelative("lodBias").floatValue);
sb.Append("\n");

var world = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var tile = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEditor.SceneManagement.EditorSceneManager.SetActiveScene(world);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
UnityEngine.Vector3 off = UnityEngine.Vector3.zero; foreach (var r in tile.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) off = r.transform.position;
UnityEngine.Light sun = null; foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None)) if (l.type == UnityEngine.LightType.Directional && (sun == null || l.intensity > sun.intensity)) sun = l;
sb.Append("sun " + (sun != null ? sun.name + " shadows " + sun.shadows : "none") + ", fog " + UnityEngine.RenderSettings.fog + " " + UnityEngine.RenderSettings.fogMode + "\n");
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false); cam.targetTexture = rt; cam.aspect = 960f / 540f;
var dir = "D:/GameDev/_wip/n290/";
void Shot(string name, float back)
{
    if (Late()) { sb.Append(name + ": skipped, late\n"); return; }
    var at = off + new UnityEngine.Vector3(1f, 0f, -14f - back); at.y = (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 60f, UnityEngine.Vector3.down, out var h, 200f, ~(1 << 2)) ? h.point.y : off.y) + 1.7f;
    cam.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(0f, -0.08f, 1f)));
    cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    int bark = 0; var px = tex.GetPixels32(); for (int y = 180; y < 540; y++) for (int x = 0; x < 960; x++) { var c = px[y * 960 + x]; if (c.r > c.g + 12 && c.g > c.b && c.r > 60 && c.r < 200) bark++; }
    System.IO.File.WriteAllBytes(dir + name + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 85));
    sb.Append(name + ": bark-coloured pixels " + bark + "\n");
}
for (int q = 0; q < UnityEngine.QualitySettings.names.Length; q++)
{
    UnityEngine.QualitySettings.SetQualityLevel(q, true);
    var n = UnityEngine.QualitySettings.names[q];
    Shot("world_" + n + "_at_gulf", 0f); Shot("world_" + n + "_10m_back", 10f); Shot("world_" + n + "_30m_back", 30f);
}
UnityEngine.QualitySettings.SetQualityLevel(keep, true);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
sb.Append("seconds " + (System.DateTime.Now - started).TotalSeconds.ToString("F0") + "\n");
System.IO.File.WriteAllText(dir + "bias_and_world.txt", sb.ToString());
return sb.ToString();
