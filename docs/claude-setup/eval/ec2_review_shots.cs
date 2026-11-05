if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// The review's fixes in the built Chapter 6: the guest room, the screen and its chair, the curtain, the bell's rope, the hall from the square. Look only; nothing is saved: the scene is opened afresh at the end.
var scenePath = "Assets/_Project/Scenes/Ch6_EmeraldCity.unity";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-review-20261105/fixed/";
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
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
try {
  foreach (var n in new[] { "EC2_OzChair", "EC2_Screen", "EC_OzChair", "EC_Screen", "EC2_CurtainL", "EC2_CurtainR", "EC2_CurtainRail", "EC2_GateBell", "EC2_GateRope", "EC_GreenBed", "EC_Wardrobe", "WardrobeDoor", "EmeraldBehindScreen", "EC2_GuestRoom" }) {
    var f = Find(n);
    if (f == null) { info += n + ": NOT FOUND\n"; continue; }
    var r = f.GetComponentInChildren<UnityEngine.Renderer>();
    var c = f.GetComponentInChildren<UnityEngine.Collider>();
    info += n + " at " + f.position.ToString("F2") + " yaw " + f.eulerAngles.y.ToString("F0") + (r != null ? " bounds " + r.bounds.center.ToString("F2") + " size " + r.bounds.size.ToString("F2") : "") + (c != null ? " collider " + c.bounds.center.ToString("F2") + " " + c.bounds.size.ToString("F2") : "") + "\n";
  }
  var silk = UnityEditor.AssetDatabase.FindAssets("EC_Silk t:Material");
  info += "EC_Silk materials: " + silk.Length + "\n";
  Shot("_warm", V(-11.2f, 1.6f, 77f), V(-15f, 1.4f, 77.2f), 62f);
  Shot("_warm", V(-11.2f, 1.6f, 77f), V(-15f, 1.4f, 77.2f), 62f);
  Shot("guest_door", V(-11f, 1.6f, 77f), V(-15f, 1.4f, 77.2f), 66f);
  Shot("guest_bed", V(-13.4f, 1.6f, 76.4f), V(-16f, 1.1f, 78.6f), 48f);
  Shot("guest_wardrobe", V(-14f, 1.6f, 77.6f), V(-17f, 1.15f, 74.9f), 50f);
  Shot("guest_window", V(-13.4f, 1.6f, 77f), V(-17.7f, 1.9f, 77f), 50f);
  // The screen from the door and the stand, and from behind it, the chair; Oz's room's light as it is.
  Shot("screen_door", V(0f, 1.6f, 94.2f), V(4.76f, 1.2f, 110.67f), 40f);
  Shot("screen_stand", V(0f, 1.6f, 108.5f), V(4.76f, 1.2f, 110.67f), 60f);
  Shot("screen_behind", V(7.6f, 1.6f, 113f), V(4.9f, 1f, 111f), 55f);
  Shot("screen_near", V(2.9f, 1.5f, 108.2f), V(4.76f, 1.3f, 110.67f), 55f);
  // The curtain and the bell.
  var rail = Find("EC2_CurtainRail");
  if (rail != null) { var p = rail.position; Shot("curtain_street", p + V(1.2f, -3.0f, -6.2f), p + V(0f, -2.2f, 0f), 55f); Shot("curtain_near", p + V(-1.5f, -2.9f, -2.2f), p + V(-0.5f, -1.8f, 0f), 60f); }
  Shot("bell", V(3.2f, 1.6f, -3.0f), V(4.56f, 3.2f, -0.75f), 55f);
  // The review's views: h1 from the hall's south door, h4 the palace's south front, and over the hall from the square.
  Shot("hall_in", V(0f, 1.7f, 73.2f), V(0f, 3.5f, 90f), 62f);
  Shot("corridor_end", V(0.4f, 1.3f, 88.8f), V(0f, 5.4f, 93f), 62f);
  Shot("hall_up", V(0f, 1.7f, 76f), V(5f, 7f, 82f), 70f);
  Shot("palace_front", V(0f, 1.7f, 34f), V(0f, 16f, 80f), 60f);
  Shot("throne_floor", V(1.5f, 1.6f, 99f), V(0f, 0f, 105f), 60f);
  Shot("gate_floor", V(1.6f, 1.6f, 1.6f), V(0f, 0f, 4.4f), 60f);
  System.IO.File.Delete(root + "_warm.png");
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; }
System.IO.File.WriteAllText(root + "info.txt", info);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
return info;
