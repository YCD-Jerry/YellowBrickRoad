if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-197: SM_SilverShoe in Chapter 7's castle where the Witch melts, standing and lying on its side, close and from
// a girl's eye height. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/silver_shoe/unity/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.GameObject>();
var camGo = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.01f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(900, 900, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(900, 900, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 900), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
try {
  UnityEngine.Transform witch = null;
  foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    if (t.name == "Witch" && t.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true) != null) witch = t;
  if (witch == null) return "no Witch in the scene";
  // She has melted by then: her renderers off for the shots (not serialized, nothing dirtied), the shoes in the open,
  // 2 m from where she stood towards the middle of the yard; cameras whose view is blocked are moved round.
  var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
  foreach (var r in witch.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
  try {
    var spot = witch.position;                       // where she melts: the pick-up spot, on the ground by the paving
    var hit = UnityEngine.Physics.Raycast(spot + UnityEngine.Vector3.up * 1.5f, UnityEngine.Vector3.down, out var rh, 4f) ? rh.point : new UnityEngine.Vector3(spot.x, 0f, spot.z);
    info += "witch at " + witch.position.ToString("F2") + " shoes at " + hit.ToString("F3") + "\n";
    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_SilverShoe.fbx");
    if (asset == null) return "no SM_SilverShoe";
    var a = UnityEngine.Object.Instantiate(asset, hit + new UnityEngine.Vector3(0.12f, 0f, 0f), UnityEngine.Quaternion.Euler(0f, 30f, 0f));
    var b = UnityEngine.Object.Instantiate(asset, hit + new UnityEngine.Vector3(-0.15f, 0.0478f, 0.12f), UnityEngine.Quaternion.Euler(0f, -60f, 90f));
    foreach (var g in new[] { a, b }) { foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave; made.Add(g); }
    var c = hit + new UnityEngine.Vector3(0f, 0.04f, 0.04f);
    var bb = a.GetComponentInChildren<UnityEngine.Renderer>().bounds;
    info += "standing shoe bounds size " + bb.size.ToString("F4") + " min y " + (bb.min.y - hit.y).ToString("F4") + "\n";
    foreach (var (n, ang0, up, dist, fov) in new[] { ("close_q", -40f, 0.35f, 0.75f, 30f), ("close_side", -90f, 0.15f, 0.8f, 30f), ("close_front", -10f, 0.3f, 0.75f, 30f), ("close_back", -150f, 0.3f, 0.75f, 30f), ("eye", -30f, 1.25f, 1.6f, 40f), ("eye_far", -60f, 1.35f, 3.0f, 45f) })
    {
      var ang = ang0;
      for (int k = 0; k < 12; k++) {
        var dir0 = UnityEngine.Quaternion.Euler(0f, ang, 0f) * UnityEngine.Vector3.forward;
        var eye0 = c + dir0 * dist + UnityEngine.Vector3.up * up;
        if (!UnityEngine.Physics.Linecast(c + UnityEngine.Vector3.up * 0.1f, eye0)) break;
        ang += 30f;
      }
      var dir = UnityEngine.Quaternion.Euler(0f, ang, 0f) * UnityEngine.Vector3.forward;
      info += n + " from " + ang + " deg\n";
      Shot("u_" + n, c + dir * dist + UnityEngine.Vector3.up * up, c, fov);
    }
  } finally { foreach (var r in hidden) if (r) r.forceRenderingOff = false; }
} finally {
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
