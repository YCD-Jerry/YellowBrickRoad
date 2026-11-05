if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Chapter 7's props in the chapter's own light, on their characters, high over the scene so nothing's in the way. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/u1/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity");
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
  var rt = new UnityEngine.RenderTexture(760, 760, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(760, 760, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 760, 760), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 at, UnityEngine.Quaternion rot) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, rot);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  foreach (var a in go.GetComponentsInChildren<UnityEngine.Animator>(true)) a.enabled = false;
  made.Add(go); return go; }
UnityEngine.Transform Bone(UnityEngine.GameObject who, params string[] names) {
  foreach (var n in names) foreach (var t in who.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == n || t.name.EndsWith(":" + n) || t.name.EndsWith("::" + n)) return t;
  return null; }
UnityEngine.Bounds Size(UnityEngine.GameObject go) { var b = new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero); foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) b.Encapsulate(r.bounds); return b; }
var dir = "Assets/_Project/Art/Environment/Ch7/";
var chars = "Assets/_Project/Art/Characters/";
var I = UnityEngine.Quaternion.identity;
var at0 = V(0f, 120f, 0f);
void Attach(string title, UnityEngine.GameObject who, UnityEngine.Transform bone, string prop, UnityEngine.Vector3 charPos, UnityEngine.Quaternion charRot) {
  var world = who.transform.TransformPoint(charPos);
  var rot = who.transform.rotation * charRot;
  var p = Put(dir + prop + ".fbx", world, rot);
  if (p == null) return;
  if (bone == null) { info += title + ": NO BONE\n"; return; }
  var lp = bone.InverseTransformPoint(world); var lr = UnityEngine.Quaternion.Inverse(bone.rotation) * rot;
  var ls = bone.lossyScale;
  info += title + " bone=" + bone.name + " localPos " + lp.ToString("F4") + " localEuler " + lr.eulerAngles.ToString("F2") + " boneScale " + ls.ToString("F3") + "\n"; }
try {
  info += "scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "\n";
  // Which way the old props run, so the new ones can take their places: the far side of the bounds from the origin.
  foreach (var (a, b) in new[] { ("Assets/_Project/Art/Props/SM_TinAxe.fbx", dir + "SM_GiftAxe.fbx"), ("Assets/_Project/Art/Props/SM_OilCan.fbx", dir + "SM_GiftOilCan.fbx") }) {
    var ga = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(a); var gb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(b);
    if (ga == null || gb == null) { info += "no " + a + " or " + b + "\n"; continue; }
    var ma = ga.GetComponentInChildren<UnityEngine.MeshFilter>(); var mb = gb.GetComponentInChildren<UnityEngine.MeshFilter>();
    info += a + " root " + ga.transform.localEulerAngles.ToString("F1") + " child " + ma.transform.localEulerAngles.ToString("F1") + " scale " + ma.transform.lossyScale.ToString("F3") + " bounds c " + ma.sharedMesh.bounds.center.ToString("F3") + " s " + ma.sharedMesh.bounds.size.ToString("F3") + "\n";
    info += b + " root " + gb.transform.localEulerAngles.ToString("F1") + " child " + mb.transform.localEulerAngles.ToString("F1") + " scale " + mb.transform.lossyScale.ToString("F3") + " bounds c " + mb.sharedMesh.bounds.center.ToString("F3") + " s " + mb.sharedMesh.bounds.size.ToString("F3") + "\n";
  }
  // Each by itself.
  var names = new[] { "SM_GoldenCap", "SM_WitchUmbrella", "SM_SilverWhistle", "SM_WinkieSpear", "SM_GiftAxe", "SM_GiftOilCan", "SM_GiftStick", "SM_GiftCollarLion", "SM_GiftCollarToto", "SM_GiftBracelet", "SM_MonkeyKingChain", "SM_MonkeyKingRuff", "SM_LionCage", "SM_LionCageDoor", "SM_LionCageLock", "SM_CastleWell" };
  foreach (var n in names) {
    var go = Put(dir + n + ".fbx", at0, I);
    if (go == null) continue;
    var b = Size(go);
    var d = b.size.magnitude * 1.35f;
    info += n + " size " + b.size.ToString("F3") + " centre-origin " + (b.center - at0).ToString("F3") + "\n";
    Shot(n + "_a", b.center + new UnityEngine.Vector3(0.62f, 0.5f, 1f).normalized * d, b.center);
    Shot(n + "_b", b.center + new UnityEngine.Vector3(-1f, 0.25f, 0.35f).normalized * d, b.center);
    made.Remove(go); UnityEngine.Object.DestroyImmediate(go);
  }
  // On their characters. Kit (x, y, z) is Unity (-x, z, -y).
  var at1 = V(0f, 120f, 0f);
  var dorothy = Put(chars + "Dorothy/SK_DorothyOz.fbx", at1, I);
  if (dorothy != null) {
    Attach("cap", dorothy, Bone(dorothy, "Head", "mixamorig:Head"), "SM_GoldenCap", V(-0.003f, 1.335f, -0.03f), UnityEngine.Quaternion.Euler(-20f, 0f, 0f));
    Attach("bracelet", dorothy, Bone(dorothy, "LeftHand", "mixamorig:LeftHand"), "SM_GiftBracelet", V(-0.27f, 0.738f, -0.01f), UnityEngine.Quaternion.Euler(0f, 0f, -29f));
    Attach("whistle(for the witch's neck, here to scale)", dorothy, Bone(dorothy, "Head", "mixamorig:Head"), "SM_SilverWhistle", V(0.34f, 1.1f, 0f), I);
    Shot("on_cap_front", at1 + V(0.5f, 1.45f, 1.1f), at1 + V(0f, 1.28f, 0f));
    Shot("on_cap_behind", at1 + V(-0.5f, 1.65f, -1.2f), at1 + V(0f, 1.28f, 0f));
    Shot("on_bracelet", at1 + V(-0.75f, 0.85f, 0.6f), at1 + V(-0.27f, 0.74f, 0f), 30f);
    Shot("on_dorothy_full", at1 + V(1.2f, 1.2f, 3.2f), at1 + V(0f, 0.8f, 0f), 34f);
  }
  foreach (var g in made.ToArray()) if (g != camGo) { made.Remove(g); UnityEngine.Object.DestroyImmediate(g); }
  var lion = Put(chars + "CowardlyLion/SK_CowardlyLion.fbx", at1, I);
  if (lion != null) {
    Attach("lion collar", lion, Bone(lion, "Head_1"), "SM_GiftCollarLion", V(-0.005f, 1.07f, 0.17f), I);
    Shot("on_lion_front", at1 + V(1f, 1.2f, 3f), at1 + V(0f, 0.95f, 0.3f));
    Shot("on_lion_side", at1 + V(3f, 1.4f, 0.2f), at1 + V(0f, 0.95f, 0.2f));
    Shot("on_lion_behind", at1 + V(1.8f, 2f, -2.4f), at1 + V(0f, 0.95f, 0.2f));
  }
  foreach (var g in made.ToArray()) if (g != camGo) { made.Remove(g); UnityEngine.Object.DestroyImmediate(g); }
  var toto = Put(chars + "Toto/SK_Toto.fbx", at1, I);
  if (toto != null) {
    Attach("toto collar", toto, Bone(toto, "Neck", "neck", "Neck_0", "Head_0", "Spine_2"), "SM_GiftCollarToto", V(0f, 0.257f, 0.131f), I);
    string bonesOut = ""; foreach (var t in toto.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.ToLower().Contains("neck") || t.name.ToLower().Contains("head")) bonesOut += t.name + " "; info += "toto bones: " + bonesOut + "\n";
    Shot("on_toto_front", at1 + V(0.3f, 0.45f, 1.1f), at1 + V(0f, 0.27f, 0.12f), 30f);
    Shot("on_toto_side", at1 + V(1.1f, 0.42f, 0.1f), at1 + V(0f, 0.27f, 0.1f), 30f);
  }
  foreach (var g in made.ToArray()) if (g != camGo) { made.Remove(g); UnityEngine.Object.DestroyImmediate(g); }
  var scare = Put(chars + "Scarecrow/SK_Scarecrow.fbx", at1, I);
  if (scare != null) {
    Attach("stick (his right hand)", scare, Bone(scare, "RightHand", "mixamorig:RightHand"), "SM_GiftStick", V(0.46f, 0f, 0f), I);
    Shot("on_stick", at1 + V(0.8f, 1.1f, 3f), at1 + V(0.15f, 0.85f, 0f));
  }
  foreach (var g in made.ToArray()) if (g != camGo) { made.Remove(g); UnityEngine.Object.DestroyImmediate(g); }
  // The gold-handled axe in the Tin Woodman's fist, in OzProps4's grip: the grip is the hand bone turned 180 about z, the model at (0, 0.22, 0) in it, its +y on the grip's -y and its +x on the grip's +z.
  var tin = Put(chars + "TinWoodman/SK_TinWoodman.fbx", at1, I);
  if (tin != null) {
    var hand = Bone(tin, "RightHand", "mixamorig:RightHand");
    if (hand == null) info += "tin: no hand\n";
    else {
      var grip = hand.rotation * UnityEngine.Quaternion.Euler(0f, 0f, 180f);
      var axeRot = grip * UnityEngine.Quaternion.LookRotation(V(1f, 0f, 0f), V(0f, -1f, 0f));
      var s = hand.lossyScale.x;
      var axe = Put(dir + "SM_GiftAxe.fbx", hand.position + grip * V(0f, 0.22f * s, 0f), axeRot);
      if (axe != null) { info += "tin hand scale " + s + " blade way " + (axeRot * V(1f, 0f, 0f)).ToString("F2") + " char forward " + tin.transform.forward.ToString("F2") + "\n"; }
      Shot("on_axe", at1 + V(1.4f, 1.3f, 2.6f), at1 + V(0.3f, 0.95f, 0f));
    }
  }
  foreach (var g in made.ToArray()) if (g != camGo) { made.Remove(g); UnityEngine.Object.DestroyImmediate(g); }
  // The cage, shut, with its door and lock in their places, and open. Kit door (-0.72, -1.6, 0.25): Unity (0.72, 0.25, 1.6); lock (0.74, -1.675, 1.24): Unity (-0.74, 1.24, 1.675).
  var cage = Put(dir + "SM_LionCage.fbx", at1, I);
  if (cage != null) {
    var door = Put(dir + "SM_LionCageDoor.fbx", at1 + V(0.72f, 0.25f, 1.6f), I);
    var lockGo = Put(dir + "SM_LionCageLock.fbx", at1 + V(-0.74f, 1.24f, 1.675f), I);
    Shot("cage_shut", at1 + V(2.6f, 2.2f, 5.6f), at1 + V(0f, 1.3f, 0f), 45f);
    Shot("cage_lock", at1 + V(-1.3f, 1.5f, 2.7f), at1 + V(-0.6f, 1.2f, 1.6f), 34f);
    if (door != null) door.transform.rotation = UnityEngine.Quaternion.Euler(0f, 70f, 0f);
    if (lockGo != null) lockGo.SetActive(false);
    Shot("cage_open", at1 + V(2.6f, 2.2f, 5.6f), at1 + V(0f, 1.3f, 0f), 45f);
  }
} finally {
  foreach (var g in made) if (g != null) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
