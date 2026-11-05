if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// The modelling list's items 6 to 9 where the chapter will use them, in its own light, with the graybox stand-ins hidden for the moment. Look only: everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/ch7props/u2/";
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
cam.nearClipPlane = 0.05f; cam.farClipPlane = 1200f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov = 45f) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(900, 600, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(900, 600, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 600), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
UnityEngine.GameObject Put(string path, UnityEngine.Vector3 at, UnityEngine.Quaternion rot) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (asset == null) { info += "MISSING " + path + "\n"; return null; }
  var go = UnityEngine.Object.Instantiate(asset, at, rot);
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(go);
  var mats = new System.Collections.Generic.HashSet<string>(); var b = new UnityEngine.Bounds(at, UnityEngine.Vector3.zero); int tris = 0;
  foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { b.Encapsulate(r.bounds); foreach (var m in r.sharedMaterials) mats.Add(m == null ? "NULL" : m.name); var f = r.GetComponent<UnityEngine.MeshFilter>(); if (f && f.sharedMesh) tris += f.sharedMesh.triangles.Length / 3; }
  info += System.IO.Path.GetFileNameWithoutExtension(path) + " size " + b.size.ToString("F2") + " tris " + tris + " mats " + string.Join(",", mats) + "\n";
  return go; }
float G(float x, float z) {
  UnityEngine.Physics.SyncTransforms();
  return UnityEngine.Physics.Raycast(V(x, 300f, z), UnityEngine.Vector3.down, out var hit, 600f) ? hit.point.y : 0f; }
var dir = "Assets/_Project/Art/Environment/Ch7/";
var I = UnityEngine.Quaternion.identity;
var rock = V(-76.5f, 0f, -10.5f); var tree = V(-74f, 0f, 14f);
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  info += "scene " + scene.name + " ground at rock " + G(rock.x, rock.z).ToString("F2") + " at tree " + G(tree.x, tree.z).ToString("F2") + "\n";
  var far = UnityEngine.GameObject.Find("WhereTheyWereThrown");
  if (far == null) info += "no WhereTheyWereThrown\n";
  else foreach (var r in far.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (r.enabled && r.gameObject.name != "Hill") { r.enabled = false; hidden.Add(r); }

  // The rocks where he falls.
  Put(dir + "Waste/SM_SharpField.fbx", rock, I);
  Put(dir + "Wrecks/SM_TinWoodmanWrecked.fbx", rock + V(0f, 0.02f, 0f), UnityEngine.Quaternion.Euler(0f, 40f, 0f));
  Shot("field_wide", rock + V(13f, 2.0f, -11f), rock + V(0f, 0.6f, 0f));
  Shot("field_near", rock + V(3.2f, 1.45f, -3f), rock + V(0f, 0.15f, 0f));
  Shot("field_high", rock + V(10f, 9f, -12f), rock);

  // The tree, the clothes in it.
  Put(dir + "Tree/SM_TallTree.fbx", tree, I);
  var hung = Put(dir + "Wrecks/SM_ScarecrowEmptyHung.fbx", tree + V(1.275f, 3.602f, 0.03f), I);
  Shot("tree_wide", tree + V(16f, 1.7f, -26f), tree + V(0f, 7f, 0f));
  Shot("tree_clothes", tree + V(3.6f, 1.6f, -5f), tree + V(1.2f, 3.1f, 0f));
  Shot("tree_under", tree + V(2.2f, 1.5f, -2.2f), tree + V(1.2f, 3.5f, 0f), 60f);
  Shot("tree_crown", tree + V(7f, 1.7f, -9f), tree + V(0f, 10f, 0f), 60f);

  // After the fall nothing of it is still up there.
  if (hung) hung.SetActive(false);
  // On the ground under it.
  Put(dir + "Wrecks/SM_ScarecrowEmptyGround.fbx", tree + V(2.2f, 0.01f, 0f), UnityEngine.Quaternion.Euler(0f, 130f, 0f));
  Put(dir + "SM_StrawSpill.fbx", tree + V(0.6f, 0f, -1.6f), I);
  Shot("ground_clothes", tree + V(4f, 1.6f, -4.5f), tree + V(1.4f, 0.2f, -0.6f));

  // The rest in a row on open ground: scanned boulders, stones, blades of rock, harness, tub.
  var row = V(-100f, 0f, -24f);
  float x = 0f;
  foreach (var (n, w) in new[] { ("Waste/SM_WasteBoulder_A", 4f), ("Waste/SM_WasteBoulder_B", 3.4f), ("Waste/SM_WasteBoulder_C", 2.4f), ("Waste/SM_WasteBoulder_D", 2.2f), ("Waste/SM_WasteBoulder_E", 3.6f) }) {
    Put(dir + n + ".fbx", row + V(x, G(row.x + x, row.z), 0f), I); x += w; }
  Shot("boulders", row + V(x * 0.42f, 2.2f, -12f), row + V(x * 0.42f, 0.8f, 0f), 45f);
  var row2 = row + V(0f, 0f, -14f); x = 0f;
  foreach (var (n, w) in new[] { ("Waste/SM_WasteStone_A", 1f), ("Waste/SM_WasteStone_B", 1f), ("Waste/SM_WasteStone_C", 1f), ("Waste/SM_WasteStone_D", 1f), ("Waste/SM_WasteStone_E", 1.2f), ("Waste/SM_SharpRock_A", 2.4f), ("Waste/SM_SharpRock_B", 2.4f), ("Waste/SM_SharpRock_C", 2.4f), ("Waste/SM_SharpRock_D", 2.4f), ("Waste/SM_SharpRock_E", 2.4f) }) {
    Put(dir + n + ".fbx", row2 + V(x, G(row2.x + x, row2.z), 0f), I); x += w; }
  Shot("stones_blades", row2 + V(x * 0.45f, 2f, -9f), row2 + V(x * 0.45f, 0.5f, 0f), 50f);
  var row3 = row + V(0f, 0f, -28f);
  Put(dir + "SM_LionHarness.fbx", row3 + V(0f, G(row3.x, row3.z), 0f), I);
  Put(dir + "SM_WitchTub.fbx", row3 + V(3.4f, G(row3.x + 3.4f, row3.z), 0f), I);
  Shot("harness_tub", row3 + V(1.6f, 1.9f, -4.4f), row3 + V(1.4f, 0.15f, 0.5f), 50f);
  Shot("harness_near", row3 + V(0.2f, 1.3f, -1.5f), row3 + V(0f, 0.05f, 0.1f), 50f);
} finally {
  foreach (var r in hidden) if (r) r.enabled = true;
  foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
