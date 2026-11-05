if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Chapter 7's castle, yard and kitchen models where the graybox has its boxes, in the scene's own light, the boxes' renderers hidden for the moment. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/castle/u1/";
System.IO.Directory.CreateDirectory(root);
var info = "";
const string scenePath = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != scenePath)
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.GameObject>();
var camGo = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
// The castle's frame: east e, north n, up u; Unity (e - 205, u, n).
UnityEngine.Vector3 C(float e, float n, float u = 0f) => new UnityEngine.Vector3(e - 205f, u, n);
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1100, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1100, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1100, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string file, UnityEngine.Vector3 at) {
  var path = "Assets/_Project/Art/Environment/Ch7/Castle/" + file + ".fbx";
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, UnityEngine.Quaternion.identity);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go);
  var b = new UnityEngine.Bounds(at, UnityEngine.Vector3.zero); int tris = 0; var mats = new System.Collections.Generic.HashSet<string>();
  foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { b.Encapsulate(r.bounds); foreach (var m in r.sharedMaterials) mats.Add(m ? m.name : "NULL");
    var mesh = r.GetComponent<UnityEngine.MeshFilter>()?.sharedMesh; if (mesh) { tris += mesh.triangles.Length / 3; info += "  " + r.name + " local " + r.transform.localPosition.ToString("F3") + " colors " + (mesh.colors32.Length > 0) + "\n"; } }
  info += file + " size " + b.size.ToString("F2") + " min " + (b.min - at).ToString("F2") + " tris " + tris + " mats " + string.Join(",", mats) + "\n";
  return go; }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  UnityEngine.Transform castle = null;
  foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name == "WitchCastle" && t.gameObject.scene == scene) castle = t;
  if (castle == null) return "no WitchCastle in the scene " + scene.path;
  var boxes = new System.Collections.Generic.HashSet<string> { "YardFloor", "WallNorth", "WallSouth", "WallWest", "WallEastN", "WallEastS", "Gate", "GateTop", "Tower",
    "KitchenWest", "KitchenEast", "KitchenSouthW", "KitchenSouthE", "KitchenLintel", "KitchenRoof", "Stove", "Pot", "Kettle", "OnPot", "OnKettle", "Ash", "Hearth", "Fire",
    "Table", "BreadForLion", "LoafToKeep", "Cupboard", "Broom", "Bedroll", "PailAtDoor", "PailWater", "Pillar" };
  foreach (var r in castle.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled && boxes.Contains(r.name)) { r.enabled = false; hidden.Add(r); }
  info += "hid " + hidden.Count + " graybox renderers\n";
  var origin = C(0f, 0f);
  foreach (var f in new[] { "SM_CastleWalls", "SM_CastleYard", "SM_CastleKitchen" }) if (Put(f, origin) == null) return info;
  // The kitchen's things where the graybox has them (ch7_kitchen.py PLACES).
  Put("SM_KitchenCupboard", C(-6.5f, 7f)); Put("SM_KitchenTable", C(0f, 10.6f)); Put("SM_KitchenPot", C(4.7f, 12.6f, 0.91f)); Put("SM_KitchenKettle", C(5.4f, 12.6f, 0.91f));
  Put("SM_Broom", C(6f, 5.6f)); Put("SM_HearthLogs", C(-5.6f, 12.45f)); Put("SM_FirewoodBasket", C(-3.9f, 12.6f)); Put("SM_Pail", C(1.8f, 4.3f));
  Put("SM_WaterButt", C(-4.6f, 5.9f)); Put("SM_StrawPallet", C(4.6f, 8.8f)); Put("SM_Loaf", C(-0.5f, 10.6f, 0.8f)); Put("SM_Loaf", C(0.6f, 10.9f, 0.8f));
  // The three ash piles each at its own origin: put on three of the graybox's FloorAsh spots.
  var ashes = Put("SM_AshPiles", C(0f, 0f));
  if (ashes) foreach (var (n, x, z) in new[] { ("AshA", -205.2f, 7f), ("AshB", -203.6f, 8.8f), ("AshC", -208.6f, 6.4f) }) { var t = ashes.transform.Find(n); if (t) t.position = new UnityEngine.Vector3(x, 0f, z); else info += "no " + n + "\n"; }
  // The kitchen door stands open (Unity y -85), as she comes and goes.
  UnityEngine.Transform door = null;
  foreach (var g in made) if (g && g.transform.Find("KitchenDoor")) door = g.transform.Find("KitchenDoor");
  if (door) door.localRotation = UnityEngine.Quaternion.Euler(0f, -85f, 0f); else info += "no KitchenDoor\n";
  Shot("yard", C(10f, -6f, 1.7f), C(-6f, 6f, 3f), 55f);
  Shot("yard_west", C(-12f, -10f, 1.7f), C(8f, 8f, 4f), 55f);
  Shot("gate_in", C(6f, 2f, 1.7f), C(15f, 0f, 3f), 50f);
  Shot("wide", C(22f, -24f, 15f), C(-2f, 2f, 2f), 45f);
  Shot("kitchen_out", C(3f, -6f, 1.7f), C(0f, 8f, 2.4f), 45f);
  Shot("kitchen_in", C(5.8f, 5.6f, 1.6f), C(-4f, 12.5f, 1f), 55f);
  Shot("hearth", C(-3.2f, 9.2f, 1.5f), C(-5.6f, 13f, 0.9f), 50f);
  Shot("stove", C(2.6f, 9f, 1.5f), C(5f, 12.6f, 0.8f), 50f);
  Shot("door_in", C(0f, 12.5f, 1.6f), C(0f, 4.8f, 1.3f), 50f);
  Shot("woodpile", C(12f, 4f, 1.7f), C(8.9f, 8.6f, 0.8f), 50f);
  Shot("tower", C(9f, 7f, 1.6f), C(15.5f, 14.5f, 9f), 55f);
  // Pot and kettle clean: their grime hidden.
  foreach (var g in made) if (g) foreach (var n in new[] { "PotGrime", "KettleGrime" }) { var t = g.transform.Find(n); if (t) t.gameObject.SetActive(false); }
  Shot("stove_clean", C(2.6f, 9f, 1.5f), C(5f, 12.6f, 0.8f), 50f);
} finally {
  foreach (var r in hidden) if (r) r.enabled = true;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
