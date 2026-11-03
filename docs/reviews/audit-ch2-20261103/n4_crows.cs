// N-4: each crow close up on its stalk, and all three from the road where she first sees them. docs/reviews/audit-ch2-20261103/n4_crows.png. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var said = "";
var crows = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var t in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.StalkBird>(UnityEngine.FindObjectsSortMode.None)) crows.Add(t.transform);
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 600f;
int W = 640, H = 400; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * 2, H * 2, UnityEngine.TextureFormat.RGB24, false);
int shot = 0;
void Shoot(UnityEngine.Vector3 eye, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; go.transform.position = eye; go.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels(W * (shot % 2), H * (shot / 2), W, H, tex.GetPixels()); shot++;
}
foreach (var crow in crows)
{
    var r = crow.GetComponentInChildren<UnityEngine.MeshRenderer>();
    var model = crow.Find("Model");
    var bounds = model != null ? model.GetComponentInChildren<UnityEngine.Renderer>().bounds : r.bounds;
    said += crow.name + " at " + crow.position.ToString("F2") + " on " + crow.parent.name + " size " + bounds.size.ToString("F2") + " feet " + bounds.min.y.ToString("F2") + "; ";
    Shoot(crow.position + new UnityEngine.Vector3(0.9f, 0.08f, -0.7f), crow.position + UnityEngine.Vector3.up * 0.1f, 35f);
}
// From the road, walking up: x = 0, a little south of the pole's line, her eye height behind her.
Shoot(new UnityEngine.Vector3(1.5f, UnityEngine.Camera.main != null ? 3f : 3f, -6f), new UnityEngine.Vector3(-7f, 2f, 1f), 50f);
sheet.Apply(); System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103/n4_crows.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return crows.Count + " crows: " + said;
