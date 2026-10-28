// ART-193 SM_WitchFeetBeam: three children (Beam, Legs, Shoes), size, pivot, and shots: textured from the feet
// side and three-quarter; the parts tinted (beam white, legs red, shoes cyan) to check the split; the shoes alone.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
UnityEditor.AssetDatabase.Refresh();
var dir = "Assets/_Project/Art/Environment/Ch1/";
var outDir = "D:/GameDev/YellowBrickRoad/SourceArt/tripo/witch_feet_beam/review";
var nPath = dir + "T_WitchFeetBeam_Normal.png";
if (UnityEditor.AssetImporter.GetAtPath(nPath) is UnityEditor.TextureImporter ni && ni.textureType != UnityEditor.TextureImporterType.NormalMap) { ni.textureType = UnityEditor.TextureImporterType.NormalMap; ni.SaveAndReimport(); }
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + "SM_WitchFeetBeam.fbx"));
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.position = UnityEngine.Vector3.zero;
 var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "T_WitchFeetBeam_BaseColor.png") ?? UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "T_WitchFeetBeam_BaseColor.jpeg");
 var mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Smoothness", 0.2f);
 var rends = go.GetComponentsInChildren<UnityEngine.MeshRenderer>();
 var b = new UnityEngine.Bounds(); bool first = true;
 foreach (var r in rends) { r.sharedMaterial = mat; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); sb.AppendLine($"  {r.name}: {r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.triangles.Length / 3} tris, bounds {r.bounds.min} .. {r.bounds.max}"); }
 sb.Insert(0, $"SM_WitchFeetBeam: {rends.Length} parts, size {b.size.x:0.00} x {b.size.z:0.00} x {b.size.y:0.00} m, base y {b.min.y:0.00}, centre ({b.center.x:0.00}, {b.center.z:0.00}); feet towards {(FindZ(go, "Shoes") < 0 ? "-z" : "+z")}\n");
 float FindZ(UnityEngine.GameObject g, string part) { foreach (var r in g.GetComponentsInChildren<UnityEngine.MeshRenderer>()) if (r.name.EndsWith(part)) return r.bounds.center.z; return 0; }
 var lightGo = new UnityEngine.GameObject("Key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
 var light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.3f; light.transform.rotation = UnityEngine.Quaternion.Euler(45, -30, 0);
 var camGo = new UnityEngine.GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
 var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(.55f, .6f, .5f); cam.fieldOfView = 35;
 var rt = new UnityEngine.RenderTexture(600, 450, 24); cam.targetTexture = rt;
 void Shot(string name, UnityEngine.Vector3 pos) {
  cam.transform.position = pos; cam.transform.LookAt(new UnityEngine.Vector3(0, 0.2f, 0)); cam.Render();
  var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
  var t = new UnityEngine.Texture2D(600, 450, UnityEngine.TextureFormat.RGB24, false); t.ReadPixels(new UnityEngine.Rect(0, 0, 600, 450), 0, 0); t.Apply();
  System.IO.File.WriteAllBytes(outDir + "/" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(t)); UnityEngine.RenderTexture.active = old; UnityEngine.Object.DestroyImmediate(t);
 }
 float zf = FindZ(go, "Shoes") < 0 ? -1f : 1f;
 Shot("unity_feet_side", new UnityEngine.Vector3(0, 0.9f, 2.4f * zf));
 Shot("unity_threequarter", new UnityEngine.Vector3(1.6f, 1.2f, 1.6f * zf));
 var tints = new System.Collections.Generic.List<UnityEngine.Material>();
 foreach (var r in rends) { var m = new UnityEngine.Material(mat); m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", r.name.EndsWith("Legs") ? UnityEngine.Color.red : r.name.EndsWith("Shoes") ? UnityEngine.Color.cyan : UnityEngine.Color.white); r.sharedMaterial = m; tints.Add(m); }
 Shot("unity_parts_tinted", new UnityEngine.Vector3(1.6f, 1.2f, 1.6f * zf));
 foreach (var r in rends) { r.sharedMaterial = mat; r.enabled = r.name.EndsWith("Shoes"); }
 Shot("unity_shoes_only", new UnityEngine.Vector3(1.6f, 1.2f, 1.6f * zf));
 cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(mat); foreach (var m in tints) UnityEngine.Object.DestroyImmediate(m);
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
