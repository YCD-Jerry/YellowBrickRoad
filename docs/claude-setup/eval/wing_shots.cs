if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// The Winged Monkey with its wing bones, posed by WingBeat at fixed times (fold, glide, the beat in four), and the King at 1.5 m with his chain and ruff on Spine2, in Chapter 7's light, high over the scene. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/wing/u1/";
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
cam.nearClipPlane = 0.02f; cam.farClipPlane = 800f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 40f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(640, 640, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(640, 640, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 640), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 at, UnityEngine.Quaternion rot) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, rot);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go); return go; }
var skinMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Project/Art/Graybox/Materials/M_WingedMonkey.mat");
try {
  var at = V(0f, 150f, 0f);
  var monkey = Put("Assets/_Project/Art/Characters/WingedMonkey/SK_WingedMonkey.fbx", at, UnityEngine.Quaternion.identity);
  if (monkey == null) return info;
  var animator = monkey.GetComponent<UnityEngine.Animator>();
  info += "avatar " + (animator && animator.avatar ? animator.avatar.name + " human " + animator.avatar.isHuman + " valid " + animator.avatar.isValid : "none") + "\n";
  foreach (var r in monkey.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) { r.forceMatrixRecalculationPerRender = true; if (skinMat) r.sharedMaterial = skinMat; info += "skin bones " + r.bones.Length + "\n"; }
  var wings = monkey.AddComponent<YBR.Gameplay.WingBeat>();
  wings.enabled = false;
  info += "prepared " + wings.Prepare() + "\n";
  void Pose(string tag, YBR.Gameplay.WingBeat.Angles a) {
    wings.Apply(a);
    Shot(tag + "_back", at + V(1.0f, 1.3f, -3.4f), at + V(0f, 0.8f, 0f));
    Shot(tag + "_front", at + V(-1.2f, 1.1f, 3.4f), at + V(0f, 0.8f, 0f));
  }
  Pose("fold", YBR.Gameplay.WingBeat.Fold(0f));
  Pose("glide", YBR.Gameplay.WingBeat.Glide(0f));
  float period = 2f * UnityEngine.Mathf.PI / YBR.Gameplay.WingBeat.Beat;
  foreach (var f in new[] { 0f, 0.25f, 0.5f, 0.75f }) Pose("flap" + (int)(f * 100), YBR.Gameplay.WingBeat.Flap(f * period));
  // A tip's height through one beat at twelve fixed times: it should rise and fall once, smoothly.
  var tip = monkey.transform.Find("Armature") ? null : (UnityEngine.Transform)null;
  foreach (var t in monkey.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "WingL3") tip = t;
  if (tip) { var line = "tip (WingL3 head) y over one beat:"; for (int i = 0; i < 12; i++) { wings.Apply(YBR.Gameplay.WingBeat.Flap(i * period / 12f)); line += " " + (tip.position.y - at.y).ToString("F2"); } info += line + "\n"; }
  UnityEngine.Object.DestroyImmediate(monkey); made.Remove(monkey);

  // The King: 1.25 times, his chain and ruff on Spine2 where KING_NECK is (ch7_treasure.py).
  var king = Put("Assets/_Project/Art/Characters/WingedMonkey/SK_WingedMonkey.fbx", at, UnityEngine.Quaternion.identity);
  king.transform.localScale = UnityEngine.Vector3.one * 1.25f;
  foreach (var r in king.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) { r.forceMatrixRecalculationPerRender = true; if (skinMat) r.sharedMaterial = skinMat; }
  var kw = king.AddComponent<YBR.Gameplay.WingBeat>(); kw.enabled = false; kw.Prepare(); kw.Apply(YBR.Gameplay.WingBeat.Fold(0f));
  UnityEngine.Transform spine2 = null;
  foreach (var t in king.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.EndsWith("Spine2")) spine2 = t;
  var neck = at + V(-0.003f, 1.14f, 0.09f);
  foreach (var n in new[] { "SM_MonkeyKingChain", "SM_MonkeyKingRuff" }) {
    var p = Put("Assets/_Project/Art/Environment/Ch7/" + n + ".fbx", neck, UnityEngine.Quaternion.identity);
    if (p == null) continue;
    if (spine2) {
      var lp = spine2.InverseTransformPoint(neck); var lr = UnityEngine.Quaternion.Inverse(spine2.rotation) * UnityEngine.Quaternion.identity;
      info += n + " on Spine2: localPosition " + lp.ToString("F4") + " localEuler " + lr.eulerAngles.ToString("F2") + " Spine2 lossyScale " + spine2.lossyScale.ToString("F4") + "\n";
    }
    var b = new UnityEngine.Bounds(neck, UnityEngine.Vector3.zero); foreach (var r in p.GetComponentsInChildren<UnityEngine.Renderer>()) b.Encapsulate(r.bounds);
    info += n + " bounds " + b.size.ToString("F3") + " centre over the feet " + (b.center - at).ToString("F3") + "\n";
  }
  info += "King's neck point over his feet (Unity, the model facing +z) " + (neck - at).ToString("F3") + "\n";
  Shot("king_front", at + V(-0.6f, 1.25f, 2.2f), at + V(0f, 1.05f, 0f), 40f);
  Shot("king_side", at + V(2.3f, 1.2f, 0.4f), at + V(0f, 1.05f, 0f), 40f);
} finally {
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
