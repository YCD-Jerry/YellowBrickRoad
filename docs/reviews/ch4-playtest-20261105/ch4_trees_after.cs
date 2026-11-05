// N-130 after the seam fill went: trees per 1000 m2 by band on Chapter 4's tile, and pictures of the chop and the deck to set against the user's screenshots 59 and 60. Edit mode, nothing saved (hand_back drops it).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEngine.Vector3 off = UnityEngine.Vector3.zero; foreach (var r in a.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) off = r.transform.position;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder(); var bands = new[] { -50f, -30f, -10f, 10f, 30f }; var count = new int[4];
foreach (var r in a.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<UnityEngine.Transform>(true))
{
    if (!t.name.StartsWith("SM_Tree_") || t.name.Contains("_LOD") || t.parent == null || t.parent.name.StartsWith("SM_Tree_")) continue;
    float x = t.position.x - off.x, z = t.position.z - off.z; if (UnityEngine.Mathf.Abs(x) > 56f) continue;
    for (int i = 0; i < 4; i++) if (z >= bands[i] && z < bands[i + 1]) count[i]++;
}
for (int i = 0; i < 4; i++) sb.Append("z " + bands[i] + ".." + bands[i + 1] + ": " + count[i] + " trees, " + (count[i] * 1000f / (112f * 20f)).ToString("F1") + " per 1000 m2\n");
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.fieldOfView = 55f; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.6f, 0.7f, 0.8f);
var sun = new UnityEngine.GameObject("TmpSun").AddComponent<UnityEngine.Light>(); sun.type = UnityEngine.LightType.Directional; sun.intensity = 1.6f; sun.transform.rotation = UnityEngine.Quaternion.Euler(50f, 30f, 0f);
var rt = new UnityEngine.RenderTexture(1100, 620, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(1100, 620, UnityEngine.TextureFormat.RGB24, false); cam.targetTexture = rt; cam.aspect = 1100f / 620f;
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/";
void Shot(string name, float x, float y, float z, float lx, float ly, float lz) { var at = off + new UnityEngine.Vector3(x, y, z); cam.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(off + new UnityEngine.Vector3(lx, ly, lz) - at)); cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1100, 620), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); }
Shot("after_chop", 1.5f, 2.2f, 6.5f, 5.2f, 3f, 12f);
Shot("after_gulf_from_bank", 3.2f, 2.2f, 8.5f, 3.2f, 1f, 22f);
Shot("after_gulf_from_side", -6f, 3f, 12f, 4f, 0f, 19f);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(sun.gameObject); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
System.IO.File.WriteAllText(dir + "trees_after.txt", sb.ToString());
return sb.ToString();
