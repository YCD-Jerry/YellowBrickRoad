if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// Dorothy's house: its material kept beside it and remapped in its importer; then, under the Prologue's own light, the old shell and the new one from the same cameras. Nothing here is saved: the scene is opened afresh at the end.
var dir = "Assets/_Project/Art/Environment/Ch0/";
var info = "";
void Tex(string path, bool normal) { var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path); bool ch = false; if (normal && ti.textureType != UnityEditor.TextureImporterType.NormalMap) { ti.textureType = UnityEditor.TextureImporterType.NormalMap; ch = true; } if (ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; ch = true; } if (ch) ti.SaveAndReimport(); }
Tex(dir + "T_HouseV2_BaseColor.png", false);
Tex(dir + "T_HouseV2_Normal.png", true);
var mpath = dir + "M_HouseV2.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(mpath);
if (mat == null) { mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(mat, mpath); }
// Its own shader: URP Lit's emission had no effect at all here, and a little light on the wood's own colour is what the shaded wall needs (the old shell has light baked into its texture).
mat.shader = UnityEngine.Shader.Find("YBR/OzOldWood");
mat.shaderKeywords = new string[0];
mat.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "T_HouseV2_BaseColor.png"));
mat.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "T_HouseV2_Normal.png"));
mat.SetFloat("_BumpScale", 1.0f);
mat.SetFloat("_Smoothness", 0.12f);
mat.SetColor("_BaseColor", new UnityEngine.Color(0.8f, 0.8f, 0.8f));
mat.SetColor("_Lift", new UnityEngine.Color(1.22f, 1.16f, 1.12f, 0f));
mat.SetFloat("_Sun", 0.72f);
info += "shader " + mat.shader.name + "\n";
UnityEditor.EditorUtility.SetDirty(mat);
UnityEditor.AssetDatabase.SaveAssets();
foreach (var name in new[] { "SM_HouseV2.fbx", "SM_HouseDoorV2.fbx" }) {
  var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(dir + name);
  imp.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.ImportStandard;
  imp.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), "HouseV2"), mat);
  imp.isReadable = false;
  imp.SaveAndReimport();
  var model = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + name);
  var mf = model.GetComponentInChildren<UnityEngine.MeshFilter>();
  info += name + " material " + model.GetComponentInChildren<UnityEngine.Renderer>().sharedMaterial.name + " bounds " + mf.sharedMesh.bounds.min.ToString("F2") + ".." + mf.sharedMesh.bounds.max.ToString("F2") + " tris " + mf.sharedMesh.triangles.Length / 3 + "\n";
}
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/house-v3-20261105/";
System.IO.Directory.CreateDirectory(root);
var scenePath = "Assets/_Project/Scenes/Ch0_Prologue.unity";
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
UnityEngine.Transform shell = null;
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (t.name == "HouseExterior" && (shell == null || t.position.y < shell.position.y)) shell = t;
if (shell == null) return info + "no HouseExterior";
var house = shell.parent;
info += "house at " + house.position.ToString("F2") + " rot " + house.rotation.eulerAngles.ToString("F1") + "\n";
UnityEngine.Transform hsDoor = null;
foreach (var t in house.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "HS_Door") hsDoor = t;
var hingeLocal = house.InverseTransformPoint(hsDoor.position);
var doorOpen = UnityEngine.Quaternion.Inverse(house.rotation) * hsDoor.rotation;
info += "HS_Door hinge in house " + hingeLocal.ToString("F3") + " rotation " + doorOpen.eulerAngles.ToString("F1") + " scale " + hsDoor.lossyScale.ToString("F3") + " parent " + hsDoor.parent.name + "\n";
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, float x, float y, float z, float tx, float ty, float tz, float fov = 50f) {
  cam.fieldOfView = fov; cam.transform.position = house.TransformPoint(new UnityEngine.Vector3(x, y, z)); cam.transform.LookAt(house.TransformPoint(new UnityEngine.Vector3(tx, ty, tz)));
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.Delete(root + name + ".png"); System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE FAILED " + name + " " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
void Set(string prefix) {
  Shot(prefix + "_three", 9.5f, 1.7f, -12.5f, 0f, 2.1f, 0f, 45f);
  Shot(prefix + "_door", -2.2f, 1.6f, -7.2f, 0f, 1.5f, -3.1f, 50f);
  Shot(prefix + "_gable", 11.5f, 1.7f, 1f, 0f, 2.3f, 0f, 45f);
  Shot(prefix + "_back", -9f, 1.7f, 12.5f, 0f, 2.3f, 0f, 45f);
  Shot(prefix + "_roof", 7f, 7.5f, -8f, 0f, 3f, -0.5f, 45f);
}
try {
  // The first frames after an import can draw the house late: nothing counts until they have gone by.
  Shot("_warm", 9.5f, 1.7f, -12.5f, 0f, 2.1f, 0f, 45f);
  Shot("_warm", 9.5f, 1.7f, -12.5f, 0f, 2.1f, 0f, 45f);
  Set("old");
  // The way the game shows it outdoors: the room's walls and roof hidden, and what was built for the old shell's holes away.
  foreach (var r in house.GetComponentsInChildren<UnityEngine.Renderer>(true)) {
    var n = r.name; var up = r.transform; bool door = false; while (up != null && up != house) { if (up.name == "HS_Door") door = true; up = up.parent; }
    if (n.StartsWith("HS_Wall_") || n == "HS_Roof" || door || n.StartsWith("DoorJamb") || n == "DoorHeader" || n.StartsWith("Doorstep") || (r.transform.IsChildOf(shell) && !n.StartsWith("WindowGlass"))) r.enabled = false;
  }
  foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) if (r.name.StartsWith("Doorstep") || r.name.StartsWith("DoorJamb") || r.name == "DoorHeader") r.enabled = false;
  var v2 = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + "SM_HouseV2.fbx"), house);
  v2.transform.localPosition = UnityEngine.Vector3.zero; v2.transform.localRotation = UnityEngine.Quaternion.identity;
  var leaf = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + "SM_HouseDoorV2.fbx"), house);
  // Open, as the old shots have it, swung out from its hinge; closed for the one close shot.
  // On the old leaf's own hinge at its own angle: the same axis and the same swing in the Prologue and in Chapter 1, whose director turns this same HS_Door.
  leaf.transform.localPosition = hingeLocal; leaf.transform.localRotation = doorOpen;
  info += "leaf bounds " + leaf.GetComponentInChildren<UnityEngine.Renderer>().bounds.min.ToString("F2") + ".." + leaf.GetComponentInChildren<UnityEngine.Renderer>().bounds.max.ToString("F2") + " house origin " + house.position.ToString("F2") + "\n";
  // A shader the editor has not drawn yet leaves its first frame empty.
  Shot("_warm", 9.5f, 1.7f, -12.5f, 0f, 2.1f, 0f, 45f);
  Shot("_warm", 9.5f, 1.7f, -12.5f, 0f, 2.1f, 0f, 45f);
  System.IO.File.Delete(root + "_warm.png");
  Set("new");
  leaf.transform.localRotation = UnityEngine.Quaternion.identity;
  Shot("new_doorclose", 0.9f, 1.5f, -5.4f, 0f, 1.35f, -3.1f, 50f);
  leaf.SetActive(false);
  Shot("new_through", -1.5f, 1.6f, -7.5f, 0.2f, 1.4f, 0f, 45f);
  Shot("new_window", 6.5f, 1.6f, 1.5f, 3.5f, 1.5f, 0.3f, 50f);
  Shot("new_flying_under", 10f, -6f, -8f, 0f, 1f, 0f, 40f);
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; }
// Everything done to the scene goes with it.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
try { System.IO.File.WriteAllText(root + "info.txt", info); } catch { }
return info;
