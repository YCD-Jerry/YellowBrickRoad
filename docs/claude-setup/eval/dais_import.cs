if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// SM_WitchDais v2 (建模, the commander's choice B): its import settings as Ch7PropArt.Import gives its models, every slot remapped
// onto Chapter 7's own material of that name; C7_DaisTop (the middle stone, darker and smoother sandstone) made the way
// Ch7PropArt.Masonry would make it, at the path it would use, until Chapter 7 adds it to k_Masonry. Reports what Unity made.
const string k_Fbx = "Assets/_Project/Art/Environment/Ch7/Castle/SM_WitchDais.fbx";
const string k_Mats = "Assets/_Project/Art/Environment/Ch7/Materials/";
var slots = new[] { "C7_Stone_A", "C7_Stone_B", "C7_Stone_C", "C7_Mortar", "C7_Flag_A", "C7_Flag_B", "C7_Flag_C", "C7_GoldAged", "C7_GateIron", "C7_DaisTop" };
var info = "";
var tpath = k_Mats + "C7_DaisTop.mat";
var top = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(tpath);
if (top == null) {
  var stone = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Mats + "C7_Stone_C.mat");
  top = new UnityEngine.Material(stone);
  UnityEditor.AssetDatabase.CreateAsset(top, tpath);
  info += "made " + tpath + " from C7_Stone_C\n";
}
top.SetColor("_BaseColor", new UnityEngine.Color(0.8f, 0.58f, 0.27f).gamma);
top.SetFloat("_Smoothness", 0.45f);
top.enableInstancing = true;
UnityEditor.EditorUtility.SetDirty(top);
UnityEditor.AssetDatabase.SaveAssets();
var mi = UnityEditor.AssetImporter.GetAtPath(k_Fbx) as UnityEditor.ModelImporter;
if (mi == null) return "NO IMPORTER " + k_Fbx;
mi.globalScale = 1f;
mi.useFileScale = true;
mi.importAnimation = false;
mi.importCameras = false;
mi.importLights = false;
mi.isReadable = false;
mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.ImportStandard;
foreach (var slot in slots) {
  var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Mats + slot + ".mat");
  if (m != null) mi.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), slot), m); else info += "no " + slot + "\n";
}
mi.SaveAndReimport();
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(k_Fbx);
foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) {
  var r = mf.GetComponent<UnityEngine.MeshRenderer>();
  var names = new System.Collections.Generic.List<string>();
  foreach (var m in r.sharedMaterials) names.Add(m == null ? "NULL" : (UnityEditor.AssetDatabase.GetAssetPath(m).StartsWith(k_Mats) ? m.name : "EMBEDDED:" + m.name));
  info += mf.name + ": tris " + (mf.sharedMesh.triangles.Length / 3) + " bounds " + mf.sharedMesh.bounds.min.ToString("F3") + " .. " + mf.sharedMesh.bounds.max.ToString("F3")
        + " colours " + (mf.sharedMesh.colors32.Length > 0) + " materials " + string.Join(",", names) + "\n";
}
return info;
