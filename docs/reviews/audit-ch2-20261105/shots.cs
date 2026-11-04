// Chapter 2 audit 2026-11-05: the places the player stands, in the chapter's own light: the road, the pole, the fork and fallen signpost, the forest edge,
// the Munchkin at his gate. shots.png, or the file named in shots_name.txt. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 900f; cam.fieldOfView = 50f;
int W = 800, H = 500; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * 3, H * 2, UnityEngine.TextureFormat.RGB24, false);
float G(float a, float b) => YBR.Gameplay.OzLand.GroundHeight(a, b);
int shot = 0; var said = "";
void Shoot(UnityEngine.Vector3 eye, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; go.transform.position = eye; go.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels(W * (shot % 3), H * (1 - shot / 3), W, H, tex.GetPixels()); shot++;
}
var pole = UnityEngine.GameObject.Find("Pole").transform.position;
var man = UnityEngine.GameObject.Find("Scarecrow").transform.position;
var post = UnityEngine.GameObject.Find("FallenSignpost").transform.position;
var fork = UnityEngine.GameObject.Find("Fork"); var forkAt = fork != null ? fork.transform.position : post;
var edge = UnityEngine.GameObject.Find("ForestEdge"); var edgeAt = edge != null ? edge.transform.position : post + UnityEngine.Vector3.forward * 60f;
said += "pole " + pole + " man " + man + " post " + post + " fork " + (fork != null) + forkAt + " edge " + (edge != null) + edgeAt + "\n";
// 1 The pole from where she stands to talk. 2 Close on pole and crossbar. 3 The signpost close.
Shoot(new UnityEngine.Vector3(pole.x + 2.6f, G(pole.x + 2.6f, pole.z - 1f) + 1.5f, pole.z - 1f), man + UnityEngine.Vector3.up * 1.1f, 50f);
Shoot(new UnityEngine.Vector3(pole.x + 1.3f, G(pole.x + 1.3f, pole.z + 1.4f) + 2.1f, pole.z + 1.4f), pole + UnityEngine.Vector3.up * 1.6f, 45f);
Shoot(post + new UnityEngine.Vector3(1.6f, 1.0f, -2.2f), post, 45f);
// 4 The fork as she comes to it. 5 Looking back over the two roads. 6 The forest edge.
Shoot(new UnityEngine.Vector3(forkAt.x + 1f, G(forkAt.x + 1f, forkAt.z - 7f) + 1.5f, forkAt.z - 7f), forkAt + UnityEngine.Vector3.forward * 8f + UnityEngine.Vector3.up * 1f, 55f);
Shoot(new UnityEngine.Vector3(forkAt.x, G(forkAt.x, forkAt.z) + 9f, forkAt.z - 12f), forkAt + UnityEngine.Vector3.forward * 10f, 55f);
Shoot(new UnityEngine.Vector3(edgeAt.x, G(edgeAt.x, edgeAt.z - 8f) + 1.5f, edgeAt.z - 8f), edgeAt + UnityEngine.Vector3.forward * 12f + UnityEngine.Vector3.up * 3f, 60f);
sheet.Apply();
var name = System.IO.File.Exists(Out + "shots_name.txt") ? System.IO.File.ReadAllText(Out + "shots_name.txt").Trim() : "shots.png";
System.IO.File.WriteAllBytes(Out + name, sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said;
