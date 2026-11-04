// N-80: a crow straight from the side and close up: perched (the claws, with Tripo's bit of perch gone), then in the air with its wings up, level and down;
// and the start of the flight's height over time. n80_side.png. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var f = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.CrowFlight>(UnityEngine.FindObjectsSortMode.None)[0];
var skin = f.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(); skin.forceMatrixRecalculationPerRender = true;
var parentless = f.transform.parent;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 600f; cam.fieldOfView = 28f;
int W = 480, H = 400; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * 4, H * 2, UnityEngine.TextureFormat.RGB24, false);
int shot = 0;
void Shoot(UnityEngine.Vector3 from)
{
    var at = f.transform.position + f.transform.rotation * (UnityEngine.Vector3.up * 0.25f);
    go.transform.position = at + from; go.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels(W * (shot % 4), H * (1 - shot / 4), W, H, tex.GetPixels()); shot++;
}
Shoot(f.transform.right * 2.2f + UnityEngine.Vector3.up * 0.1f);
Shoot(-f.transform.right * 2.2f + f.transform.forward * 1.2f + UnityEngine.Vector3.up * 0.4f);
f.transform.SetParent(null, true);
var plan = f.PlanTo(f.transform.position + new UnityEngine.Vector3(-30f, 25f, 60f), 0f, 0f);
float period = 1f / 3.4f;
var beats = new[] { 2.0f, 2.0f + period * 0.25f, 2.0f + period * 0.5f, 2.0f + period * 0.75f };
foreach (var t in beats) { f.Apply(YBR.Gameplay.CrowFlight.Sample(plan, t)); Shoot(f.transform.right * 2.6f); }
f.Apply(YBR.Gameplay.CrowFlight.Sample(plan, 2.1f)); Shoot(-f.transform.forward * 2.2f + UnityEngine.Vector3.up * 1.6f);
f.Apply(YBR.Gameplay.CrowFlight.Sample(plan, 2.1f)); Shoot(UnityEngine.Vector3.down * 2.2f + f.transform.forward * 0.8f + f.transform.right * 0.5f);
sheet.Apply(); System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103/n80_side.png", sheet.EncodeToPNG());
var said = "moved from the perch: ";
foreach (var t in new[] { 0.3f, 0.5f, 0.7f, 1f, 1.5f, 2f, 3f })
    said += "t=" + t + " " + (YBR.Gameplay.CrowFlight.Sample(plan, t).Position - plan.From).magnitude.ToString("F2") + " m; ";
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said;
