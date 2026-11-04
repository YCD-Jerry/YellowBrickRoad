// N-27: the great shot at fixed times, read: the camera's position, rotation and field of view, and where the house is in the frame. Scene not saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch0-storm-20261104";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f;
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
typeof(YBR.Gameplay.ColorGrade).GetMethod("Awake", flags).Invoke(grade, null);
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
wind.SetImmediate(1f);
var cut = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.TornadoCutscene>();
var cs = new UnityEditor.SerializedObject(cut);
var funnel = (UnityEngine.ParticleSystem)cs.FindProperty("m_Funnel").objectReferenceValue;
var vcamGo = (UnityEngine.GameObject)cs.FindProperty("m_Camera").objectReferenceValue;
var house = (UnityEngine.Transform)cs.FindProperty("m_House").objectReferenceValue;
var hide = cs.FindProperty("m_HideDuring"); for (int i = 0; i < hide.arraySize; i++) if (hide.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.GameObject g) g.SetActive(false);
vcamGo.SetActive(true);
cut.Prepare();
const int W = 480, H = 270, Cols = 6, Rows = 3;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * Rows, UnityEngine.TextureFormat.RGB24, false);
var log = new System.Text.StringBuilder();
var times = new[] { 0.5f, 2.5f, 3.5f, 5f, 6.5f, 8f, 9.5f, 10.5f, 11.5f, 12.5f, 13f, 13.5f, 14f, 14.5f, 15f, 15.4f, 0f, 0f };
var startPos = vcamGo.transform.position; var startRot = vcamGo.transform.rotation; float startFov = cut.FieldOfView;
float now = 0f; const float dt = 1f / 15f; float maxPos = 0f, maxRot = 0f, maxFov = 0f; float leftAt = -1f;
int shot = 0;
// The whole 15.5 s, every step read for any movement at all, and when the house's lowest point leaves the top.
go.transform.SetPositionAndRotation(startPos, startRot); cam.fieldOfView = startFov;
var corners = new[] { new UnityEngine.Vector3(-3.5f, 0f, -3f), new UnityEngine.Vector3(3.5f, 0f, -3f), new UnityEngine.Vector3(-3.5f, 0f, 3f), new UnityEngine.Vector3(3.5f, 0f, 3f) };
while (now < cut.Duration)
{
    now += dt;
    cut.Pose(now); funnel.Simulate(dt, true, false, false);
    maxPos = System.Math.Max(maxPos, UnityEngine.Vector3.Distance(vcamGo.transform.position, startPos));
    maxRot = System.Math.Max(maxRot, UnityEngine.Quaternion.Angle(vcamGo.transform.rotation, startRot));
    maxFov = System.Math.Max(maxFov, System.Math.Abs(cut.FieldOfView - startFov));
    float low = 9f, high = -9f;
    foreach (var c in corners) { var v = cam.WorldToViewportPoint(house.TransformPoint(c)).y; low = System.Math.Min(low, v); v = cam.WorldToViewportPoint(house.TransformPoint(c + UnityEngine.Vector3.up * 4.7f)).y; high = System.Math.Max(high, v); }
    if (leftAt < 0f && low > 1f) leftAt = now;
    if (shot < 16 && now >= times[shot])
    {
        cut.Pose(times[shot]);
        cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        sheet.SetPixels(shot % Cols * W, (Rows - 1 - shot / Cols) * H, W, H, tex.GetPixels());
        log.AppendLine($"t{times[shot]:0.0}: camera {vcamGo.transform.position.x:0.000},{vcamGo.transform.position.y:0.000},{vcamGo.transform.position.z:0.000} euler {vcamGo.transform.eulerAngles.x:0.00},{vcamGo.transform.eulerAngles.y:0.00},{vcamGo.transform.eulerAngles.z:0.00} fov {cut.FieldOfView:0.0}; house y {house.position.y:0.0} in frame {low:0.00}..{high:0.00}");
        shot++;
    }
}
log.AppendLine($"over {cut.Duration:0.0} s: camera moved at most {maxPos:0.000000} m, turned {maxRot:0.000000} deg, fov changed {maxFov:0.000000}; house's lowest corner left the top at {leftAt:0.0} s; black from {cut.Duration - 1.7f:0.0} s to {cut.Duration - 0.1f:0.0} s");
System.IO.File.WriteAllBytes($"{folder}/n27_fixed.jpg", UnityEngine.ImageConversion.EncodeToJPG(sheet, 88));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
