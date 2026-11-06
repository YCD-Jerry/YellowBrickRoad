if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Oz's tricks (ch8_tricks.py) where Chapter 8's graybox has its boxes behind the screen, in the scene's own light, the boxes' renderers hidden for the moment;
// the Head (Chapter 6's SM_OZ_GreatHead2 at 0.32) on its cart. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/tricks/u1/";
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
cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1100, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1100, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1100, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 at, UnityEngine.Quaternion rot, float scale = 1f) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, rot);
  go.transform.localScale = UnityEngine.Vector3.one * scale;
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go);
  var b = new UnityEngine.Bounds(at, UnityEngine.Vector3.zero); int tris = 0; var mats = new System.Collections.Generic.HashSet<string>();
  foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { b.Encapsulate(r.bounds); foreach (var m in r.sharedMaterials) mats.Add(m ? m.name + "(" + m.shader.name.Replace("Universal Render Pipeline/", "") + ")" : "NULL");
    var mesh = r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh; if (mesh) { tris += mesh.triangles.Length / 3; info += "  " + r.name + " local " + r.transform.localPosition.ToString("F3") + " colors " + (mesh.colors32.Length > 0) + "\n"; } }
  info += System.IO.Path.GetFileNameWithoutExtension(path) + " size " + b.size.ToString("F2") + " min " + (b.min - at).ToString("F2") + " tris " + tris + " mats " + string.Join(",", mats) + "\n";
  return go; }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  UnityEngine.Transform tricks = null;
  foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name == "Tricks" && t.gameObject.scene == scene) tricks = t;
  if (tricks == null) return "no Tricks in the scene";
  UnityEngine.Transform Child(string n) { var c = tricks.Find(n); if (c == null) info += "no " + n + "\n"; return c; }
  var head = Child("TrickHead"); var lady = Child("TrickLady"); var beast = Child("TrickBeast"); var cotton = Child("TrickCotton");
  if (head == null || lady == null || beast == null || cotton == null) return info;
  foreach (var r in tricks.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled) { r.enabled = false; hidden.Add(r); }
  info += "hid " + hidden.Count + " renderers under Tricks\n";
  // The boxes stand on the floor at their middles' height; the screen's right runs from the Head's box to the Beast's, the room lies ahead of them.
  var right = beast.position - head.position; right.y = 0f; right.Normalize();
  var ahead = UnityEngine.Vector3.Cross(right, UnityEngine.Vector3.up);
  var face = UnityEngine.Quaternion.LookRotation(ahead);
  float floor = lady.position.y - lady.lossyScale.y * 0.5f;
  UnityEngine.Vector3 OnFloor(UnityEngine.Transform t) => new UnityEngine.Vector3(t.position.x, floor, t.position.z);
  const string dir = "Assets/_Project/Art/Environment/Ch8/";
  var cart = Put(dir + "SM_TrickHead.fbx", OnFloor(head), face);
  if (cart != null) Put("Assets/_Project/Art/Environment/Ch6/SM_OZ_GreatHead2.fbx", OnFloor(head) + UnityEngine.Vector3.up * 0.335f, face, 0.32f);
  Put(dir + "SM_TrickLady.fbx", OnFloor(lady), face);
  Put(dir + "SM_TrickBeast.fbx", OnFloor(beast), face);
  Put(dir + "SM_TrickFire.fbx", cotton.position, face);
  var mid = OnFloor(lady);
  info += "floor " + floor.ToString("F2") + " ahead " + ahead.ToString("F2") + "\n";
  Shot("all", mid + ahead * 5.5f + UnityEngine.Vector3.up * 1.6f, mid + UnityEngine.Vector3.up * 0.9f, 50f);
  Shot("all_q", mid + ahead * 4f + right * 3f + UnityEngine.Vector3.up * 2f, mid + UnityEngine.Vector3.up * 0.9f, 50f);
  Shot("head", OnFloor(head) + ahead * 2.6f + right * 0.9f + UnityEngine.Vector3.up * 1.3f, OnFloor(head) + UnityEngine.Vector3.up * 0.8f, 45f);
  Shot("lady", mid + ahead * 2.2f + right * 0.5f + UnityEngine.Vector3.up * 1.4f, mid + UnityEngine.Vector3.up * 1.0f, 45f);
  Shot("beast", OnFloor(beast) + ahead * 3.4f - right * 1.4f + UnityEngine.Vector3.up * 1.5f, OnFloor(beast) + ahead * 0.3f + UnityEngine.Vector3.up * 0.9f, 45f);
  Shot("beast_head", OnFloor(beast) + ahead * 2.2f + right * 0.6f + UnityEngine.Vector3.up * 1.7f, OnFloor(beast) + ahead * 1.0f + UnityEngine.Vector3.up * 1.45f, 40f);
  Shot("fire", cotton.position + ahead * 1.6f + UnityEngine.Vector3.down * 0.3f, cotton.position + UnityEngine.Vector3.up * 0.15f, 45f);
} finally {
  foreach (var r in hidden) if (r) r.enabled = true;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
