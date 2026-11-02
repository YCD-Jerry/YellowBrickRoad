// Prologue audit, baseline: the golden yard from where she starts, and each of Dorothy's story clips on her real model. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/a0_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch0-20261103";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var player = UnityEngine.GameObject.Find("Dorothy").transform;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1000f;
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
const int W = 960, H = 540;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var yard = new UnityEngine.Texture2D(W * 3, H * 2, UnityEngine.TextureFormat.RGB24, false);
void Shot(int i, UnityEngine.Vector3 from, UnityEngine.Vector3 to, float fov)
{
    cam.fieldOfView = fov; go.transform.position = from; go.transform.LookAt(to);
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    yard.SetPixels(i % 3 * W, (1 - i / 3) * H, W, H, tex.GetPixels());
}
var eye = player.position - player.forward * 4.2f + UnityEngine.Vector3.up * 1.9f;
Shot(0, eye, player.position + player.forward * 3f + UnityEngine.Vector3.up * 1.6f, 50f);   // the first thing she sees
Shot(1, new UnityEngine.Vector3(-6.5f, 1.5f, -11f), new UnityEngine.Vector3(0.5f, 2.6f, 0f), 50f);
Shot(2, new UnityEngine.Vector3(-20f, 1.7f, -30f), new UnityEngine.Vector3(10f, 5f, 10f), 50f);
Shot(3, new UnityEngine.Vector3(6f, 0.7f, -14f), new UnityEngine.Vector3(-30f, 7f, -30f), 50f);  // low, towards the prairie
var sun = UnityEngine.RenderSettings.sun.transform.forward * -1f;
Shot(4, new UnityEngine.Vector3(-2f, 1.2f, -9f), new UnityEngine.Vector3(-2f, 1.2f, -9f) + sun * 50f + UnityEngine.Vector3.up * 2f, 60f);   // into the sun
Shot(5, new UnityEngine.Vector3(-3f, 1.6f, -8f), new UnityEngine.Vector3(1f, 2f, -3f), 42f);   // the door and Henry
System.IO.File.WriteAllBytes($"{folder}/yard_{tag}.png", yard.EncodeToPNG());
// Clips.
var body = player.Find("Body"); var anim = body.GetComponent<UnityEngine.Animator>();
foreach (var c in player.GetComponentsInChildren<UnityEngine.MonoBehaviour>()) if (c.GetType().Name is "FootGrounder" or "SkirtSpring" or "HandSkirtGuard" or "AimedHold") c.enabled = false;
var names = new[] { "KneelDown", "ReachLoop", "KneelReachDown", "PullUp", "StandUpHolding", "Stumble", "LieDown", "Sleep", "CarryIdle" };
var fr = new[] { 0f, 0.33f, 0.66f, 0.99f };
var sheet = new UnityEngine.Texture2D(W * 2, H * names.Length / 2, UnityEngine.TextureFormat.RGB24, false);
var rt2 = new UnityEngine.RenderTexture(W / 2, H / 2, 24); var t2 = new UnityEngine.Texture2D(W / 2, H / 2, UnityEngine.TextureFormat.RGB24, false);
var log = new System.Text.StringBuilder();
cam.fieldOfView = 30f;
go.transform.position = player.position + player.right * 3.6f + player.forward * 1.4f + UnityEngine.Vector3.up * 1.0f; go.transform.LookAt(player.position + UnityEngine.Vector3.up * 0.6f);
for (int n = 0; n < names.Length; n++)
{
    UnityEngine.AnimationClip clip = null;
    foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath($"Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_{names[n]}.fbx")) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__")) clip = c;
    if (clip == null) { log.AppendLine("no clip " + names[n]); continue; }
    log.AppendLine($"{names[n]} {clip.length:0.00}s loop {clip.isLooping}");
    var graph = UnityEngine.Playables.PlayableGraph.Create("c");
    var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
    var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
    for (int k = 0; k < 4; k++)
    {
        UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(fr[k] * clip.length)); graph.Evaluate(0f);
        cam.targetTexture = rt2; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt2;
        t2.ReadPixels(new UnityEngine.Rect(0, 0, W / 2, H / 2), 0, 0); t2.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        sheet.SetPixels(k * W / 2, (names.Length - 1 - n) * H / 2, W / 2, H / 2, t2.GetPixels());
    }
    graph.Destroy();
}
System.IO.File.WriteAllBytes($"{folder}/clips_{tag}.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
