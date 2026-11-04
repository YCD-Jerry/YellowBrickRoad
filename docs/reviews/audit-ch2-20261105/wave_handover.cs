// Chapter 2 audit 2026-11-05. wave.png: the corn's wave at fixed times from about where the player's view stands, and from above. handover.png: the hands meeting
// over the basket, three views, and the numbers: how far each hand comes from the meeting point. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
bool wasAsync = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;      // flat cyan otherwise
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var said = "";
var corn = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.CornField>();
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
int W = 640, H = 400;
UnityEngine.GameObject go = null; UnityEngine.Camera cam = null; UnityEngine.RenderTexture rt = null; UnityEngine.Texture2D tex = null;
void NewCam()
{
    // Opening a scene takes all of these with it.
    rt = new UnityEngine.RenderTexture(640, 400, 24); tex = new UnityEngine.Texture2D(640, 400, UnityEngine.TextureFormat.RGB24, false);
    go = new UnityEngine.GameObject("TmpCam"); cam = go.AddComponent<UnityEngine.Camera>();
    var main = UnityEngine.Camera.main; if (main != null && main != cam) cam.CopyFrom(main);
    var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    data.renderPostProcessing = true; cam.fieldOfView = 55f; cam.farClipPlane = 600f;
}
NewCam();
float G(float a, float b) => YBR.Gameplay.OzLand.GroundHeight(a, b);
void Grab(UnityEngine.Texture2D sheet, int x, int y)
{
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(W * x, H * y, W, H, tex.GetPixels());
}
// The wave.
var from = new UnityEngine.Vector3(-8f, 0f, 1f); var her = new UnityEngine.Vector3(-5.5f, G(-5.5f, -1f), -1f);
player.position = her;
var waveSheet = new UnityEngine.Texture2D(W * 4, H * 2, UnityEngine.TextureFormat.RGB24, false);
float dt = 1f / 30f, now = 0f; for (int i = 0; i < 40; i++) corn.Step(dt, her, her);
corn.Wave(from); int shot = 0;
foreach (var t in new[] { 0.05f, 1.2f, 2.4f, 3.6f })
{
    while (now < t) { corn.Step(dt, her, her); now += dt; }
    go.transform.position = new UnityEngine.Vector3(-3.2f, G(-3.2f, -3.5f) + 2.3f, -3.5f); go.transform.LookAt(new UnityEngine.Vector3(-11f, 1.3f, 5f));
    Grab(waveSheet, shot, 1);
    go.transform.position = new UnityEngine.Vector3(1f, 8f, -13f); go.transform.LookAt(new UnityEngine.Vector3(-9f, 0.8f, 1f));
    Grab(waveSheet, shot, 0); shot++;
}
waveSheet.Apply(); System.IO.File.WriteAllBytes(Out + "wave.png", waveSheet.EncodeToPNG());
// The hand-over: on the clearing, hands at the moment they meet.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
NewCam();
player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var kansas = player.Find("Body"); var oz = player.Find("BodyOz"); if (oz != null) { oz.gameObject.SetActive(true); if (kansas != null) kansas.gameObject.SetActive(false); }
var man = UnityEngine.GameObject.Find("Scarecrow").transform;
var feet = new UnityEngine.Vector3(-5.6f, G(-5.6f, 1.2f), 1.2f); var hisFeet = new UnityEngine.Vector3(-6.45f, G(-6.45f, 1.2f), 1.2f);
player.SetPositionAndRotation(feet, UnityEngine.Quaternion.LookRotation(hisFeet - feet)); man.SetPositionAndRotation(hisFeet, UnityEngine.Quaternion.LookRotation(feet - hisFeet));
var hers = player.GetComponentInChildren<UnityEngine.Animator>(false); var his = man.GetComponentInChildren<UnityEngine.Animator>(true);
foreach (var r in man.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
foreach (var r in player.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
var pose = man.GetComponentInChildren<YBR.Gameplay.PivotPose>(true); if (pose != null) pose.enabled = false;
hers.Rebind(); hers.Update(0f); his.Rebind(); his.Update(0f);
var meet = feet + (hisFeet - feet) * 0.5f + player.right * 0.14f; meet.y = feet.y + 1f;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
void Reach(UnityEngine.Animator a, bool right)
{
    var reach = YBR.Gameplay.ArmReach.On(a, right); reach.Raise(meet, 0.01f);
    typeof(YBR.Gameplay.ArmReach).GetField("m_Weight", flags).SetValue(reach, 1f);
    typeof(YBR.Gameplay.ArmReach).GetMethod("LateUpdate", flags).Invoke(reach, null);
}
var lean = man.GetComponent<YBR.Gameplay.BodyLean>();
if (lean != null) { typeof(YBR.Gameplay.BodyLean).GetMethod("Start", flags).Invoke(lean, null); lean.Forward = 14f; typeof(YBR.Gameplay.BodyLean).GetMethod("LateUpdate", flags).Invoke(lean, null); }
Reach(hers, true); Reach(his, false);
var herHand = hers.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand); var hisHand = his.GetBoneTransform(UnityEngine.HumanBodyBones.LeftHand);
said += "man height " + man.position.y.ToString("F2") + " her hand off the meeting point " + UnityEngine.Vector3.Distance(herHand.position, meet).ToString("F3") + " m, his " + UnityEngine.Vector3.Distance(hisHand.position, meet).ToString("F3") + " m; hands apart " + UnityEngine.Vector3.Distance(herHand.position, hisHand.position).ToString("F3") + "\n";
var basket = UnityEngine.GameObject.Find("Basket");
if (basket != null) { basket.transform.SetParent(null, true); basket.transform.rotation = UnityEngine.Quaternion.LookRotation(player.right); basket.transform.position = herHand.position - UnityEngine.Vector3.up * 0.25f; } else said += "no Basket object\n";
var handSheet = new UnityEngine.Texture2D(W * 3, H, UnityEngine.TextureFormat.RGB24, false);
var side = player.right;
cam.fieldOfView = 45f;
go.transform.position = meet + side * 2.2f + UnityEngine.Vector3.up * 0.2f; go.transform.LookAt(meet); Grab(handSheet, 0, 0);
go.transform.position = meet - side * 2.2f + UnityEngine.Vector3.up * 0.4f; go.transform.LookAt(meet); Grab(handSheet, 1, 0);
go.transform.position = meet + side * 1.2f + player.forward * 1.5f + UnityEngine.Vector3.up * 0.8f; go.transform.LookAt(meet); Grab(handSheet, 2, 0);
handSheet.Apply(); System.IO.File.WriteAllBytes(Out + "handover.png", handSheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(handSheet);
UnityEditor.EditorSettings.asyncShaderCompilation = wasAsync;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said;
