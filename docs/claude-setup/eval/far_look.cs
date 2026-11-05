if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Chapter 4's far city, old and new from the same cameras, in Chapter 4's own light. Nothing is saved: the scene is opened afresh at the end.
var info = "";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-farcity-20261105/";
System.IO.Directory.CreateDirectory(root);
var scenePath = "Assets/_Project/Scenes/Ch4_CowardlyLion.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
var city = UnityEngine.GameObject.Find("EmeraldCityFar");
if (city == null) return "no EmeraldCityFar";
var at = city.transform.position;
var old = city.GetComponentsInChildren<UnityEngine.Renderer>();
var glow = old.Length > 0 ? old[0].sharedMaterial : null;
info += "city at " + at + " pieces " + old.Length + " material " + (glow != null ? glow.name : "none") + "\n";
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, float x, float y, float z, float fov) {
  cam.fieldOfView = fov; cam.transform.position = new UnityEngine.Vector3(x, y, z); cam.transform.LookAt(at + new UnityEngine.Vector3(0f, 8f, 0f));
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.Delete(root + name + ".png"); System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE FAILED " + name + " " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
try {
  foreach (var (n, z, fov) in new[] { ("bank", 60f, 50f), ("near", 130f, 50f) }) Shot("old_" + n, at.x, 3f, z, fov);
  foreach (var r in old) r.enabled = false;
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch6/City/SM_EC2_FarCity.fbx");
  var mf = asset.GetComponentInChildren<UnityEngine.MeshFilter>();
  info += "model tris " + mf.sharedMesh.triangles.Length / 3 + " bounds " + mf.sharedMesh.bounds.size + "\n";
  var far = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(asset);
  far.transform.SetPositionAndRotation(at + new UnityEngine.Vector3(0f, 0f, -11.5f), UnityEngine.Quaternion.Euler(0f, 180f, 0f));
  far.transform.localScale = UnityEngine.Vector3.one * 0.15f;
  foreach (var r in far.GetComponentsInChildren<UnityEngine.Renderer>()) { var slots = r.sharedMaterials; for (int i = 0; i < slots.Length; i++) slots[i] = glow; r.sharedMaterials = slots; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
  foreach (var (n, z, fov) in new[] { ("bank", 60f, 50f), ("near", 130f, 50f) }) Shot("new_" + n, at.x, 3f, z, fov);
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; }
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
try { System.IO.File.WriteAllText(root + "info.txt", info); } catch { }
return info;
