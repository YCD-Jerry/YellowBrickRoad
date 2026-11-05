// N-100: the fallen tree on the joined map. Chapter 4's and Chapter 5's tiles open together, the tree laid as Ch4Director.TreeFalls leaves it, the deck on. How much of it is under the ground, band by band, and pictures. Edit mode, nothing saved (hand_back drops it).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch5_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
UnityEngine.Vector3 off = UnityEngine.Vector3.zero; foreach (var r in a.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) off = r.transform.position;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
float lies = System.Convert.ToSingle(typeof(YBR.Narrative.Ch4Director).GetField("k_TreeLies", flags).GetRawConstantValue());
var tree = (UnityEngine.Transform)ser.FindProperty("m_BridgeTree").objectReferenceValue; var lands = (UnityEngine.Transform)ser.FindProperty("m_TreeLandsAt").objectReferenceValue;
tree.SetPositionAndRotation(lands.position, tree.rotation * UnityEngine.Quaternion.Euler(lies, 0f, 0f));
var near = (UnityEngine.MeshFilter)ser.FindProperty("m_TreeNear").objectReferenceValue; var lying = (UnityEngine.Mesh)ser.FindProperty("m_TreeLying").objectReferenceValue; near.sharedMesh = lying;
((UnityEngine.GameObject)ser.FindProperty("m_BridgeDeck").objectReferenceValue).SetActive(true);
UnityEngine.Physics.SyncTransforms();
const int solid = ~(1 << 2);
var sb = new System.Text.StringBuilder("k_TreeLies " + lies + "\n");
var bandAll = new int[60]; var bandUnder = new int[60]; var deepest = new float[60]; var top = new float[60]; for (int i = 0; i < 60; i++) top[i] = -99f;
var groundCache = new System.Collections.Generic.Dictionary<long, float>();
float Ground(float x, float z) { long k = ((long)UnityEngine.Mathf.RoundToInt(x * 2f) << 32) ^ (uint)UnityEngine.Mathf.RoundToInt(z * 2f); if (groundCache.TryGetValue(k, out float g)) return g; g = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, off.y + 40f, z), UnityEngine.Vector3.down, out var h, 120f, solid) ? h.point.y : -99f; groundCache[k] = g; return g; }
foreach (var mf in tree.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
{
    if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || !mf.gameObject.activeInHierarchy) continue;
    var m = mf.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices;
    for (int i = 0; i < v.Length; i += 3)
    {
        var p = m.MultiplyPoint3x4(v[i]); int band = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt(p.z - off.z), 0, 59); float g = Ground(p.x, p.z); if (g < -50f) continue;
        bandAll[band]++; if (p.y < g) { bandUnder[band]++; if (g - p.y > deepest[band]) deepest[band] = g - p.y; } if (p.y - g > top[band]) top[band] = p.y - g;
    }
}
for (int z = 22; z < 45; z++) if (bandAll[z] > 0) sb.Append("  z " + z + ": " + bandAll[z] + " points, " + (100 * bandUnder[z] / bandAll[z]) + "% under the ground, deepest " + deepest[z].ToString("F2") + " m, highest " + top[z].ToString("F2") + " m\n");
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.fieldOfView = 55f; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.6f, 0.7f, 0.8f);
var sun = new UnityEngine.GameObject("TmpSun").AddComponent<UnityEngine.Light>(); sun.type = UnityEngine.LightType.Directional; sun.intensity = 1.6f; sun.transform.rotation = UnityEngine.Quaternion.Euler(50f, 30f, 0f);
var rt = new UnityEngine.RenderTexture(1100, 620, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(1100, 620, UnityEngine.TextureFormat.RGB24, false); cam.targetTexture = rt; cam.aspect = 1100f / 620f;
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/";
void Shot(string name, float x, float y, float z, float lx, float ly, float lz) { var at = off + new UnityEngine.Vector3(x, y, z); cam.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(off + new UnityEngine.Vector3(lx, ly, lz) - at)); cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1100, 620), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); }
Shot("tree_from_the_ramp_foot", 0.8f, 1.5f, 28.8f, 3.2f, 0.2f, 30f);
Shot("tree_from_the_west", -4f, 1.5f, 28f, 3.2f, 0f, 30f);
Shot("tree_on_the_way_north", 0.5f, 1.5f, 33f, 3f, 0f, 27f);
Shot("tree_from_the_deck", 3.2f, 2.1f, 23f, 3.2f, 0.3f, 32f); Shot("tree_above", 3f, 14f, 29.9f, 3f, 0f, 30f); Shot("tree_above_near", 1.5f, 5f, 28f, 3f, 0f, 30.5f); Shot("tree_low_east", 7f, 1.5f, 30f, 2f, 0f, 29f); foreach (var hide in new[] { "BridgeLog" }) { } Shot("tree_ramp_foot_high", 0.8f, 2.5f, 27.5f, 3.2f, 0f, 30f);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(sun.gameObject); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
System.IO.File.WriteAllText(dir + "tree_on_seam.txt", sb.ToString());
foreach (var scene in new[] { a }) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return sb.ToString();
