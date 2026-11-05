if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-inside-20261105/";
System.IO.Directory.CreateDirectory(root);
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
// The people stand in their idle, not their bind pose; without forceMatrixRecalculationPerRender a Camera.Render keeps the old skin.
foreach (var r_ in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) r_.forceMatrixRecalculationPerRender = true;
foreach (var a_ in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None)) { if (a_.runtimeAnimatorController == null || !a_.gameObject.activeInHierarchy) continue; a_.Rebind(); foreach (var p_ in a_.parameters) if (p_.name == "Speed") a_.SetFloat("Speed", 0f); for (int i_ = 0; i_ < 30; i_++) a_.Update(0.1f); }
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
// A shader not yet compiled draws flat cyan: wait for it, or the shot shows a placeholder and looks like a broken shader.
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Rendering.Universal.ColorAdjustments adj = null;
var vol = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Rendering.Volume>();
if (vol != null) vol.sharedProfile.TryGet(out adj);
var filter0 = adj != null ? adj.colorFilter.value : UnityEngine.Color.white;
var sat0 = adj != null ? adj.saturation.value : 0f;
void Shot(string name, float x, float y, float z, float tx, float ty, float tz, float fov = 50f) {
  bool spec = z >= -1f;
  UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", spec ? 1f : 0f);
  if (adj != null) { adj.colorFilter.value = spec ? new UnityEngine.Color(0.94f, 1f, 0.94f) : UnityEngine.Color.white; adj.saturation.value = spec ? 10f : 0f; }
  cam.fieldOfView = fov; cam.transform.position = new UnityEngine.Vector3(x, y, z); cam.transform.LookAt(new UnityEngine.Vector3(tx, ty, tz));
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  // Something holds old images mapped now and then (error 1224): delete first, and a failure costs one image, not the rest of the round.
  try { System.IO.File.Delete(root + name + ".png"); System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "\nSAVE FAILED " + name + " " + e.Message; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
try {
  // The director hides the palace's shell once the camera's inside.
  var shell = UnityEngine.GameObject.Find("SM_EC_PalaceFacade_Frame"); if (shell != null) shell.SetActive(false);
  Shot("doormat", 1.2f, 1.6f, 77.6f, 0f, 0.2f, 74.2f, 60f);
  Shot("hall_in", 0f, 1.6f, 73.2f, 0f, 3.2f, 90f, 72f);
  Shot("hall_back", 0f, 1.6f, 90f, 0f, 3.4f, 73f, 72f);
  Shot("hall_w", 6f, 1.6f, 82f, -10f, 3f, 77f, 72f);
  Shot("hall_up", 0f, 1.2f, 81f, 0f, 7.6f, 84f, 90f);
  Shot("corridor", 0f, 1.6f, 93f, 0f, 3f, 104f, 66f);
  Shot("guest_in", -11.6f, 1.6f, 75f, -16f, 1.8f, 78f, 78f);
  Shot("guest_bed", -12f, 1.6f, 79f, -17f, 1f, 76f, 78f);
  Shot("throne_door", 0f, 1.6f, 95f, 0f, 6f, 110f, 76f);
  Shot("throne_mid", 0f, 1.6f, 100f, 0f, 3.5f, 115f, 80f);
  Shot("throne_up", 0f, 1.4f, 105f, 0f, 18f, 106f, 100f);
  Shot("throne_back", 0f, 2.4f, 113f, 0f, 4f, 94f, 76f);
  Shot("throne_seat", -3f, 1.6f, 107f, 0f, 2.5f, 111f, 60f);
  Shot("door_room", 2.5f, 1.6f, 101f, 0f, 3.6f, 93f, 62f);
  Shot("door_corr", 0.4f, 1.6f, 89.2f, 0f, 3.6f, 96f, 70f);
  Shot("door_leaf", -6f, 1.6f, 99f, -2f, 3.2f, 94f, 66f);
  Shot("screen", 4f, 1.6f, 107f, 6.2f, 1.3f, 111.8f, 54f);
  Shot("chest", 0.2f, 1.75f, 4.2f, 2.1f, 0.7f, 4.9f, 46f);
  if (shell != null) shell.SetActive(true);
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", 0f); if (adj != null) { adj.colorFilter.value = filter0; adj.saturation.value = sat0; } }
return "inside done " + info;
