if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-175: the bare-head Dorothy (body M_DorothyKansas, hair M_DorothyHairCap) in Chapter 8's Kansas daylight, close round her head, then
// with the Golden Cap on its mount. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/dorothy_hat/unity/";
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
cam.nearClipPlane = 0.02f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(900, 900, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(900, 900, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 900), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
try {
  const string k_Dir = "Assets/_Project/Art/Characters/Dorothy/";
  var at = YBR.Narrative.Ch8Layout.K(-5f, -20f);
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(k_Dir + "SK_DorothyBareHead.fbx");
  if (asset == null) return "no SK_DorothyBareHead";
  var go = UnityEngine.Object.Instantiate(asset, at, UnityEngine.Quaternion.identity);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go);
  var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
  smr.sharedMaterials = new[] {
    UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Dir + "Materials/M_DorothyKansas.mat"),
    UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Dir + "Materials/M_DorothyHairCap.mat") };
  smr.updateWhenOffscreen = true;
  UnityEngine.Transform head = null;
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "mixamorig:Head") head = t;
  var h = at + new UnityEngine.Vector3(0f, 1.32f, 0f);
  foreach (var (n, ang, up) in new[] { ("front", 0f, 0.05f), ("q", 35f, 0.12f), ("side", 90f, 0.05f), ("side2", -90f, 0.05f), ("bq", 145f, 0.2f), ("back", 180f, 0.05f) })
  {
    var dir = UnityEngine.Quaternion.Euler(0f, ang, 0f) * UnityEngine.Vector3.forward;
    Shot("bare_" + n, h + dir * 0.9f + UnityEngine.Vector3.up * up, h, 30f);
  }
  Shot("bare_full", at + new UnityEngine.Vector3(0.6f, 1.1f, 3.2f), at + UnityEngine.Vector3.up * 0.8f, 40f);
  var neck = at + new UnityEngine.Vector3(0f, 1.11f, 0f);
  Shot("bare_collar", neck + new UnityEngine.Vector3(0f, 0.08f, 0.55f), neck, 30f);
  Shot("bare_collar_q", neck + UnityEngine.Quaternion.Euler(0f, 35f, 0f) * new UnityEngine.Vector3(0f, 0.08f, 0.55f), neck, 30f);
  // The cap on its mount, as Ch7Model puts it: the prefab at identity under the mount.
  var mount = new UnityEngine.GameObject("CapOnHead") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.transform;
  mount.SetParent(head, false);
  mount.position = at + new UnityEngine.Vector3(-0.0028f, 1.3489f, 0.0185f);
  mount.rotation = UnityEngine.Quaternion.Euler(-6f, 0f, 0f);
  mount.localScale = UnityEngine.Vector3.one * (0.64f / head.lossyScale.x);
  info += "mount local " + mount.localPosition.ToString("F4") + " " + mount.localEulerAngles.ToString("F2") + " " + mount.localScale.x.ToString("F3") + "\n";
  var capAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_GoldenCap.fbx");
  var cap = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(capAsset, mount);
  cap.transform.SetLocalPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
  foreach (var t in cap.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  var cb = new UnityEngine.Bounds(cap.transform.position, UnityEngine.Vector3.zero);
  foreach (var r in cap.GetComponentsInChildren<UnityEngine.Renderer>(true)) cb.Encapsulate(r.bounds);
  info += "cap on her head: centre " + (cb.center - at).ToString("F4") + " size " + cb.size.ToString("F3") + "\n";
  foreach (var (n, ang, up) in new[] { ("front", 0f, 0.05f), ("q", 35f, 0.15f), ("side", 90f, 0.05f), ("back", 180f, 0.1f) })
  {
    var dir = UnityEngine.Quaternion.Euler(0f, ang, 0f) * UnityEngine.Vector3.forward;
    Shot("cap_" + n, h + dir * 1.0f + UnityEngine.Vector3.up * (up + 0.05f), h + UnityEngine.Vector3.up * 0.05f, 30f);
  }
  Shot("cap_full", at + new UnityEngine.Vector3(0.6f, 1.1f, 3.2f), at + UnityEngine.Vector3.up * 0.85f, 40f);
} finally {
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
