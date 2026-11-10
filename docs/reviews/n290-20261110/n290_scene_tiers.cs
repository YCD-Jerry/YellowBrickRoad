// N-290: Chapter 4's tile as it is (its own sun, fog, everything), from where the user stood at the first gulf and 30 m further back, in each
// quality tier; Mobile again with the sun's shadows off and with the LOD bias at 3, to see which of them brings the trees back. Pictures and a
// count of tree-coloured pixels. Restores the tier, the sun and the bias. Stops after 150 s.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var started = System.DateTime.Now; bool Late() => (System.DateTime.Now - started).TotalSeconds > 150;
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
UnityEngine.Vector3 off = UnityEngine.Vector3.zero; foreach (var r in scene.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) off = r.transform.position;
UnityEngine.Light sun = null; foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None)) if (l.type == UnityEngine.LightType.Directional && (sun == null || l.intensity > sun.intensity)) sun = l;
var sb = new System.Text.StringBuilder("tile at " + off + ", sun " + (sun != null ? sun.name + " shadows " + sun.shadows : "none") + "\n");
int keep = UnityEngine.QualitySettings.GetQualityLevel();
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false); cam.targetTexture = rt; cam.aspect = 960f / 540f;
var dir = "D:/GameDev/_wip/n290/";
System.IO.Directory.CreateDirectory(dir);
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) t.forceMatrixRecalculationPerRender = true;
void Shot(string name, float back)
{
    if (Late()) { sb.Append(name + ": skipped, late\n"); return; }
    var at = off + new UnityEngine.Vector3(1f, 0f, -22f - back); at.y = (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 60f, UnityEngine.Vector3.down, out var h, 200f, ~(1 << 2)) ? h.point.y : off.y) + 1.7f;
    cam.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(0f, -0.08f, 1f)));
    cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    // Bark: brown, red above green and blue, in the upper two thirds (above the grass).
    int bark = 0; var px = tex.GetPixels32(); for (int y = 180; y < 540; y++) for (int x = 0; x < 960; x++) { var c = px[y * 960 + x]; if (c.r > c.g + 12 && c.g > c.b && c.r > 60 && c.r < 200) bark++; }
    System.IO.File.WriteAllBytes(dir + name + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 85));
    sb.Append(name + ": bark-coloured pixels above the grass " + bark + "\n");
}
var shadows = sun != null ? sun.shadows : UnityEngine.LightShadows.None;
for (int q = 0; q < UnityEngine.QualitySettings.names.Length; q++)
{
    UnityEngine.QualitySettings.SetQualityLevel(q, true);
    var n = UnityEngine.QualitySettings.names[q];
    Shot(n + "_at_gulf", 0f); Shot(n + "_30m_back", 30f);
}
UnityEngine.QualitySettings.SetQualityLevel(0, true);
if (sun != null) { sun.shadows = UnityEngine.LightShadows.None; Shot("Mobile_no_sun_shadows_30m_back", 30f); sun.shadows = shadows; }
float bias = UnityEngine.QualitySettings.lodBias; UnityEngine.QualitySettings.lodBias = 3f; Shot("Mobile_bias3_30m_back", 30f); UnityEngine.QualitySettings.lodBias = bias;
UnityEngine.QualitySettings.SetQualityLevel(keep, true);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
sb.Append("seconds " + (System.DateTime.Now - started).TotalSeconds.ToString("F0") + "\n");
System.IO.File.WriteAllText(dir + "scene_tiers.txt", sb.ToString());
return sb.ToString();
