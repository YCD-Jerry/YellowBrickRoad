// N-26: does the storm's sky flicker? Consecutive frames of a fixed camera, the storm rising a frame's worth at a time (test A), and of a camera creeping
// across the yard at a walking pace with the storm still (test B). Numbers: of the pixels of the sky, how many change by more than 12/255 between frames.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = false; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f; cam.fieldOfView = 60f;
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
typeof(YBR.Gameplay.ColorGrade).GetMethod("Awake", flags).Invoke(grade, null);
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
const int W = 480, H = 270;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
UnityEngine.Color32[] Frame()
{
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    return tex.GetPixels32();
}
float Changed(UnityEngine.Color32[] a, UnityEngine.Color32[] b)
{
    int n = 0;
    for (int i = 0; i < a.Length; i++)
        if (System.Math.Abs(a[i].r - b[i].r) > 12 || System.Math.Abs(a[i].g - b[i].g) > 12 || System.Math.Abs(a[i].b - b[i].b) > 12) n++;
    return 100f * n / a.Length;
}
var log = new System.Text.StringBuilder();
go.transform.position = new UnityEngine.Vector3(-4f, 1.5f, -9f); go.transform.LookAt(new UnityEngine.Vector3(-4f, 40f, 30f));
// A: 24 frames of the storm rising (0.04 of wind a second, at 60 frames a second).
float s = 0.5f; wind.SetImmediate(s);
Frame(); Frame();   // the first render after a shader loads is not the picture
var last = Frame(); float worst = 0f, sum = 0f; var a = new System.Text.StringBuilder();
for (int f = 0; f < 24; f++)
{
    s += 0.04f / 60f; wind.SetImmediate(s);
    var now = Frame(); float c = Changed(last, now); last = now;
    worst = System.Math.Max(worst, c); sum += c; a.Append($"{c:0.0} ");
}
log.AppendLine($"A storm rising: mean {sum / 24f:0.00}% worst {worst:0.00}% of pixels jump per frame: {a}");
// B: 24 frames of walking across the yard (4 m/s) with the storm still: the order the clouds are drawn in is what can change.
wind.SetImmediate(0.8f);
var at = go.transform.position; last = Frame(); worst = 0f; sum = 0f; var b = new System.Text.StringBuilder();
for (int f = 0; f < 24; f++)
{
    at += new UnityEngine.Vector3(4f / 60f, 0f, 1f / 60f); go.transform.position = at;
    var now = Frame(); float c = Changed(last, now); last = now;
    worst = System.Math.Max(worst, c); sum += c; b.Append($"{c:0.0} ");
}
log.AppendLine($"B walking: mean {sum / 24f:0.00}% worst {worst:0.00}%: {b}");
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
