// N-237: the tree in its pit (建模 SM_TreePit) from the yard and close. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-n237/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
UnityEngine.Vector3 Flat(UnityEngine.Vector3 v) => new UnityEngine.Vector3(v.x, 0f, v.z);
var map = new System.Collections.Generic.Dictionary<string, string>();
foreach (var l in System.IO.File.ReadAllLines("Assets/_Project/Localization/Source/Ch7.tsv")) { var c = l.Split('\t'); if (c.Length >= 3) map[c[0]] = c[1]; }
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(director);
var maze = (YBR.Narrative.Ch7Maze)so.FindProperty("m_Maze").objectReferenceValue;
var witch = (UnityEngine.Transform)so.FindProperty("m_Witch").objectReferenceValue;
var player = ((UnityEngine.Component)so.FindProperty("m_Player").objectReferenceValue).transform;
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false; cam.fieldOfView = 50f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Render(string name)
{
    UnityEngine.Canvas.ForceUpdateCanvases(); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look) { cam.transform.position = from; cam.transform.LookAt(look); Render(name); }
var treeAt = YBR.Narrative.Ch7Director.k_TreeAt;
maze.Pose(0f);
Shot("tree_yard", treeAt + new UnityEngine.Vector3(6f, 4f, -9f), treeAt + UnityEngine.Vector3.up * 3f);
Shot("tree_pit", treeAt + new UnityEngine.Vector3(2.2f, 1.6f, -2.6f), treeAt + UnityEngine.Vector3.up * 0.2f);
Shot("tree_pit_low", treeAt + new UnityEngine.Vector3(-2.6f, 0.9f, -2.2f), treeAt + UnityEngine.Vector3.up * 0.1f);
Shot("tree_pit_top", treeAt + new UnityEngine.Vector3(0.5f, 5f, -1.5f), treeAt);
int kerb = 0; foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.BoxCollider>(UnityEngine.FindObjectsSortMode.None)) if (c.name == "Kerb") kerb++;
sb.Append($"kerb boxes {kerb}\n");
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
