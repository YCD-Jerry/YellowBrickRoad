if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-195 (建模): the castle 30 m longer (SM_CastleWalls_v2 + SM_CastleYardWest) and the maze's pieces in Chapter 7's scene, for
// looks only. Everything made here is HideAndDontSave and destroyed; the stand-ins (the sliced castle, the copied paving and the
// graybox maze) are only not rendered for the shots (forceRenderingOff, not saved). Nothing saved, no Play.
var root = "D:/GameDev/_wip/maze/unity/";
System.IO.Directory.CreateDirectory(root);
const string k_Dir = "Assets/_Project/Art/Environment/Ch7/Castle/";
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
UnityEngine.GameObject Put(string model, UnityEngine.Vector3 at, UnityEngine.Quaternion rot, UnityEngine.Vector3 scale) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(k_Dir + model + ".fbx");
  if (asset == null) { info += "NO " + model + "\n"; return null; }
  var g = UnityEngine.Object.Instantiate(asset, at, rot);
  g.transform.localScale = scale;
  foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(g);
  return g; }
void Hide(UnityEngine.GameObject g) { foreach (var r in g.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); } }
try {
  var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
  UnityEngine.Transform walls = null, yard = null, maze = null;
  foreach (var t in all) {
    if (t.name == "SM_CastleWalls") { info += "SM_CastleWalls at " + t.position.ToString("F2") + " scale " + t.lossyScale.ToString("F3") + " parent " + (t.parent ? t.parent.name : "-") + "\n"; if (walls == null) walls = t; Hide(t.gameObject); }
    if (t.name == "SM_CastleWallsWest") Hide(t.gameObject);
    if (t.name == "SM_CastleYard" && yard == null) { yard = t; info += "SM_CastleYard at " + t.position.ToString("F2") + "\n"; }
    if (t.name == "PavingWest") Hide(t.gameObject);
    if (t.name == "Maze" && t.Find("WitchDais") != null) maze = t;
  }
  if (walls == null || yard == null || maze == null) return info + "missing walls/yard/maze";
  Put("SM_CastleWalls_v2", walls.position, walls.rotation, walls.lossyScale);
  Put("SM_CastleYardWest", yard.position, yard.rotation, yard.lossyScale);
  var dais = maze.Find("WitchDais");
  var barrel = maze.Find("RainBarrel");
  // The stand-ins have their pivots at their middles: the floor is the dais stand-in's foot (Ch7BuilderMaze: 0.048, PavingWalk).
  float floor = dais.GetComponentInChildren<UnityEngine.Renderer>(true).bounds.min.y;
  int walls2 = 0, posts = 0;
  var boxes = new System.Collections.Generic.List<UnityEngine.Bounds>();
  foreach (UnityEngine.Transform c in maze) {
    var at = new UnityEngine.Vector3(c.position.x, floor, c.position.z);
    if (c.name == "MazeWall") { boxes.Add(Put(walls2 % 2 == 0 ? "SM_MazeWall_2m" : "SM_MazeWall_2m_B", at, c.rotation, UnityEngine.Vector3.one).GetComponentInChildren<UnityEngine.Renderer>().bounds); Hide(c.gameObject); walls2++; }
    else if (c.name == "MazePost") { boxes.Add(Put("SM_MazeWall_Post", at, c.rotation, UnityEngine.Vector3.one).GetComponentInChildren<UnityEngine.Renderer>().bounds); Hide(c.gameObject); posts++; }
    else if (c.name == "WitchDais") { Put("SM_WitchDais", at, c.rotation, UnityEngine.Vector3.one); Hide(c.gameObject); }
    else if (c.name == "RainBarrel") { Put("SM_RainBarrel", at, c.rotation, UnityEngine.Vector3.one); Hide(c.gameObject); }
  }
  var d = new UnityEngine.Vector3(dais.position.x, floor, dais.position.z);
  var b = new UnityEngine.Vector3(barrel.position.x, floor, barrel.position.z);
  info += "walls " + walls2 + " posts " + posts + " dais " + d.ToString("F2") + " barrel " + b.ToString("F2") + " floor " + floor.ToString("F3") + "\n";
  var up = UnityEngine.Vector3.up;
  Shot("u_above", new UnityEngine.Vector3(-212f, 26f, -38f), new UnityEngine.Vector3(-236f, 0f, 0f), 50f);
  Shot("u_castle_far", new UnityEngine.Vector3(-160f, 30f, -90f), new UnityEngine.Vector3(-222f, 2f, 0f), 45f);
  Shot("u_west_out", new UnityEngine.Vector3(-282f, 4f, -18f), new UnityEngine.Vector3(-250f, 4f, 0f), 45f);
  Shot("u_yard_west", new UnityEngine.Vector3(-200f, 1.7f, -2f), new UnityEngine.Vector3(-236f, 1.5f, 0f), 50f);
  Shot("u_entrance", new UnityEngine.Vector3(-219.5f, 1.6f, 1f), new UnityEngine.Vector3(-230f, 1.3f, 1f), 55f);
  // Where the maze's walls and posts stand (x, z): a camera inside one, or one whose line to what it looks at crosses one, is turned
  // round the target until it is clear (edit mode has no colliders to test against).
  bool Clear(UnityEngine.Vector3 eye, UnityEngine.Vector3 target) {
    foreach (var bb in boxes) {
      var e = bb; e.Expand(new UnityEngine.Vector3(0.12f, 0f, 0.12f));
      if (eye.y > e.max.y + 0.2f) continue;
      for (int k = 0; k <= 40; k++) {
        var p = UnityEngine.Vector3.Lerp(eye, target, k / 40f);
        if (p.x > e.min.x && p.x < e.max.x && p.z > e.min.z && p.z < e.max.z && p.y < e.max.y) return false;
      }
    }
    return true; }
  void Around(string name, UnityEngine.Vector3 target, float dist, float high, float ang0, float fov) {
    for (int k = 0; k < 24; k++) {
      foreach (var dd in new[] { dist, dist * 0.8f, dist * 0.65f }) {
        var dir = UnityEngine.Quaternion.Euler(0f, ang0 + k * 15f, 0f) * UnityEngine.Vector3.forward;
        var eye = new UnityEngine.Vector3(target.x, floor, target.z) + dir * dd + up * high;
        if (Clear(eye, target)) { info += name + " from " + (ang0 + k * 15f) + " deg at " + dd.ToString("F2") + "\n"; Shot(name, eye, target, fov); return; }
      }
    }
    info += name + ": no clear view\n"; }
  Around("u_dais", d + up * 0.25f, 2.2f, 1.6f, 135f, 60f);
  Around("u_dais_low", d + up * 0.3f, 2.3f, 0.9f, 45f, 60f);
  Shot("u_dais_high", d + new UnityEngine.Vector3(2.2f, 7.5f, -2.2f), d, 40f);
  Around("u_barrel", b + up * 0.65f, 1.6f, 1.5f, 90f, 55f);
  Around("u_barrel_close", b + up * 0.95f, 1.0f, 1.6f, 90f, 55f);
  Shot("u_barrel_high", b + new UnityEngine.Vector3(0.6f, 4.5f, -0.4f), b + up * 0.6f, 40f);
  Around("u_corridor", new UnityEngine.Vector3(-226f, floor + 1.2f, 1f), 3.5f, 1.6f, 90f, 55f);
} finally {
  foreach (var r in hidden) if (r) r.forceRenderingOff = false;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
