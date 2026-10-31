if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var outDir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch3-rebuild-20261031"; System.IO.Directory.CreateDirectory(outDir);
var res = "";
UnityEngine.Texture2D Grab(UnityEngine.Camera cam, int w, int h) {
  var rt = new UnityEngine.RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGB24, false);
  tex.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); return tex; }
// Scarecrow, face on.
UnityEngine.Transform sc = null;
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
  if (t.parent != null && t.name.StartsWith("Scarecrow") && t.GetComponent<YBR.Gameplay.CompanionFollower>() != null) { sc = t; break; }
if (sc == null) foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None)) if (t.name == "Scarecrow") { sc = t; break; }
if (sc == null) res += "no scarecrow; ";
else {
  var anim = sc.GetComponentInChildren<UnityEngine.Animator>();
  UnityEngine.Transform head = anim != null && anim.isHuman ? anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head) : null;
  var hp = head != null ? head.position + UnityEngine.Vector3.up * 0.08f : sc.position + UnityEngine.Vector3.up * 1.6f;
  var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 30; cam.nearClipPlane = 0.05f;
  go.transform.position = hp + sc.forward * 1.3f; go.transform.LookAt(hp);
  System.IO.File.WriteAllBytes(outDir + "/scarecrow_face.png", Grab(cam, 1200, 900).EncodeToPNG());
  go.transform.position = hp + sc.forward * 3.2f + UnityEngine.Vector3.down * 0.5f; go.transform.LookAt(hp + UnityEngine.Vector3.down * 0.6f);
  System.IO.File.WriteAllBytes(outDir + "/scarecrow_body.png", Grab(cam, 1200, 900).EncodeToPNG());
  UnityEngine.Object.DestroyImmediate(go); res += "scarecrow " + sc.name + " head=" + (head != null) + "; ";
}
// Title card, as the game shows it (painting, lettering, Skip).
var hud = UnityEngine.Object.FindFirstObjectByType<YBR.UI.Hud>();
if (hud == null) res += "no hud";
else {
  var ty = typeof(YBR.UI.Hud); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  var group = (UnityEngine.CanvasGroup)ty.GetField("m_CardGroup", bf).GetValue(hud);
  ty.GetMethod("StripTitleCard", bf).Invoke(hud, null);
  var number = ty.GetField("m_CardNumber", bf).GetValue(hud); var name = ty.GetField("m_CardName", bf).GetValue(hud);
  number.GetType().GetMethod("Show", new[]{typeof(string),typeof(string)}).Invoke(number, new object[]{"ch_number_3","zh-Hans"});
  name.GetType().GetMethod("Show", new[]{typeof(string),typeof(string)}).Invoke(name, new object[]{(bool)name.GetType().GetMethod("Has").Invoke(name, new object[]{"ch_title_3"}) ? "ch_title_3" : "ch_name_3", "zh-Hans"});
  var painting = (UnityEngine.UI.RawImage)ty.GetField("m_CardPainting", bf).GetValue(hud); var paintings = (UnityEngine.Texture2D[])ty.GetField("m_CardPaintings", bf).GetValue(hud);
  if (painting != null && paintings != null && paintings.Length > 3 && paintings[3] != null) painting.texture = paintings[3];
  group.alpha = 1f; var fade = ty.GetField("m_Fade", bf).GetValue(hud) as UnityEngine.CanvasGroup; if (fade != null) fade.alpha = 0f;
  var canvas = group.GetComponentInParent<UnityEngine.Canvas>().rootCanvas; var mode = canvas.renderMode;
  var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
  cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.black;
  canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
  UnityEngine.Canvas.ForceUpdateCanvases();
  System.IO.File.WriteAllBytes(outDir + "/title_card.png", Grab(cam, 1600, 900).EncodeToPNG());
  canvas.renderMode = mode; canvas.worldCamera = null; UnityEngine.Object.DestroyImmediate(go);
  res += "card painting=" + (painting != null ? painting.texture?.name : "none");
}
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch3_TinWoodman.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return res;
