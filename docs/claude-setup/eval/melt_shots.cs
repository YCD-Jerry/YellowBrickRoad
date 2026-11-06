if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// SM_WitchMelted (建模) in Chapter 7's castle where the Witch stands, as Ch7DirectorWitch leaves it: the heap where she was, the
// water sheet spread 1.7 m round it, the two silver shoes as Ch7Builder3 lays them. Look only: everything made here is
// HideAndDontSave and destroyed, her renderers only not drawn for the shots; nothing saved, no Play.
var root = "D:/GameDev/_wip/melt/unity/";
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
cam.nearClipPlane = 0.02f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Keep(UnityEngine.GameObject g) { foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave; made.Add(g); return g; }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  UnityEngine.Transform witch = null, castle = null, puddle = null;
  foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) {
    if (t.name == "Witch" && t.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true) != null) witch = t;
    if (t.name == "Puddle") puddle = t;
  }
  if (witch == null) return "no Witch";
  castle = witch.parent;
  foreach (var r in witch.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
  // Where she melts: the top of her dais, as Ch7DirectorWitch finds it (OnGround from 1.2 m above the dais).
  var maze = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Maze>(UnityEngine.FindObjectsInactive.Include);
  if (maze == null || maze.Dais == null) return "no maze or dais";
  var spot = maze.Dais.position;
  var ground = UnityEngine.Physics.Raycast(spot + UnityEngine.Vector3.up * 1.2f, UnityEngine.Vector3.down, out var hit, 4f) ? hit.point : new UnityEngine.Vector3(spot.x, 0f, spot.z);
  info += "dais at " + spot.ToString("F2") + " ground " + ground.ToString("F3") + " hit " + (hit.collider ? hit.collider.name : "none") + " castle rot " + castle.rotation.eulerAngles.ToString("F1") + "\n";
  var heap = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_WitchMelted.fbx");
  Keep(UnityEngine.Object.Instantiate(heap, ground, castle.rotation));
  UnityEngine.GameObject p = null;
  if (puddle != null) {
    p = Keep(UnityEngine.Object.Instantiate(puddle.gameObject, ground + UnityEngine.Vector3.up * 0.005f, puddle.rotation));
    p.transform.localScale = new UnityEngine.Vector3(1.7f, 0.005f, 1.7f);
    p.SetActive(false);
  }
  var shoe = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_SilverShoe.fbx");
  foreach (var (side, x, yaw) in new[] { (1f, 0.44f, 20f), (-1f, 0.64f, -15f) }) {
    var s = Keep(UnityEngine.Object.Instantiate(shoe));
    s.transform.position = ground + castle.rotation * new UnityEngine.Vector3(x, 0.047f, side > 0f ? 0.1f : -0.14f);
    s.transform.rotation = castle.rotation * UnityEngine.Quaternion.Euler(0f, yaw, 90f * side);
    s.transform.localScale = new UnityEngine.Vector3(side, 1f, 1f);
  }
  var c = ground + UnityEngine.Vector3.up * 0.08f;
  var f = castle.rotation * UnityEngine.Vector3.forward;
  var rgt = castle.rotation * UnityEngine.Vector3.right;
  foreach (var (n, dir, up, dist, fov) in new[] { ("m_eye", -f - rgt * 0.4f, 1.45f, 2.3f, 45f), ("m_eye_side", rgt * 1f - f * 0.3f, 1.45f, 2.3f, 45f), ("m_close", -f + rgt * 0.6f, 0.75f, 1.1f, 45f),
                                                  ("m_back", f + rgt * 0.2f, 1.2f, 1.8f, 45f), ("m_top", -f * 0.15f, 2.6f, 0.3f, 40f), ("m_low", -rgt + f * 0.2f, 0.25f, 1.3f, 45f) }) {
    var d = new UnityEngine.Vector3(dir.x, 0f, dir.z).normalized;
    Shot(n, c + d * dist + UnityEngine.Vector3.up * up, c, fov);
  }
  // Seen from where the player comes in, high, as the maze camera looks down; and once with Chapter 7's water sheet over it.
  Shot("m_high", c + (rgt * 1f).normalized * 1.6f + UnityEngine.Vector3.up * 3.2f, c, 45f);
  if (p != null) {
    p.SetActive(true);
    var d = (-f - rgt * 0.4f).normalized;
    Shot("p_eye_with_puddle", c + d * 2.3f + UnityEngine.Vector3.up * 1.45f, c, 45f);
  }
} finally {
  foreach (var r in hidden) if (r) r.forceRenderingOff = false;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
