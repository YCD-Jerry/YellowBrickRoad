// Aunt Em (SK_Em, ART-192) in the prologue: model, height, collider, animation; two shots.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var sb = new System.Text.StringBuilder();
var henry = UnityEngine.GameObject.Find("Environment/Kansas/Em").transform;
var visual = henry.Find("Visual");
float top = 0, bottom = 99;
foreach (var r in visual.GetComponentsInChildren<UnityEngine.Renderer>()) { top = UnityEngine.Mathf.Max(top, r.bounds.max.y); bottom = UnityEngine.Mathf.Min(bottom, r.bounds.min.y); }
var anim = visual.GetComponentInChildren<UnityEngine.Animator>();
var cap = henry.GetComponent<UnityEngine.CapsuleCollider>();
var rb = henry.GetComponent<UnityEngine.Rigidbody>();
sb.AppendLine($"henry at {henry.position.ToString("F2")} yaw {henry.eulerAngles.y:0}; model {UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject))}");
sb.AppendLine($"  bounds y {bottom:0.00}..{top:0.00} (height {top - bottom:0.00} m)  layer {henry.gameObject.layer}");
sb.AppendLine($"  collider {(cap ? $"capsule r{cap.radius} h{cap.height}" : "none")} kinematic={rb && rb.isKinematic} obstacle={henry.GetComponent<UnityEngine.AI.NavMeshObstacle>() != null}");
sb.AppendLine($"  animator {anim?.runtimeAnimatorController?.name} avatar {anim?.avatar?.name} valid={anim && anim.avatar && anim.avatar.isValid}");
foreach (var mb in henry.GetComponentsInChildren<UnityEngine.MonoBehaviour>()) if (mb) sb.Append(mb.GetType().Name + " ");
sb.AppendLine();
foreach (var r in visual.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) sb.AppendLine("  mat " + r.sharedMaterial?.name + " tex " + r.sharedMaterial?.GetTexture("_BaseMap")?.name);
// Door clearance: the doorway is x -0.6..0.6 at z -3.1
sb.AppendLine($"  distance from doorway centre {UnityEngine.Vector2.Distance(new UnityEngine.Vector2(henry.position.x, henry.position.z), new UnityEngine.Vector2(0f, -3.45f)):0.00} m");
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
if (main) cam.CopyFrom(main);
cam.backgroundColor = UnityEngine.RenderSettings.fogColor; cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
System.IO.Directory.CreateDirectory("Temp/claude_shots");
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at)
{
    cam.transform.position = from; cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch0_em_" + name + ".png", tex.EncodeToPNG());
}
var feet = new UnityEngine.Vector3(henry.position.x, 0f, henry.position.z);
// Indoors: from the middle of the room toward her back at the washstand, and from beside the cupboard.
// The house shell swap watches the main camera; park it inside so the room's walls show.
if (main) main.transform.position = new UnityEngine.Vector3(-0.6f, 1.6f, -1.6f);
foreach (var s in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.HouseShellSwap>(UnityEngine.FindObjectsSortMode.None)) s.SendMessage("LateUpdate");
Shot("room", new UnityEngine.Vector3(-0.6f, 1.6f, -1.6f), new UnityEngine.Vector3(henry.position.x, 1.2f, henry.position.z));
Shot("side", new UnityEngine.Vector3(1.2f, 1.5f, 2.4f), new UnityEngine.Vector3(henry.position.x, 1.1f, henry.position.z));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();

