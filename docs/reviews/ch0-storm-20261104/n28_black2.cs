// N-28: post off, the pit's floor still reads 56/49/57. What is drawn at that pixel? Every renderer whose bounds meet the ray, switched off in turn. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = false; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f; cam.fieldOfView = 50f;
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
wind.SetImmediate(1f);
var hole = (UnityEngine.Transform)so.FindProperty("m_TrapdoorHole").objectReferenceValue;
((UnityEngine.Transform)so.FindProperty("m_TrapdoorLid").objectReferenceValue).localRotation = UnityEngine.Quaternion.Euler(110f, 0f, 0f);
go.transform.position = hole.position + new UnityEngine.Vector3(0.0f, 2.1f, -0.1f); go.transform.LookAt(hole.position + UnityEngine.Vector3.down * 2f + UnityEngine.Vector3.back * 0.1f);
const int W = 320, H = 180;
var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
UnityEngine.Color Read()
{
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    return tex.GetPixel(W / 2, H / 2 - 12) * 255f;
}
var log = new System.Text.StringBuilder();
var baseline = Read();
log.AppendLine($"base {baseline.r:0}/{baseline.g:0}/{baseline.b:0}; fog {UnityEngine.RenderSettings.fogColor} density {UnityEngine.RenderSettings.fogDensity:0.000} bg {cam.backgroundColor} clear {cam.clearFlags}");
var ray = cam.ScreenPointToRay(new UnityEngine.Vector3(W / 2, H / 2 - 12, 0f), UnityEngine.Camera.MonoOrStereoscopicEye.Mono);
ray = new UnityEngine.Ray(go.transform.position, go.transform.forward);
int met = 0;
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
{
    if (!r.enabled || !r.bounds.IntersectRay(ray) || r.name == "Cloud") continue;
    met++;
    r.enabled = false;
    var c = Read();
    r.enabled = true;
    var path = r.name; var t = r.transform.parent; for (int i = 0; i < 2 && t != null; i++, t = t.parent) path = t.name + "/" + path;
    log.AppendLine($"{path} [{r.sharedMaterial?.shader.name}] queue {r.sharedMaterial?.renderQueue}: off -> {c.r:0}/{c.g:0}/{c.b:0}");
    
}
var cloudRoot = UnityEngine.GameObject.Find("StormClouds"); if (cloudRoot != null) { cloudRoot.SetActive(false); var c2 = Read(); log.AppendLine($"all clouds off -> {c2.r:0}/{c2.g:0}/{c2.b:0}"); cloudRoot.SetActive(true); }
foreach (var mesh in new[] { "CellarDark" }) { }
log.AppendLine("renderer features: " + UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name);
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
