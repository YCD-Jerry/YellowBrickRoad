// N-90: Chapter 1's hidden emerald behind the house, in the built scene and its tile: where it is, what is near it, and how it looks. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/n87-door-20261105";
var log = new System.Text.StringBuilder();
bool async = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var tile = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch1_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
log.AppendLine("tile emeralds: " + UnityEngine.Object.FindObjectsByType<YBR.Gameplay.WorldEmerald>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Length);
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var all = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.WorldEmerald>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
log.AppendLine("scene emeralds: " + all.Length);
var e = all[0]; var at = e.transform.position;
var mesh = e.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
log.AppendLine($"at {at:F2}, ground {YBR.Gameplay.OzLand.GroundHeight(at.x, at.z):F2}, mesh in scene {(mesh != null)}, layer {e.gameObject.layer}, colliders {e.GetComponentsInChildren<UnityEngine.Collider>().Length}");
foreach (var c in UnityEngine.Physics.OverlapSphere(at, 1.5f)) log.AppendLine("  within 1.5 m: " + c.name);
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
cam.fieldOfView = 50f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(900, 640, 24); var tex = new UnityEngine.Texture2D(900, 640, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look) { go.transform.position = from; go.transform.LookAt(look); cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 640), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; System.IO.File.WriteAllBytes($"{folder}/{name}.jpg", tex.EncodeToJPG(90)); }
Shot("emerald_near", at + new UnityEngine.Vector3(-1.2f, 1.1f, 1.6f), at);
Shot("emerald_far", at + new UnityEngine.Vector3(-5f, 2.2f, 7f), at);
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.ShaderUtil.allowAsyncCompilation = async;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
