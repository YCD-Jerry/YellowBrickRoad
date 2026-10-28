// ART-188 trees (SM_Tree_*): LODGroup made by the importer, sizes, pivot, and a sheet per tree with LOD0/1/2 side
// by side from the same camera (edit mode, preview scene), plus LOD0 from a quarter turn.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
UnityEditor.AssetDatabase.Refresh();
var dir = "Assets/_Project/Art/Environment/Ch1/";
var outDir = "D:/GameDev/YellowBrickRoad/docs/reviews/trees-ch1-20261028";
System.IO.Directory.CreateDirectory(outDir);
var sb = new System.Text.StringBuilder();
foreach (var name in new[] { "Fruit", "Round", "Birch", "Pine" }) {
 var nPath = dir + $"T_Tree_{name}_Normal.png";
 if (UnityEditor.AssetImporter.GetAtPath(nPath) is UnityEditor.TextureImporter ni && ni.textureType != UnityEditor.TextureImporterType.NormalMap) { ni.textureType = UnityEditor.TextureImporterType.NormalMap; ni.SaveAndReimport(); }
}
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var lightGo = new UnityEngine.GameObject("Key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
 var light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.4f; light.transform.rotation = UnityEngine.Quaternion.Euler(35, -40, 0);
 var camGo = new UnityEngine.GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
 var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(.62f, .72f, .82f); cam.fieldOfView = 30;
 const int W = 400, H = 500;
 var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
 foreach (var name in new[] { "Fruit", "Round", "Birch", "Pine" }) {
  var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + $"SM_Tree_{name}.fbx");
  if (asset == null) { sb.AppendLine(name + ": missing"); continue; }
  var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(asset); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
  go.transform.position = UnityEngine.Vector3.zero;
  var mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
  mat.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + $"T_Tree_{name}_BaseColor.png"));
  var nrm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + $"T_Tree_{name}_Normal.png"); if (nrm) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }
  mat.SetFloat("_Smoothness", 0.1f);
  var rends = go.GetComponentsInChildren<UnityEngine.MeshRenderer>();
  var bbPath = dir + $"T_Tree_{name}_Billboard.png";
  if (UnityEditor.AssetImporter.GetAtPath(bbPath) is UnityEditor.TextureImporter bi && !bi.alphaIsTransparency) { bi.alphaIsTransparency = true; bi.SaveAndReimport(); }
  // The billboards: alpha cutout at 0.5, both sides (as Chapter 1 is told to set them up).
  var bb = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
  bb.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(bbPath));
  bb.SetFloat("_AlphaClip", 1f); bb.SetFloat("_Cutoff", 0.5f); bb.EnableKeyword("_ALPHATEST_ON"); bb.SetFloat("_Cull", 0f); bb.SetFloat("_Smoothness", 0.05f);
  foreach (var r in rends) r.sharedMaterial = r.name.EndsWith("_LOD0") ? mat : bb;
  var lg = go.GetComponent<UnityEngine.LODGroup>();
  var b = rends[0].bounds;
  var line = $"{name}: LODGroup={(lg != null ? lg.lodCount.ToString() : "none")} size {b.size.x:0.0} x {b.size.z:0.0} x {b.size.y:0.0} m, base y {b.min.y:0.00}, pivot offset from crown centre ({b.center.x:0.00}, {b.center.z:0.00}); tris";
  foreach (var r in rends) line += " " + r.name + "=" + (r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.triangles.Length / 3);
  sb.AppendLine(line);
  if (lg != null) lg.enabled = false;
  var sheet = new UnityEngine.Texture2D(W * 4, H, UnityEngine.TextureFormat.RGB24, false);
  float dist = b.size.y * 2.1f;
  for (int k = 0; k < 4; k++) {
   int li = k < 3 ? k : 1;
   for (int j = 0; j < rends.Length; j++) rends[j].enabled = j == li;
   var yaw = k < 3 ? 0f : 45f;
   cam.transform.position = UnityEngine.Quaternion.Euler(0, yaw, 0) * new UnityEngine.Vector3(0, b.size.y * 0.5f, -dist);
   cam.transform.LookAt(new UnityEngine.Vector3(0, b.size.y * 0.5f, 0)); cam.Render();
   var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
   sheet.ReadPixels(new UnityEngine.Rect(0, 0, W, H), W * k, 0); UnityEngine.RenderTexture.active = old;
  }
  sheet.Apply(); System.IO.File.WriteAllBytes(outDir + $"/SM_Tree_{name}_lods.png", UnityEngine.ImageConversion.EncodeToPNG(sheet)); UnityEngine.Object.DestroyImmediate(sheet);
  UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(mat); UnityEngine.Object.DestroyImmediate(bb);
 }
 cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
System.IO.File.WriteAllText(outDir + "/tree_lod_check.txt", sb.ToString());
return sb.ToString();
