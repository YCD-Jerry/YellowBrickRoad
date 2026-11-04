// N-77 (D-4: GPT draws from a picture of the game): SourceArt/concept/ref/ART-221a/. The road, the corn and the blue fence with the Scarecrow and crows out of it
// (this page comes before she meets him); and the Scarecrow and the corn close to, to show how they look. Chapter 2's own light and post. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
const string Out = "D:/GameDev/YellowBrickRoad/SourceArt/concept/ref/ART-221a/";
System.IO.Directory.CreateDirectory(Out);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 600f; cam.fieldOfView = 50f;
int W = 1536, H = 1024; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
float G(float a, float b) => YBR.Gameplay.OzLand.GroundHeight(a, b);
void Shoot(string name, UnityEngine.Vector3 eye, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; go.transform.position = eye; go.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(Out + name, tex.EncodeToPNG());
}
// Close first, with him on the pole.
var man = UnityEngine.GameObject.Find("Scarecrow");
Shoot("ch2_scarecrow_corn_close.png", new UnityEngine.Vector3(-3.6f, G(-3.6f, -2.2f) + 2.3f, -2.2f), man.transform.position + UnityEngine.Vector3.up * 1.1f, 42f);
man.SetActive(false);
var pole = UnityEngine.GameObject.Find("Pole"); if (pole != null) pole.SetActive(false);
foreach (var crow in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.CrowFlight>(UnityEngine.FindObjectsSortMode.None)) crow.gameObject.SetActive(false);
Shoot("ch2_road_corn_wide.png", new UnityEngine.Vector3(2.5f, G(2.5f, -12f) + 3f, -12f), new UnityEngine.Vector3(-4f, G(-4f, 4f) + 1.5f, 4f), 50f);
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "pole " + (pole != null) + "; shots in " + Out;
