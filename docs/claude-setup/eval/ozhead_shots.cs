if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// The new Head of Oz on its chair in the throne room, in that room's light: shut and speaking, and its eyes turned. The old head hidden for the moment. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/oz/u1/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.GameObject>();
var camGo = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.05f; cam.farClipPlane = 800f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 45f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(900, 700, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(900, 700, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 700), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch6/SM_OZ_GreatHead2.fbx");
if (asset == null) return "no model";
var hidden = new System.Collections.Generic.List<UnityEngine.GameObject>();
var transforms = new System.Collections.Generic.List<(UnityEngine.Transform, bool)>();
try {
  // Where the chair is: OZ_GreatHead's own place, its x and z, on the seat (the street's top + 1.36).
  UnityEngine.GameObject oldHead = null;
  foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name == "OZ_GreatHead" && t.gameObject.scene == scene) oldHead = t.gameObject;
  if (oldHead == null) return "no OZ_GreatHead in the scene";
  var was = oldHead.transform.position;
  info += "old head at " + was.ToString("F2") + " active " + oldHead.activeSelf + "\n";
  var seat = V(was.x, was.y - 3.2f + 1.36f, was.z + 0.2f);
  var oldActive = oldHead.activeSelf;
  var head = UnityEngine.Object.Instantiate(asset);
  foreach (var t in head.GetComponentsInChildren<UnityEngine.Transform>(true)) { t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave; info += "  " + t.name + " local " + t.localPosition.ToString("F3") + " euler " + t.localEulerAngles.ToString("F1") + " scale " + t.localScale.ToString("F3") + "\n"; }
  foreach (var r in head.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var f = r.GetComponent<UnityEngine.MeshFilter>(); info += "  " + r.name + " mats " + string.Join(",", System.Linq.Enumerable.Select(r.sharedMaterials, m => m == null ? "NULL" : m.name)) + " tris " + f.sharedMesh.triangles.Length / 3 + " bounds " + r.bounds.size.ToString("F2") + "\n"; }
  made.Add(head);
  head.transform.SetPositionAndRotation(seat, UnityEngine.Quaternion.Euler(6f, 180f, 0f));
  var jaw = head.transform.Find("Jaw"); var eyeL = head.transform.Find("EyeL"); var eyeR = head.transform.Find("EyeR");
  var south = -head.transform.forward * -1f;
  var stand = seat + V(0f, -1.36f, -8f);
  void Pair(string tag) {
    Shot(tag + "_stand", stand + V(0f, 1.5f, 0f), seat + V(0f, 2f, 0f), 50f);
    Shot(tag + "_near", seat + V(1.4f, 1.6f, -5.2f), seat + V(0f, 1.9f, 0f), 45f);
    Shot(tag + "_face", seat + V(0.4f, 1.3f, -3.2f), seat + V(0f, 1.2f, -0.8f), 45f);
  }
  Pair("shut");
  jaw.localRotation = UnityEngine.Quaternion.Euler(6.5f, 0f, 0f);
  var towards = stand + V(0f, 1.4f, 0f) + V(-3f, 0f, 0f);
  foreach (var e in new[] { eyeL, eyeR }) { var to = UnityEngine.Vector3.RotateTowards(head.transform.forward, towards - e.position, 15f * UnityEngine.Mathf.Deg2Rad, 0f); e.rotation = UnityEngine.Quaternion.LookRotation(to); info += e.name + " turned to " + to.ToString("F2") + "\n"; }
  Pair("open");
  Shot("open_side", seat + V(6f, 1.8f, -3.2f), seat + V(0f, 1.6f, -0.4f), 45f);
} finally {
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
