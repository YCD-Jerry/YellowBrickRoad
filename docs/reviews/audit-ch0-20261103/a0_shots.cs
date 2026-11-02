// Prologue audit: the golden yard, and the great shot at fixed times through TornadoCutscene.Pose (edit mode, nothing saved). Tag in a0_tag.txt.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/a0_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch0-20261103";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var player = UnityEngine.GameObject.Find("Dorothy").transform;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1000f;
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
foreach (var a in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None)) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0.1f); }
foreach (var w in new[] { "PrairieGrass" }) { var g = UnityEngine.GameObject.Find(w); }
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
const int W = 960, H = 540;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
void Grab(UnityEngine.Texture2D sheet, int i, int cols, int rows)
{
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(i % cols * W, (rows - 1 - i / cols) * H, W, H, tex.GetPixels());
}
var yard = new UnityEngine.Texture2D(W * 3, H * 2, UnityEngine.TextureFormat.RGB24, false);
void Shot(int i, UnityEngine.Vector3 from, UnityEngine.Vector3 to, float fov) { cam.fieldOfView = fov; go.transform.position = from; go.transform.LookAt(to); Grab(yard, i, 3, 2); }
var eye = player.position - player.forward * 4.2f + UnityEngine.Vector3.up * 1.9f;
Shot(0, eye, player.position + player.forward * 3f + UnityEngine.Vector3.up * 1.6f, 50f);
Shot(0, eye, player.position + player.forward * 3f + UnityEngine.Vector3.up * 1.6f, 50f);
Shot(1, new UnityEngine.Vector3(-6.5f, 1.5f, -11f), new UnityEngine.Vector3(0.5f, 2.6f, 0f), 50f);
Shot(2, new UnityEngine.Vector3(-20f, 1.7f, -30f), new UnityEngine.Vector3(10f, 5f, 10f), 50f);
Shot(3, new UnityEngine.Vector3(6f, 0.7f, -14f), new UnityEngine.Vector3(-30f, 7f, -30f), 50f);
var sun = UnityEngine.RenderSettings.sun.transform.forward * -1f;
Shot(4, new UnityEngine.Vector3(-2f, 1.2f, -9f), new UnityEngine.Vector3(-2f, 1.2f, -9f) + sun * 50f + UnityEngine.Vector3.up * 3f, 60f);
Shot(5, new UnityEngine.Vector3(-3f, 1.6f, -8f), new UnityEngine.Vector3(1f, 2f, -3f), 42f);
System.IO.File.WriteAllBytes($"{folder}/yard_{tag}.png", yard.EncodeToPNG());

// The storm's look and the great shot.
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
typeof(YBR.Gameplay.ColorGrade).GetMethod("Awake", flags).Invoke(grade, null);
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
var vortex = (UnityEngine.Renderer)new UnityEditor.SerializedObject(wind).FindProperty("m_Vortex").objectReferenceValue;
var storm = new UnityEngine.Texture2D(W * 2, H, UnityEngine.TextureFormat.RGB24, false);
wind.SetImmediate(0.45f); vortex.transform.position = eye; cam.fieldOfView = 50f; go.transform.position = new UnityEngine.Vector3(-6.5f, 1.5f, -11f); go.transform.LookAt(new UnityEngine.Vector3(0.5f, 2.6f, 0f)); vortex.transform.position = go.transform.position; Grab(storm, 0, 2, 1);
wind.SetImmediate(0.8f); Grab(storm, 1, 2, 1);
System.IO.File.WriteAllBytes($"{folder}/storm_{tag}.png", storm.EncodeToPNG());

wind.SetImmediate(1f);
var cut = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.TornadoCutscene>();
foreach (var h in new[] { player.gameObject, UnityEngine.GameObject.Find("Toto") }) if (h != null) h.SetActive(false);
var so = new UnityEditor.SerializedObject(cut);
var funnel = (UnityEngine.ParticleSystem)so.FindProperty("m_Funnel").objectReferenceValue;
var dirt = (UnityEngine.ParticleSystem)so.FindProperty("m_Dirt").objectReferenceValue;
var vcamGo = (UnityEngine.GameObject)so.FindProperty("m_Camera").objectReferenceValue;
vcamGo.SetActive(true);
cut.Prepare();
var diag = "";
var times = new[] { 0.5f, 2.8f, 3.6f, 5f, 6.5f, 8f, 9.5f, 11f, 12.5f, 14f, 15.5f, 16.8f };
var sheet = new UnityEngine.Texture2D(W * 4, H * 3, UnityEngine.TextureFormat.RGB24, false);
float now = 0f; const float dt = 1f / 15f;
var log = new System.Text.StringBuilder();
var look = UnityEngine.Vector2.zero;
for (int i = 0; i < times.Length; i++)
{
    while (now < times[i])
    {
        now += dt;
        cut.Pose(now, look);
        funnel.Simulate(dt, true, false, false);
        dirt.Simulate(dt, true, false, false);
    }
    cut.Pose(times[i], look);
    go.transform.SetPositionAndRotation(vcamGo.transform.position, vcamGo.transform.rotation);
    cam.fieldOfView = cut.FieldOfView;
    vortex.transform.position = go.transform.position;
    Grab(sheet, i, 4, 3);
    var h = cut.GetType().GetField("m_House", flags).GetValue(cut) as UnityEngine.Transform;
    log.Append($"t{times[i]:0.0} house y {h.position.y:0.0} cam y {go.transform.position.y:0.0} fov {cam.fieldOfView:0}; ");
}
System.IO.File.WriteAllBytes($"{folder}/lift_{tag}.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return diag + log.ToString();
