// Chapter 1 audit: candidate first looks after the door (her place, her heading, how far down the view looks, camera radius). reveal_<tag>.jpg beside this script. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p1_ch1_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch1-20261103";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
foreach (var spot in (System.Collections.IEnumerable)F("m_Villagers")) ((UnityEngine.Component)spot).transform.parent.gameObject.SetActive(false);
var door = all.First(t => t.name == "HS_Door"); door.localRotation = UnityEngine.Quaternion.Euler(0f, 100f, 0f);
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
grade.GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments adj);
adj.saturation.value = YBR.Narrative.Ch1DoorLight.k_OzSaturation;
foreach (var sk in player.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) sk.forceMatrixRecalculationPerRender = true;
foreach (var a in player.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); }
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.fieldOfView = 60f; cam.nearClipPlane = 0.08f; cam.farClipPlane = 900f;
const int W = 960, H = 540;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var views = System.IO.File.ReadAllLines("D:/GameDev/_eval/p4_views.txt").Where(l => l.Trim().Length > 0).Select(l => l.Split(' ').Select(float.Parse).ToArray()).ToArray();
int rows = (views.Length + 2) / 3;
var sheet = new UnityEngine.Texture2D(W * 3, H * rows, UnityEngine.TextureFormat.RGB24, false);
var log = new System.Text.StringBuilder();
for (int i = 0; i < views.Length; i++)
{
    var v = views[i];
    if (v.Length > 5) UnityEngine.RenderSettings.sun.transform.rotation = UnityEngine.Quaternion.Euler(44f, v[5], 0f);
    float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
    var pos = new UnityEngine.Vector3(v[0], G(v[0], v[1]) + 0.02f, v[1]);
    var dir = UnityEngine.Quaternion.Euler(0f, v[2], 0f) * UnityEngine.Vector3.forward;
    player.position = pos; player.rotation = UnityEngine.Quaternion.LookRotation(dir);
    var pivot = pos + UnityEngine.Vector3.up * 1.2f;
    float pitch = v[3] * 0.8f * UnityEngine.Mathf.Deg2Rad;
    var eye = pivot - dir * v[4] * UnityEngine.Mathf.Cos(pitch) + UnityEngine.Vector3.up * v[4] * UnityEngine.Mathf.Sin(pitch);
    go.transform.position = eye; go.transform.rotation = UnityEngine.Quaternion.LookRotation(pivot - eye);
    foreach (var air in UnityEngine.Object.FindObjectsByType<YBR.Narrative.OzAir>(UnityEngine.FindObjectsSortMode.None)) air.SimulateAround(eye + dir * 4f, 25f);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(W * (i % 3), H * (rows - 1 - i / 3), W, H, tex.GetPixels());
    log.AppendLine($"{i}: her {pos:F2}, eye {eye:F2}");
}
sheet.Apply();
System.IO.File.WriteAllBytes(folder + "/reveal_" + tag + ".jpg", sheet.EncodeToJPG(88));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
