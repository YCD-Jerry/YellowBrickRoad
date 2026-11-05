if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Chapter 8's models where the chapter puts them, in its own light, the graybox stand-ins hidden for the moment: the balloon at four fills. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/ball/u1/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch8_HomeAgain.unity");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.GameObject>();
var camGo = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(900, 640, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(900, 640, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 640), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 at, UnityEngine.Quaternion rot) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, rot);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go);
  var b = new UnityEngine.Bounds(at, UnityEngine.Vector3.zero); int tris = 0; var mats = new System.Collections.Generic.HashSet<string>();
  foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { b.Encapsulate(r.bounds); foreach (var m in r.sharedMaterials) mats.Add(m ? m.name : "NULL");
    var mesh = r is UnityEngine.SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh; if (mesh) { tris += mesh.triangles.Length / 3; if (mesh.blendShapeCount > 0) { var n = ""; for (int i = 0; i < mesh.blendShapeCount; i++) n += mesh.GetBlendShapeName(i) + " "; info += r.name + " blend shapes " + n + "\n"; } } }
  info += System.IO.Path.GetFileNameWithoutExtension(path) + " size " + b.size.ToString("F2") + " tris " + tris + " mats " + string.Join(",", mats) + "\n";
  return go; }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  UnityEngine.Transform graybox = null;
  foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name == "Balloon" && t.gameObject.scene == scene) graybox = t;
  if (graybox == null) return "no Balloon in the scene";
  var at = graybox.position;
  info += "balloon at " + at.ToString("F2") + " active " + graybox.gameObject.activeInHierarchy + "\n";
  foreach (var r in graybox.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled) { r.enabled = false; hidden.Add(r); }
  var balloon = Put("Assets/_Project/Art/Environment/Ch8/SM_Balloon.fbx", at, graybox.rotation);
  if (balloon == null) return info;
  var fill = balloon.AddComponent<YBR.Gameplay.BalloonFill>();
  foreach (var r in balloon.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) { r.updateWhenOffscreen = true; info += "bag local " + r.transform.localPosition.ToString("F2") + "\n"; }
  foreach (var (tag, f) in new[] { ("f000", 0f), ("f033", 1f / 3f), ("f055", 0.55f), ("f067", 2f / 3f), ("f100", 1f) }) {
    fill.Fill = f;
    Shot(tag + "_crowd", at + V(-3f, 1.6f, -13f), at + V(1f, f > 0.5f ? 4.5f : 0.8f, 0f), 55f);
  }
  fill.Fill = 1f;
  Shot("full_far", at + V(-10f, 2f, -24f), at + V(0f, 5f, 0f), 50f);
  Shot("full_under", at + V(1.4f, 1.5f, -1.8f), at + V(0f, 4f, 0f), 80f);
  Shot("basket", at + V(1.6f, 1.7f, -2.2f), at + V(0f, 0.6f, 0f), 50f);
} finally {
  foreach (var r in hidden) if (r) r.enabled = true;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
