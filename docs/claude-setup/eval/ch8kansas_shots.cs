if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Chapter 8's Kansas models where the graybox has its boxes, in the scene's own light, the boxes' renderers hidden for the moment: the farmhouse (by day, its windows lit, its door open), the barn and the barnyard fence. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/kansas/u1/";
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
UnityEngine.Vector3 K(float x, float z, float y = 0f) => YBR.Narrative.Ch8Layout.K(x, z) + UnityEngine.Vector3.up * y;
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
  UnityEngine.Transform kansas = null;
  foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name == "Kansas" && t.gameObject.scene == scene) kansas = t;
  if (kansas == null) return "no Kansas in the scene";
  var boxes = new System.Collections.Generic.HashSet<string> { "House", "Roof", "Door", "Dark", "Lit", "Barn", "BarnRoof", "Fence" };
  foreach (var r in kansas.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled && boxes.Contains(r.name)) { r.enabled = false; hidden.Add(r); }
  info += "hid " + hidden.Count + " graybox renderers\n";
  var house = Put("Assets/_Project/Art/Environment/Ch8/SM_NewFarmhouse.fbx", K(0f, 0f));
  var barn = Put("Assets/_Project/Art/Environment/Ch8/SM_Barn.fbx", K(19f, 6f));
  var fence = Put("Assets/_Project/Art/Environment/Ch8/SM_BarnFence.fbx", K(19f, 6f));
  if (house == null || barn == null || fence == null) return info;
  Shot("arrive", K(-7f, -24f, 1.6f), K(4f, 0f, 2.6f), 50f);
  Shot("house_front", K(-3f, -14f, 1.6f), K(0f, 0f, 2.4f), 45f);
  Shot("house_q", K(10f, -11f, 1.7f), K(0f, 0f, 2.4f), 45f);
  Shot("door", K(-1.3f, -8.2f, 1.6f), K(0f, -3.6f, 1.7f), 45f);
  Shot("gable", K(1.2f, -7.2f, 1.6f), K(0f, -3.6f, 3.9f), 45f);
  Shot("house_back", K(-9f, 12f, 2f), K(0f, 0f, 2.4f), 45f);
  Shot("barnyard", K(9f, -15f, 1.7f), K(19f, 0f, 2.6f), 50f);
  Shot("barn_q", K(31f, -9f, 2f), K(19f, 6f, 3f), 50f);
  Shot("barn_door", K(17.5f, -4f, 1.6f), K(19f, 2.5f, 1.8f), 50f);
  Shot("wide", K(-16f, -30f, 7f), K(9f, 2f, 1.5f), 45f);
  // The door swung in, as when she opens it, and the windows lit, as at night.
  var leaf = house.transform.Find("Door");
  if (leaf) { leaf.localRotation = UnityEngine.Quaternion.Euler(0f, -75f, 0f); Shot("door_open", K(-1.3f, -8.2f, 1.6f), K(0f, -3.6f, 1.7f), 45f); leaf.localRotation = UnityEngine.Quaternion.identity; }
  var glass = house.transform.Find("WindowGlass");
  var lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(YBR.EditorTools.Ch8PropArt.GlassLit);
  if (glass && lit) { glass.GetComponent<UnityEngine.Renderer>().sharedMaterial = lit; Shot("house_lit", K(-3f, -14f, 1.6f), K(0f, 0f, 2.4f), 45f); }
  else info += "no lit swap: glass " + (glass != null) + " lit " + (lit != null) + "\n";
} finally {
  foreach (var r in hidden) if (r) r.enabled = true;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
