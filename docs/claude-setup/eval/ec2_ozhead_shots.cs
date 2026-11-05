if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-114: the Great Head from where Dorothy stands, from behind her, from the door, the same cameras before and after. Look only; nothing saved, no Play.
var scenePath = "Assets/_Project/Scenes/Ch6_EmeraldCity.unity";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ozhead-n114/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
var tag = "before_";
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + tag + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.Transform Find(string n) { foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (t.name == n) return t; return null; }
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
try {
  var head = Find("OZ_GreatHead");
  if (head == null) return "no head";
  head.gameObject.SetActive(true);
  var built = head.Find("Plates") != null && head.Find("Plates/EC2_OzShell") != null;
  if (built) tag = "after_";
  var b = new UnityEngine.Bounds(head.position, UnityEngine.Vector3.zero);
  foreach (var r in head.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.name != "Glow") { b.Encapsulate(r.bounds); info += r.name + " " + r.bounds.size.ToString("F2") + " tris? " + (r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh?.triangles.Length / 3) + "\n"; }
  info += "head at " + head.position.ToString("F2") + " bounds centre " + b.center.ToString("F2") + " size " + b.size.ToString("F2") + "\n";
  if (built) {
    // The eyes as the director turns them at her, from the stand.
    var at = V(0f, 1.54f, 108.5f);
    foreach (UnityEngine.Transform eye in head.Find("Plates/Eyes")) {
      if (!eye.name.StartsWith("EC2_")) continue;
      var to = UnityEngine.Vector3.RotateTowards(-head.Find("Plates/Eyes").forward, at - eye.position, UnityEngine.Mathf.Deg2Rad * 15f, 0f);
      eye.rotation = UnityEngine.Quaternion.LookRotation(to);
    }
  }
  var aim = V(0f, 3.9f, 112f);
  Shot("_warm", V(0f, 1.6f, 108.5f), aim, 62f);
  Shot("_warm", V(0f, 1.6f, 108.5f), aim, 62f);
  // Where she stands, as she'd see it; and from behind her, roughly where the follow camera sits.
  Shot("stand", V(0f, 1.6f, 108.5f), aim, 62f);
  Shot("behind", V(0f, 2.3f, 104.6f), aim, 55f);
  Shot("door", V(0f, 1.7f, 94.2f), aim, 34f);
  Shot("side", V(5.2f, 1.7f, 107.6f), aim, 50f);
  Shot("close_face", V(0f, 2.6f, 107.2f), V(0f, 3.5f, 111.5f), 45f);
  var jaw = head.Find("Plates/Jaw");
  if (jaw != null) {
    jaw.localRotation = UnityEngine.Quaternion.Euler(-7f, 0f, 0f);
    Shot("open_stand", V(0f, 1.6f, 108.5f), aim, 62f);
    Shot("open_side", V(3.4f, 1.7f, 107.6f), aim, 50f);
    jaw.localRotation = UnityEngine.Quaternion.identity;
  }
  var cheeks = head.Find("Plates/EC2_OzCheeks");
  if (cheeks != null) {
    // The same head in other paints, the same cameras: nothing kept.
    var face = cheeks.GetComponent<UnityEngine.Renderer>().sharedMaterials[0];
    var c0 = face.GetColor("_BaseColor"); var m0 = face.GetFloat("_Metallic"); var s0 = face.GetFloat("_Smoothness");
    try {
      void Paint(string name, UnityEngine.Color c, float metal, float smooth) {
        face.SetColor("_BaseColor", c.gamma); face.SetFloat("_Metallic", metal); face.SetFloat("_Smoothness", smooth);
        Shot("paint_" + name + "_behind", V(0f, 2.3f, 104.6f), aim, 55f);
        Shot("paint_" + name + "_stand", V(0f, 1.6f, 108.5f), aim, 62f);
      }
      Paint("bronze", new UnityEngine.Color(0.11f, 0.15f, 0.1f), 0.75f, 0.5f);
      Paint("ivory", new UnityEngine.Color(0.72f, 0.66f, 0.52f), 0f, 0.42f);
    } finally { face.SetColor("_BaseColor", c0); face.SetFloat("_Metallic", m0); face.SetFloat("_Smoothness", s0); }
  }
  System.IO.File.Delete(root + tag + "_warm.png");
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; }
System.IO.File.WriteAllText(root + tag + "info.txt", info);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
return info;
