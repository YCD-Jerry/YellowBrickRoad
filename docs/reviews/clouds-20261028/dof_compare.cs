// Depth-of-field before/after for every Oz chapter (edit mode): from Dorothy's start, level along her facing and
// looking up 55 deg, rendered with the chapter's Volume as built, then with the new DOF (end 350 m, radius 0.5)
// set in memory only and put back. Writes Temp/claude_shots/dof/<chapter>_<view>_<before|after>.png.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
var sb = new System.Text.StringBuilder();
System.IO.Directory.CreateDirectory("Temp/claude_shots/dof");
var scenes = new[] { "Ch1_FirstDay", "Ch2_Scarecrow", "Ch3_TinWoodman", "Ch4_CowardlyLion", "Ch5_PoppyField", "Ch6_EmeraldCity" };
foreach (var name in scenes)
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
    var dorothy = name == "Ch1_FirstDay" ? UnityEngine.GameObject.Find("SpiralBrickPlaza") : UnityEngine.GameObject.Find("Dorothy");
    if (dorothy == null) { sb.AppendLine(name + ": no Dorothy"); continue; }
    UnityEngine.Rendering.Universal.DepthOfField dof = null;
    foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(UnityEngine.FindObjectsSortMode.None))
        if (v.isGlobal && v.sharedProfile != null && v.sharedProfile.TryGet(out dof)) break;
    var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
    var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
    cam.fieldOfView = 55f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
    var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    data.renderPostProcessing = true;
    var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
    var eye = dorothy.transform.position + UnityEngine.Vector3.up * 1.6f - dorothy.transform.forward * 1.5f;
    var fwd = UnityEngine.Vector3.ProjectOnPlane(dorothy.transform.forward, UnityEngine.Vector3.up).normalized;
    void Shot(string view, UnityEngine.Quaternion rot, string when)
    {
        cam.transform.SetPositionAndRotation(eye, rot);
        cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        System.IO.File.WriteAllBytes("Temp/claude_shots/dof/" + name + "_" + view + "_" + when + ".png", tex.EncodeToPNG());
    }
    var level = UnityEngine.Quaternion.LookRotation(fwd) * UnityEngine.Quaternion.Euler(-4f, 0f, 0f);
    var up = UnityEngine.Quaternion.LookRotation(fwd) * UnityEngine.Quaternion.Euler(-55f, 0f, 0f);
    Shot("road", level, "before"); Shot("up", up, "before");
    if (dof != null)
    {
        float end = dof.gaussianEnd.value, radius = dof.gaussianMaxRadius.value, start = dof.gaussianStart.value;
        sb.AppendLine(name + ": dof start " + start + " end " + end + " radius " + radius);
        dof.gaussianEnd.value = UnityEngine.Mathf.Max(end, 350f) == end && end > 120f ? end : 350f; dof.gaussianMaxRadius.value = 0.5f;
        Shot("road", level, "after"); Shot("up", up, "after");
        dof.gaussianEnd.value = end; dof.gaussianMaxRadius.value = radius;
    }
    else sb.AppendLine(name + ": no DOF");
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
}
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
