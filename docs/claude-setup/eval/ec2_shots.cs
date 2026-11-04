if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-city-20261105/";
System.IO.Directory.CreateDirectory(root);
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
var info = "scene " + sc.name + "\n";
var skyline = UnityEngine.GameObject.Find("Skyline2");
info += "skyline children " + (skyline != null ? skyline.transform.childCount : -1) + "\n";
foreach (var n in new[] { "EC2_PalacePortal", "SM_EC_PalaceFacade_Frame", "EC2_GrandSpire" }) {
  var g = UnityEngine.GameObject.Find(n);
  if (g == null) { info += n + " MISSING\n"; continue; }
  var rs = g.GetComponentsInChildren<UnityEngine.Renderer>();
  var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
  info += n + " renderers " + rs.Length + " lod " + (g.GetComponent<UnityEngine.LODGroup>() != null) + " x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + " y " + b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1") + " z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1") + "\n";
}
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, float x, float y, float z, float tx, float ty, float tz, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = new UnityEngine.Vector3(x, y, z); cam.transform.LookAt(new UnityEngine.Vector3(tx, ty, tz));
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
try {
  Shot("a_road_far", 0f, 2.2f, -60f, 4f, 40f, 60f, 60f);
  Shot("b_road_near", 0f, 1.7f, -18f, 2f, 18f, 30f, 60f);
  Shot("c_street", 0f, 1.7f, 12f, 0f, 16f, 60f, 62f);
  Shot("d_square", 0f, 1.7f, 53f, 0f, 20f, 80f, 66f);
  Shot("e_portal", 0f, 1.7f, 58f, 0f, 12f, 72f, 62f);
  Shot("f_door", 0f, 1.6f, 64f, 0f, 4f, 72f, 60f);
  Shot("g_side", -18f, 1.7f, 58f, 8f, 18f, 74f, 62f);
  Shot("h_far", -220f, 60f, -340f, 8f, 60f, 80f, 26f);
  Shot("i_fountain_court", -7f, 1.7f, 54f, 0f, 2.8f, 62f, 62f);
  Shot("j_fountain_street", -2.6f, 1.7f, 24f, 0f, 1.4f, 30f, 62f);
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); }
System.IO.File.WriteAllText(root + "info.txt", info);
return info;
