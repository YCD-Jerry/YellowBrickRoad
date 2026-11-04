// The modelled pole, signpost and rock in Chapter 2's own light, and their real sizes in the scene. props.png: the pole from where she talks to him, the pole close, the
// signpost from the fork, the signpost close, a rock by the road, the fork. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
bool wasAsync = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;      // flat cyan otherwise
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var said = "";
UnityEngine.Bounds Size(UnityEngine.GameObject g)
{
    var rs = g.GetComponentsInChildren<UnityEngine.Renderer>(); var b = rs[0].bounds;
    foreach (var r in rs) b.Encapsulate(r.bounds);
    return b;
}
float G(float a, float b) => YBR.Gameplay.OzLand.GroundHeight(a, b);
var pole = UnityEngine.GameObject.Find("SM_ScarecrowPole"); var post = UnityEngine.GameObject.Find("SM_FallenSignpost"); var sign = UnityEngine.GameObject.Find("FallenSignpost");
var bp = Size(pole); var bs = Size(post);
said += "pole bounds " + bp.size.ToString("F2") + " foot " + bp.min.y.ToString("F2") + " ground " + G(pole.transform.position.x, pole.transform.position.z).ToString("F2") + "\n";
said += "sign bounds " + bs.size.ToString("F2") + " low " + bs.min.y.ToString("F2") + " ground " + G(sign.transform.position.x, sign.transform.position.z).ToString("F2") + " colliders " + sign.GetComponents<UnityEngine.BoxCollider>().Length + "\n";
foreach (var name in new[] { "Pole", "Crossbar" }) { var o = UnityEngine.GameObject.Find(name); said += name + " renderer " + (o.GetComponent<UnityEngine.Renderer>() != null) + " collider " + (o.GetComponent<UnityEngine.Collider>() != null) + "\n"; }
UnityEngine.Transform rock = null;
var road = new UnityEngine.Vector3(0f, 0f, 14f);
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
    if (t.name == "MossyRock" && (rock == null || (t.position - road).sqrMagnitude < (rock.position - road).sqrMagnitude)) rock = t;
said += "nearest rock " + (rock != null ? rock.position.ToString("F1") + " size " + Size(rock.gameObject).size.ToString("F2") : "none") + "\n";
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null && main != cam) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 900f;
int W = 800, H = 500; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * 3, H * 2, UnityEngine.TextureFormat.RGB24, false);
int shot = 0;
void Shoot(UnityEngine.Vector3 eye, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; go.transform.position = eye; go.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels(W * (shot % 3), H * (1 - shot / 3), W, H, tex.GetPixels()); shot++;
}
var p = pole.transform.position; var s = sign.transform.position;
Shoot(new UnityEngine.Vector3(p.x + 3f, G(p.x + 3f, p.z - 1.5f) + 1.5f, p.z - 1.5f), p + UnityEngine.Vector3.up * 1.8f, 55f);
Shoot(new UnityEngine.Vector3(p.x + 0.9f, p.y + 3.1f, p.z - 1.3f), p + UnityEngine.Vector3.up * 2.5f, 45f);
Shoot(new UnityEngine.Vector3(0f, G(0f, 11f) + 1.5f, 11f), s + UnityEngine.Vector3.up * 0.3f, 40f);
Shoot(s + new UnityEngine.Vector3(1.8f, 1.1f, -1.4f), s + UnityEngine.Vector3.up * 0.1f, 45f);
if (rock != null) Shoot(rock.position + new UnityEngine.Vector3(2.5f, 1.2f, -2.5f), rock.position + UnityEngine.Vector3.up * 0.3f, 40f);
Shoot(new UnityEngine.Vector3(1f, G(1f, 7f) + 1.5f, 7f), new UnityEngine.Vector3(0f, 1f, 22f), 55f);
sheet.Apply(); System.IO.File.WriteAllBytes(Out + "props.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.EditorSettings.asyncShaderCompilation = wasAsync;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said;
