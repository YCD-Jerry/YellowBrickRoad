if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// SM_WitchDais v2 (建模) in the maze's middle in Chapter 7's scene, for looks only: a fresh copy of the model where the scene's dais
// stands (the scene's own is only not drawn: its renderer still has v1's slots), and a copy of the Witch on top to see her stand
// out. Everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/dais/unity/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.GameObject>();
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
var camGo = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.05f; cam.farClipPlane = 2000f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
void Own(UnityEngine.GameObject g) { foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave; made.Add(g); }
void Hide(UnityEngine.GameObject g) { foreach (var r in g.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); } }
try {
  UnityEngine.Transform dais = null, witch = null;
  foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) {
    if (t.name == "WitchDais" && t.parent != null && t.parent.name == "Maze") dais = t;
    if (t.name == "Witch" && t.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true) != null && witch == null) witch = t;
  }
  if (dais == null) return info + "no Maze/WitchDais";
  var rs = dais.GetComponentsInChildren<UnityEngine.Renderer>(true);
  float floor = 1e9f;
  foreach (var r in rs) floor = UnityEngine.Mathf.Min(floor, r.bounds.min.y);
  var at = new UnityEngine.Vector3(dais.position.x, floor, dais.position.z);
  info += "dais at " + at.ToString("F3") + " rot " + dais.rotation.eulerAngles.ToString("F1") + " scene renderers " + rs.Length + "\n";
  Hide(dais.gameObject);
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/Castle/SM_WitchDais.fbx");
  var g = UnityEngine.Object.Instantiate(asset, at, dais.rotation);
  Own(g);
  var b = g.GetComponentInChildren<UnityEngine.Renderer>().bounds;
  info += "new dais bounds " + b.min.ToString("F3") + " .. " + b.max.ToString("F3") + "\n";
  var up = UnityEngine.Vector3.up;
  var c = at + up * 0.3f;
  // Without her first, then with her standing in the middle.
  Shot("d_eye", at + new UnityEngine.Vector3(-3.6f, 1.6f, -2.4f), c, 55f);
  Shot("d_steps", at + new UnityEngine.Vector3(2.7f, 0.9f, -0.9f), at + new UnityEngine.Vector3(1.0f, 0.3f, 0f), 55f);
  Shot("d_high", at + new UnityEngine.Vector3(3.5f, 7.5f, -3.5f), at, 40f);
  Shot("d_low", at + new UnityEngine.Vector3(-1.8f, 0.45f, 2.2f), at + new UnityEngine.Vector3(-0.9f, 0.35f, 0.9f), 55f);
  if (witch != null) {
    var w = UnityEngine.Object.Instantiate(witch.gameObject, at + up * 0.6f, UnityEngine.Quaternion.Euler(0f, 200f, 0f));
    w.transform.localScale = witch.lossyScale;
    Own(w);
    foreach (var r in w.GetComponentsInChildren<UnityEngine.Renderer>(true)) { r.enabled = true; r.forceRenderingOff = false; }
    w.SetActive(true);
    foreach (var smr in w.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) smr.forceMatrixRecalculationPerRender = true;
    info += "witch " + witch.name + " scale " + witch.lossyScale.ToString("F3") + "\n";
    Shot("d_witch", at + new UnityEngine.Vector3(-3.0f, 1.7f, -3.4f), at + up * 1.1f, 50f);
    Shot("d_witch_far", at + new UnityEngine.Vector3(-6.5f, 3.2f, -7.0f), at + up * 0.8f, 45f);
  } else info += "no witch found\n";
} finally {
  foreach (var r in hidden) if (r) r.forceRenderingOff = false;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
