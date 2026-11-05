if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// The three fountains in the built Chapter 6: is every mesh there, what does each look like. Nothing is saved: the scene is opened afresh at the end.
var scenePath = "Assets/_Project/Scenes/Ch6_EmeraldCity.unity";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/perfume-fountain-20261105/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE FAILED " + name + " " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.Transform Find(string n) { foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (t.name == n) return t; return null; }
try {
  foreach (var n in new[] { "EC_Fountain_Street", "EC_CourtyardFountain", "EC_PerfumeFountain" }) {
    var f = Find(n);
    if (f == null) { info += n + ": NOT FOUND\n"; continue; }
    info += n + " at " + f.position.ToString("F2") + ":";
    foreach (var w in f.GetComponentsInChildren<UnityEngine.Transform>(true)) if (w.name == "Water" && w.childCount > 0) {
      foreach (UnityEngine.Transform c in w) {
        var mf = c.GetComponent<UnityEngine.MeshFilter>();
        var ps = c.GetComponent<UnityEngine.ParticleSystem>();
        if (mf != null) info += " " + c.name + "=" + (mf.sharedMesh != null ? mf.sharedMesh.name : "NULL") + "/" + (c.GetComponent<UnityEngine.Renderer>().sharedMaterial != null ? "mat" : "NOMAT");
        if (ps != null) { info += " " + c.name + "=" + (ps.shape.mesh != null ? ps.shape.mesh.name : "NULL") + "/" + (c.GetComponent<UnityEngine.Renderer>().sharedMaterial != null ? "mat" : "NOMAT"); ps.Simulate(2f, true, true); }
      }
    }
    var model = f.Find(n == "EC_CourtyardFountain" ? "EC2_FountainCourt" : "EC2_FountainStreet");
    info += " model " + (model != null ? "scale " + model.localScale.x.ToString("F2") + " bounds " + model.GetComponentInChildren<UnityEngine.Renderer>().bounds.size.ToString("F2") : "NONE") + "\n";
  }
  var street = Find("EC_Fountain_Street").position;
  var perfume = Find("EC_PerfumeFountain").position;
  var up = UnityEngine.Vector3.up;
  Shot("_warm", street + new UnityEngine.Vector3(5f, 1.7f, -6f), street + up * 1.5f);
  Shot("_warm", street + new UnityEngine.Vector3(5f, 1.7f, -6f), street + up * 1.5f);
  Shot("street", street + new UnityEngine.Vector3(5f, 1.7f, -6f), street + up * 1.5f);
  Shot("street_near", street + new UnityEngine.Vector3(2.4f, 1.6f, -2.6f), street + up * 1.4f);
  var court = Find("EC_CourtyardFountain").position;
  Shot("court", court + new UnityEngine.Vector3(7f, 1.7f, -8f), court + up * 2f);
  Shot("perfume_room", new UnityEngine.Vector3(-16.6f, 1.6f, 78.6f), perfume + up * 0.9f, 60f);
  Shot("perfume", perfume + new UnityEngine.Vector3(-1.9f, 1.25f, 1.7f), perfume + up * 0.8f);
  Shot("perfume_near", perfume + new UnityEngine.Vector3(-1.0f, 1.3f, 0.9f), perfume + up * 0.85f);
  System.IO.File.Delete(root + "_warm.png");
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; }
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
try { System.IO.File.WriteAllText(root + "info.txt", info); } catch { }
return info;
