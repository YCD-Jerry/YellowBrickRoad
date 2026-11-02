// The corn's answer at fixed times: the wave out from the Scarecrow, from the fence side. docs/reviews/audit-ch2-20261103/corn_wave.png. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var corn = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.CornField>();
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var from = new UnityEngine.Vector3(-8f, 0f, 1f); var eye = new UnityEngine.Vector3(1f, 7f, -14f); var her = new UnityEngine.Vector3(-6f, 0f, 0.6f); player.position = her;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.fieldOfView = 50f; cam.farClipPlane = 600f; go.transform.position = eye; go.transform.LookAt(new UnityEngine.Vector3(-8f, 0.8f, 1f));
int W = 800, H = 450; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); var sheet = new UnityEngine.Texture2D(W * 4, H, UnityEngine.TextureFormat.RGB24, false);
float dt = 1f / 30f, now = 0f; for (int i = 0; i < 40; i++) corn.Step(dt, her, her);
corn.Wave(from); int shot = 0;
foreach (var t in new[] { 0.01f, 1.0f, 1.8f, 2.8f })
{
    while (now < t) { corn.Step(dt, her, her); now += dt; }
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(W * shot++, 0, W, H, tex.GetPixels());
}
sheet.Apply(); System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103/corn_wave.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "ok";
