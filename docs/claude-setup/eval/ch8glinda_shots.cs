if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Glinda's castle (ch8_glinda.py) where Chapter 8's graybox has its boxes, in the scene's own light, the boxes' renderers hidden for the moment: outside, the hall, the throne of rubies, the terrace. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/glinda/u1/";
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
UnityEngine.Vector3 Q(float x, float z, float y = 0f) => YBR.Narrative.Ch8Layout.Q(x, z) + UnityEngine.Vector3.up * y;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1100, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1100, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1100, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 at) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, UnityEngine.Quaternion.identity);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go);
  var b = new UnityEngine.Bounds(at, UnityEngine.Vector3.zero); int tris = 0; var mats = new System.Collections.Generic.HashSet<string>();
  foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { b.Encapsulate(r.bounds); foreach (var m in r.sharedMaterials) mats.Add(m ? m.name + "(" + m.shader.name.Replace("Universal Render Pipeline/", "") + ")" : "NULL");
    var mesh = r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh; if (mesh) { tris += mesh.triangles.Length / 3; info += "  " + r.name + " local " + r.transform.localPosition.ToString("F3") + " rot " + r.transform.localEulerAngles.ToString("F1") + " colors " + (mesh.colors32.Length > 0) + "\n"; } }
  info += System.IO.Path.GetFileNameWithoutExtension(path) + " size " + b.size.ToString("F2") + " min " + (b.min - at).ToString("F2") + " tris " + tris + " mats " + string.Join(",", mats) + "\n";
  return go; }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  UnityEngine.Transform quad = null;
  foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name == "Quadling" && t.gameObject.scene == scene) quad = t;
  if (quad == null) return "no Quadling in the scene";
  var boxes = new System.Collections.Generic.HashSet<string> { "WallSouthL", "WallSouthR", "OverDoor", "WallNorth", "WallEast", "WallWestS", "WallWestN", "OverArch", "Roof",
    "TowerS", "TowerE", "TerraceFloor", "RailWest", "RailSouth", "RailNorth", "RubyThrone" };
  foreach (var r in quad.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled && boxes.Contains(r.name)) { r.enabled = false; hidden.Add(r); }
  info += "hid " + hidden.Count + " graybox renderers\n";
  const string dir = "Assets/_Project/Art/Environment/Ch8/";
  var castle = Put(dir + "SM_GlindaCastle.fbx", Q(0f, 0f));
  Put(dir + "SM_GlindaHall.fbx", Q(0f, 0f));
  Put(dir + "SM_GlindaThrone.fbx", Q(0f, 14.6f));
  Put(dir + "SM_GlindaTerrace.fbx", Q(0f, 0f));
  if (castle == null) return info;
  Shot("front", Q(-12f, -24f, 2f), Q(0f, 0f, 5f), 50f);
  Shot("portal", Q(3f, -9f, 1.7f), Q(0f, -0.3f, 3.5f), 50f);
  Shot("wide", Q(-30f, -35f, 25f), Q(-6f, 6f, 2f), 45f);
  Shot("terrace", Q(-10f, 7f, 1.7f), Q(-23f, 7f, 0.8f), 55f);
  Shot("arch", Q(-17f, 6.4f, 1.7f), Q(-8.3f, 6.4f, 2.5f), 55f);
  Shot("from_desert", Q(-36f, -12f, -0.8f), Q(-16f, 4f, 0f), 50f);
  Shot("hall_closed", Q(0f, 2f, 1.7f), Q(0f, 15f, 2.8f), 55f);
  Shot("throne", Q(1.5f, 11f, 1.6f), Q(0f, 14.6f, 1.6f), 50f);
  Shot("hall_west", Q(4f, 9f, 1.7f), Q(-7.7f, 6.4f, 3f), 55f);
  // The doors open into the hall.
  var dl = castle.transform.Find("DoorL"); var dr = castle.transform.Find("DoorR");
  if (dl) dl.localRotation = UnityEngine.Quaternion.Euler(0f, -85f, 0f); else info += "no DoorL\n";
  if (dr) dr.localRotation = UnityEngine.Quaternion.Euler(0f, 85f, 0f); else info += "no DoorR\n";
  Shot("doors_open", Q(0f, -7f, 1.7f), Q(0f, 8f, 2f), 50f);
  Shot("doors_inside", Q(2.5f, 5f, 1.7f), Q(-1f, 0.3f, 2f), 55f);
} finally {
  foreach (var r in hidden) if (r) r.enabled = true;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
