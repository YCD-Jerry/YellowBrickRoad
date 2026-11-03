// N-25: the storm's sky at three strengths from three cameras, and from the flying house. Works before and after the vortex goes. Scene not saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/n25_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch0-storm-20261104";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f;
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
typeof(YBR.Gameplay.ColorGrade).GetMethod("Awake", flags).Invoke(grade, null);
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
var vortexField = typeof(YBR.Gameplay.WindController).GetField("m_Vortex", flags);
var vortex = vortexField != null ? vortexField.GetValue(wind) as UnityEngine.Renderer : null;
var cameraField = typeof(YBR.Gameplay.WindController).GetField("m_Camera", flags);
const int W = 640, H = 360;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var shots = new[] {
    (new UnityEngine.Vector3(-6.5f, 1.5f, -11f), new UnityEngine.Vector3(0.5f, 2.6f, 0f), 50f),
    (new UnityEngine.Vector3(-20f, 1.7f, -30f), new UnityEngine.Vector3(10f, 5f, 10f), 50f),
    (new UnityEngine.Vector3(-4f, 1.4f, -8f), new UnityEngine.Vector3(-4f, 30f, 14f), 72f),
};
var strengths = new[] { 0f, 0.3f, 0.6f, 1f };
var sheet = new UnityEngine.Texture2D(W * shots.Length, H * (strengths.Length + 1), UnityEngine.TextureFormat.RGB24, false);
void Grab(int row, int col)
{
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(col * W, (strengths.Length - row) * H, W, H, tex.GetPixels());
}
for (int r = 0; r < strengths.Length; r++)
{
    wind.SetImmediate(strengths[r]);
    for (int c = 0; c < shots.Length; c++)
    {
        cam.fieldOfView = shots[c].Item3;
        go.transform.position = shots[c].Item1; go.transform.LookAt(shots[c].Item2);
        if (vortex != null) vortex.transform.position = go.transform.position;
        Grab(r, c);
    }
}
// In the air: the flying house through its window, and down its trap door.
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
var kansas = (UnityEngine.GameObject)so.FindProperty("m_KansasRoot").objectReferenceValue;
var flight = (UnityEngine.GameObject)so.FindProperty("m_FlightRoot").objectReferenceValue;
var hole = (UnityEngine.Transform)so.FindProperty("m_FlightTrapdoorHole").objectReferenceValue;
kansas.SetActive(false); flight.SetActive(true);
var setBase = typeof(YBR.Gameplay.WindController).GetMethod("SetCloudBase", flags);
if (setBase != null) setBase.Invoke(wind, new object[] { 300f, true });
wind.SetImmediate(0.9f);
var inHouse = hole.position + new UnityEngine.Vector3(-1.2f, 1.2f, -0.6f);
cam.fieldOfView = 60f;
go.transform.position = inHouse; go.transform.LookAt(new UnityEngine.Vector3(-30f, 300f, -2f));
if (vortex != null) vortex.transform.position = go.transform.position;
Grab(strengths.Length, 0);
go.transform.position = hole.position + new UnityEngine.Vector3(-1.1f, 1.5f, -1.2f); go.transform.LookAt(hole.position + UnityEngine.Vector3.down * 0.4f);
if (vortex != null) vortex.transform.position = go.transform.position;
Grab(strengths.Length, 1);
go.transform.position = hole.position + new UnityEngine.Vector3(0.05f, 2.2f, -0.5f); go.transform.LookAt(hole.position + UnityEngine.Vector3.down * 3f);
if (vortex != null) vortex.transform.position = go.transform.position;
Grab(strengths.Length, 2);
System.IO.File.WriteAllBytes($"{folder}/storm_{tag}.jpg", UnityEngine.ImageConversion.EncodeToJPG(sheet, 88));
UnityEngine.Object.DestroyImmediate(go);
UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "shot " + tag;
