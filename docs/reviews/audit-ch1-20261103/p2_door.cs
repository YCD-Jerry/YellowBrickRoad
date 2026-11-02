// Chapter 1 audit: the door at fixed times, by the same Ch1DoorLight.ApplyAt the game runs: from the room until she steps out in the white, then from the view that comes up. door_<tag>.jpg beside this script. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p1_ch1_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch1-20261103";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var log = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var door = all.First(t => t.name == "HS_Door");
var light = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1DoorLight>(UnityEngine.FindObjectsInactive.Include);
var shell = all.First(t => t.name == "HouseExterior"); var root = shell.parent;
var swap = root.GetComponent<YBR.Gameplay.HouseShellSwap>();
var apply = typeof(YBR.Gameplay.HouseShellSwap).GetMethod("Apply", flags);
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
var volume = grade.GetComponent<UnityEngine.Rendering.Volume>();
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var effects = (UnityEngine.GameObject)typeof(YBR.Narrative.Ch1DoorLight).GetField("m_Effects", flags).GetValue(light);
var dust = (UnityEngine.ParticleSystem)typeof(YBR.Narrative.Ch1DoorLight).GetField("m_Dust", flags).GetValue(light);
var reveal = all.First(t => t.name == "DoorReveal");
var ds = director2();
foreach (var m in (UnityEngine.Transform[])typeof(YBR.Narrative.Ch1Director).GetField("m_Munchkins", flags).GetValue(ds)) m.gameObject.SetActive(false);
((UnityEngine.Transform)typeof(YBR.Narrative.Ch1Director).GetField("m_Witch", flags).GetValue(ds)).gameObject.SetActive(false);
YBR.Narrative.Ch1Director director2() => UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
player.position = root.TransformPoint(new UnityEngine.Vector3(-0.15f, 0.25f, -1.35f));
player.rotation = UnityEngine.Quaternion.LookRotation(root.TransformDirection(UnityEngine.Vector3.back));
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
foreach (var a in player.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); }
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f; cam.allowHDR = true;
effects.SetActive(true); light.Bind(volume);
const int W = 800, H = 450;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var times = new[] { -1f, 0.25f, 0.5f, 0.8f, 1.0f, 1.3f, 1.6f, 2.0f, 2.4f, 2.9f, 3.4f, 4.05f };
var sheet = new UnityEngine.Texture2D(W * 4, H * 3, UnityEngine.TextureFormat.RGB24, false);
float stepOut = YBR.Narrative.Ch1DoorLight.k_Rise + 0.1f;
var pos = reveal.position; pos.y = YBR.Gameplay.OzLand.GroundHeight(pos.x, pos.z) + 0.02f;
var flatForward = UnityEngine.Vector3.ProjectOnPlane(reveal.forward, UnityEngine.Vector3.up).normalized;
var pivot = pos + UnityEngine.Vector3.up * 1.2f;
float pitch = 6f * 0.8f * UnityEngine.Mathf.Deg2Rad, radius = 3.6f;
var eye = pivot - flatForward * radius * UnityEngine.Mathf.Cos(pitch) + UnityEngine.Vector3.up * radius * UnityEngine.Mathf.Sin(pitch);
log.AppendLine($"reveal at {pos:F2}, eye {eye:F2}");
for (int i = 0; i < times.Length; i++)
{
    float t = times[i];
    bool outside = t >= stepOut;
    if (outside) { light.SteppedOut(); player.position = pos; player.rotation = UnityEngine.Quaternion.LookRotation(flatForward); }
    apply.Invoke(swap, new object[] { !outside });
    light.ApplyAt(t);
    door.localRotation = UnityEngine.Quaternion.Slerp(UnityEngine.Quaternion.identity, UnityEngine.Quaternion.Euler(0f, 100f, 0f), YBR.Narrative.Ch1DoorLight.DoorOpen(t));
    dust.Simulate(20f + UnityEngine.Mathf.Max(t, 0f), true, true, false);
    foreach (var air in UnityEngine.Object.FindObjectsByType<YBR.Narrative.OzAir>(UnityEngine.FindObjectsSortMode.None)) air.SimulateAround(outside ? eye + flatForward * 4f : player.position, 25f);
    if (outside) { go.transform.position = eye; go.transform.rotation = UnityEngine.Quaternion.LookRotation(pivot - eye); }
    else { go.transform.position = root.TransformPoint(new UnityEngine.Vector3(0.45f, 1.6f, 0.75f)); go.transform.LookAt(root.TransformPoint(new UnityEngine.Vector3(-0.05f, 1.25f, -3f))); }
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(W * (i % 4), H * (2 - i / 4), W, H, tex.GetPixels());
    float sum = 0f, white = 0f; var px = tex.GetPixels(); foreach (var p in px) { float l = p.grayscale; sum += l; if (l > 0.97f) white++; }
    log.AppendLine($"t={t:F2} over {YBR.Narrative.Ch1DoorLight.Over(t):F3} room {YBR.Narrative.Ch1DoorLight.Room(t):F3} door {YBR.Narrative.Ch1DoorLight.DoorOpen(t):F2}: mean {sum / px.Length:F3}, near white {100f * white / px.Length:F1}%");
    if (i == times.Length - 1) System.IO.File.WriteAllBytes(folder + "/first_look_" + tag + ".jpg", tex.EncodeToJPG(90));
}
sheet.Apply();
System.IO.File.WriteAllBytes(folder + "/door_" + tag + ".jpg", sheet.EncodeToJPG(88));
light.Finish();
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
