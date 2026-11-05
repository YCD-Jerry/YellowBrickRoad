// N-87, edit mode: the door from the same cameras, from the room and from the yard, shut and open. Each camera also shimmers by a millimetre for six frames and every pixel that jumps is painted red: that is what flickers (z-fighting), with no particles or fade in the frame. Tag read from n87_tag.txt. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/n87_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/n87-door-20261105";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
bool async = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // or a shader still compiling comes out flat cyan
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
var log = new System.Text.StringBuilder();
var house = (UnityEngine.Transform)F("m_House"); var door = (UnityEngine.Transform)F("m_Door");
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform; player.position = new UnityEngine.Vector3(40f, -30f, 40f);
((UnityEngine.Component)F("m_Toto")).transform.position = new UnityEngine.Vector3(41f, -30f, 40f);
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
log.AppendLine($"game camera near {cam.nearClipPlane} far {cam.farClipPlane}");
const int W = 900, H = 640;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
UnityEngine.Color32[] Grab() { cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; return tex.GetPixels32(); }
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float fov, bool shimmer)
{
    cam.fieldOfView = fov;
    var p = house.TransformPoint(from); go.transform.position = p; go.transform.LookAt(house.TransformPoint(at));
    var first = Grab(); Grab(); first = Grab();
    System.IO.File.WriteAllBytes($"{folder}/{tag}_{name}.jpg", tex.EncodeToJPG(90));
    if (!shimmer) return;
    var worst = new int[first.Length];
    for (int f = 0; f < 6; f++)
    {
        go.transform.position = p + go.transform.right * (0.001f * (f - 2.5f)) + go.transform.up * (0.0007f * (f % 3 - 1));
        var now = Grab();
        for (int i = 0; i < now.Length; i++) { int d = System.Math.Abs(now[i].r - first[i].r) + System.Math.Abs(now[i].g - first[i].g) + System.Math.Abs(now[i].b - first[i].b); if (d > worst[i]) worst[i] = d; }
    }
    int bad = 0, minX = W, maxX = 0, minY = H, maxY = 0;
    for (int i = 0; i < worst.Length; i++)
    {
        if (worst[i] > 120) { bad++; int x = i % W, y = i / W; if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; first[i] = new UnityEngine.Color32(255, 0, 0, 255); }
    }
    tex.SetPixels32(first); tex.Apply();
    System.IO.File.WriteAllBytes($"{folder}/{tag}_{name}_flicker.jpg", tex.EncodeToJPG(90));
    log.AppendLine($"{name}: {bad} pixels jump over 1 mm" + (bad > 0 ? $", within x {minX}-{maxX}, y {minY}-{maxY} (y from the bottom)" : ""));
}
var V = new System.Func<float, float, float, UnityEngine.Vector3>((x, y, z) => new UnityEngine.Vector3(x, y, z));
Shot("room_square", V(0f, 1.3f, -0.4f), V(0f, 1.3f, -3f), 55f, true);
Shot("room_shot48", V(-1.5f, 1.25f, -2f), V(0.2f, 1.25f, -3f), 55f, true);
Shot("room_other", V(1.5f, 1.25f, -2f), V(-0.2f, 1.25f, -3f), 55f, true);
Shot("yard", V(-0.5f, 1.4f, -6.5f), V(0f, 1.3f, -3f), 50f, true);
Shot("yard_far", V(-1f, 1.8f, -16f), V(0f, 1.4f, -3f), 40f, true);
door.localRotation = UnityEngine.Quaternion.Euler(0f, 100f, 0f);
Shot("open_room", V(0f, 1.3f, -0.4f), V(0f, 1.3f, -3f), 55f, false);
Shot("open_yard", V(-0.5f, 1.4f, -6.5f), V(0f, 1.3f, -3f), 50f, false);
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.ShaderUtil.allowAsyncCompilation = async;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
System.IO.File.WriteAllText($"{folder}/{tag}.txt", log.ToString());
return log.ToString();
