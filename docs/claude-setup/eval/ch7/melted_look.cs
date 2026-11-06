// 建模's SM_WitchMelted where the Witch melts (top of the dais), with the silver shoes, as Ch7DirectorWitch shows it. Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/witch-melted/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(director);
var witch = (UnityEngine.Transform)so.FindProperty("m_Witch").objectReferenceValue;
var clothes = (UnityEngine.GameObject)so.FindProperty("m_WitchClothes").objectReferenceValue;
var shoes = (UnityEngine.GameObject)so.FindProperty("m_WitchShoes").objectReferenceValue;
var puddle = (UnityEngine.GameObject)so.FindProperty("m_Puddle").objectReferenceValue;
// Where she melts: the top of her dais (edit mode keeps her in the kitchen).
var dais = UnityEngine.GameObject.Find("WitchDais");
var db = dais.GetComponentInChildren<UnityEngine.Renderer>().bounds;
foreach (var rr in dais.GetComponentsInChildren<UnityEngine.Renderer>()) db.Encapsulate(rr.bounds);
var at = new UnityEngine.Vector3(db.center.x, db.max.y, db.center.z);
if (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 2f, UnityEngine.Vector3.down, out var hit, 6f)) { sb.Append($"ray hit {hit.collider.name} y {hit.point.y:F3}, top {db.max.y:F3}\n"); at = hit.point; }
clothes.SetActive(true); clothes.transform.position = at;
shoes.SetActive(true); shoes.transform.position = at;
puddle.SetActive(false);
sb.Append($"clothes {clothes.name} child {clothes.transform.childCount} at {at}, renderers {clothes.GetComponentsInChildren<UnityEngine.Renderer>().Length}\n");
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None)) s.enabled = false;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f; cam.enabled = false; cam.fieldOfView = 45f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look)
{
    cam.transform.position = from; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var f = clothes.transform.forward; var r = clothes.transform.right;
var look = at + UnityEngine.Vector3.up * 0.1f;
Shot("ch7_front", at + f * 2.6f + UnityEngine.Vector3.up * 1.5f, look);
Shot("ch7_side", at + r * 2.4f - f * 0.6f + UnityEngine.Vector3.up * 1.3f, look);
Shot("ch7_player", at + (f + r).normalized * 3.6f + UnityEngine.Vector3.up * 1.7f, look);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
