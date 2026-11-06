if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// The silver shoes (建模) on the Witch's dais beside SM_WitchMelted, tried with a few smoothness levels and with or without a
// reflection probe at the dais, from three cameras. Look only: the materials and the probe are temporary copies, HideAndDontSave
// and destroyed; nothing is saved, no Play.
var root = "D:/GameDev/_wip/silver_shoe/try/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.Object>();
var camGo = new UnityEngine.GameObject("TryCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.02f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Keep(UnityEngine.GameObject g) { foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave; made.Add(g); return g; }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  UnityEngine.Transform witch = null;
  foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    if (t.name == "Witch" && t.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true) != null) witch = t;
  if (witch == null) return "no Witch";
  var castle = witch.parent;
  foreach (var r in witch.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
  var maze = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Maze>(UnityEngine.FindObjectsInactive.Include);
  if (maze == null || maze.Dais == null) return "no maze or dais";
  var ground = UnityEngine.Physics.Raycast(maze.Dais.position + UnityEngine.Vector3.up * 1.2f, UnityEngine.Vector3.down, out var hit, 4f) ? hit.point : maze.Dais.position;
  Keep(UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_WitchMelted.fbx"), ground, castle.rotation));
  var shoeAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_SilverShoe.fbx");
  var shoeRenderers = new System.Collections.Generic.List<UnityEngine.Renderer>();
  foreach (var (side, x, yaw) in new[] { (1f, 0.44f, 20f), (-1f, 0.64f, -15f) }) {
    var s = Keep(UnityEngine.Object.Instantiate(shoeAsset));
    s.transform.position = ground + castle.rotation * new UnityEngine.Vector3(x, 0.047f, side > 0f ? 0.1f : -0.14f);
    s.transform.rotation = castle.rotation * UnityEngine.Quaternion.Euler(0f, yaw, 90f * side);
    s.transform.localScale = new UnityEngine.Vector3(side, 1f, 1f);
    shoeRenderers.AddRange(s.GetComponentsInChildren<UnityEngine.Renderer>());
  }
  var baseMat = shoeRenderers[0].sharedMaterial;
  info += "material " + baseMat.name + " _Smoothness " + baseMat.GetFloat("_Smoothness") + " keyword " + baseMat.IsKeywordEnabled("_METALLICSPECGLOSSMAP") + "\n";
  // A probe at the dais, filled once from a cube render of the castle round it.
  var probeGo = Keep(new UnityEngine.GameObject("TryProbe"));
  probeGo.transform.position = ground + UnityEngine.Vector3.up * 1f;
  var probe = probeGo.AddComponent<UnityEngine.ReflectionProbe>();
  probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
  probe.size = new UnityEngine.Vector3(16f, 8f, 16f);
  probe.importance = 10;
  var cube = new UnityEngine.RenderTexture(256, 256, 16) { dimension = UnityEngine.Rendering.TextureDimension.Cube, useMipMap = true, autoGenerateMips = true, hideFlags = UnityEngine.HideFlags.HideAndDontSave };
  made.Add(cube);
  cam.transform.position = probeGo.transform.position; cam.transform.rotation = UnityEngine.Quaternion.identity;
  foreach (var r in shoeRenderers) r.forceRenderingOff = true;
  info += "cube " + cam.RenderToCubemap(cube) + "\n";
  foreach (var r in shoeRenderers) r.forceRenderingOff = false;
  probe.customBakedTexture = cube;
  var c = ground + castle.rotation * new UnityEngine.Vector3(0.54f, 0.06f, -0.02f);
  var f = castle.rotation * UnityEngine.Vector3.forward;
  var rgt = castle.rotation * UnityEngine.Vector3.right;
  foreach (var (label, k, useProbe) in new[] { ("a_s080", 1f, false), ("b_s064", 0.8f, false), ("c_s056", 0.7f, false), ("d_s080_probe", 1f, true), ("e_s064_probe", 0.8f, true), ("f_s056_probe", 0.7f, true) }) {
    var m = new UnityEngine.Material(baseMat) { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
    made.Add(m);
    m.SetFloat("_Smoothness", k);
    foreach (var r in shoeRenderers) r.sharedMaterial = m;
    probeGo.SetActive(useProbe);
    Shot(label + "_near", c + (rgt * 1f + f * 0.25f).normalized * 0.9f + UnityEngine.Vector3.up * 0.75f, c, 45f);
    Shot(label + "_low", c + (-f * 1f + rgt * 0.3f).normalized * 0.9f + UnityEngine.Vector3.up * 0.3f, c, 45f);
    Shot(label + "_player", c + (rgt * 1f - f * 0.6f).normalized * 2.4f + UnityEngine.Vector3.up * 1.6f, c, 45f);
  }
} finally {
  foreach (var r in hidden) if (r) r.forceRenderingOff = false;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
