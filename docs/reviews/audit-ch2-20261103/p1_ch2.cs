// Chapter 1's three look cameras (far, story, detail), edit mode, for the before/after of the sunshine. Writes the file named in sun_shot_name.txt. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103";
System.IO.Directory.CreateDirectory(folder);
var file = System.IO.File.ReadAllText("D:/GameDev/_eval/p1_name.txt").Trim();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var log = new System.Text.StringBuilder();
foreach (var a in player.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); }
var oz = player.Find("BodyOz"); var kansas = player.Find("Body");
if (oz != null) oz.gameObject.SetActive(true);
if (kansas != null && oz != null) kansas.gameObject.SetActive(false);
foreach (var a in player.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); }
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
grade.GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments adj);
adj.saturation.value = YBR.Narrative.Ch1DoorLight.k_OzSaturation;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 900f;
var rt = new UnityEngine.RenderTexture(1200, 675, 24); var tex = new UnityEngine.Texture2D(1200, 675, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(3600, 675, UnityEngine.TextureFormat.RGB24, false);
float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
UnityEngine.Vector3 At(float x, float y, float z) => new UnityEngine.Vector3(x, G(x, z) + y, z);
var views = new[]
{
    ("far", At(9f, 6.5f, -22f), At(-8f, 1.5f, 6f), new UnityEngine.Vector3(1f, 0f, -14f)),
    ("story", At(1.2f, 1.55f, -3.2f), At(-8f, 2.6f, 1f), new UnityEngine.Vector3(-1f, 0f, -1.5f)),
    ("detail", At(0.5f, 1.2f, -32f), At(3.2f, 1f, -36f), new UnityEngine.Vector3(1.5f, 0f, -32.5f)),
};
for (int i = 0; i < views.Length; i++)
{
    var (name, from, at, her) = views[i];
    her.y = G(her.x, her.z); player.position = her + UnityEngine.Vector3.up * 0.02f;
    player.rotation = UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.ProjectOnPlane(at - her, UnityEngine.Vector3.up));
    go.transform.position = from; go.transform.LookAt(at);
    foreach (var air in UnityEngine.Object.FindObjectsByType<YBR.Narrative.OzAir>(UnityEngine.FindObjectsSortMode.None)) air.SimulateAround(from + go.transform.forward * 4f, 25f);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1200, 675), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(1200 * i, 0, 1200, 675, tex.GetPixels());
    float lum = 0f, sat = 0f, dark = 0f, white = 0f; var px = tex.GetPixels();
    foreach (var p in px) { float l = p.grayscale; lum += l; float mx = UnityEngine.Mathf.Max(p.r, p.g, p.b), mn = UnityEngine.Mathf.Min(p.r, p.g, p.b); sat += mx > 0f ? (mx - mn) / mx : 0f; if (l < 0.05f) dark++; if (l > 0.97f) white++; }
    log.AppendLine($"{name}: mean luminance {lum / px.Length:F3}, saturation {sat / px.Length:F3}, under 5% {100f * dark / px.Length:F1}%, near white {100f * white / px.Length:F1}%");
}
sheet.Apply();
System.IO.File.WriteAllBytes(folder + "/" + file, sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
