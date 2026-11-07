if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// SM_TreePit (建模, N-237): import settings for the soil's three textures, its URP Lit material M_TreePitSoil (smoothness in the
// mask's alpha, normal map), the FBX's slot M_TreePitSoil remapped onto it and the rim's slots onto Chapter 7's flag and dust
// materials. Reports what Unity made of it.
const string k_Dir = "Assets/_Project/Art/Environment/Ch7/TreePit/";
const string k_Fbx = k_Dir + "SM_TreePit.fbx";
const string k_Mats = "Assets/_Project/Art/Environment/Ch7/Materials/";
var info = "";
UnityEngine.Texture2D Tex(string file, bool srgb, bool normal) {
  var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(k_Dir + file);
  ti.textureType = normal ? UnityEditor.TextureImporterType.NormalMap : UnityEditor.TextureImporterType.Default;
  ti.sRGBTexture = srgb;
  ti.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput;
  ti.alphaIsTransparency = false;
  ti.maxTextureSize = 4096;
  ti.mipmapEnabled = true;
  ti.SaveAndReimport();
  return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(k_Dir + file);
}
var baseMap = Tex("T_TreePitSoil_BaseColor.png", true, false);
var mask = Tex("T_TreePitSoil_MetallicSmoothness.png", false, false);
var normal = Tex("T_TreePitSoil_Normal.png", false, true);
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Dir + "M_TreePitSoil.mat");
if (mat == null) {
  mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
  UnityEditor.AssetDatabase.CreateAsset(mat, k_Dir + "M_TreePitSoil.mat");
}
mat.shader = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
mat.SetTexture("_BaseMap", baseMap);
mat.SetColor("_BaseColor", UnityEngine.Color.white);
mat.SetTexture("_MetallicGlossMap", mask);
mat.EnableKeyword("_METALLICSPECGLOSSMAP");
mat.SetFloat("_Metallic", 1f);
mat.SetFloat("_Smoothness", 1f);
mat.SetFloat("_SmoothnessTextureChannel", 0f);
mat.SetTexture("_BumpMap", normal);
mat.SetFloat("_BumpScale", 1f);
mat.EnableKeyword("_NORMALMAP");
mat.enableInstancing = true;
UnityEditor.EditorUtility.SetDirty(mat);
UnityEditor.AssetDatabase.SaveAssets();
var mi = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(k_Fbx);
mi.globalScale = 1f;
mi.useFileScale = true;
mi.importAnimation = false;
mi.importCameras = false;
mi.importLights = false;
mi.isReadable = false;
mi.importNormals = UnityEditor.ModelImporterNormals.Import;
mi.importTangents = UnityEditor.ModelImporterTangents.CalculateMikk;
mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.ImportStandard;
mi.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), "M_TreePitSoil"), mat);
foreach (var slot in new[] { "C7_Flag_A", "C7_Flag_B", "C7_Flag_C", "C7_Dust" }) {
  var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Mats + slot + ".mat");
  if (m != null) mi.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), slot), m); else info += "no " + slot + "\n";
}
mi.SaveAndReimport();
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(k_Fbx);
foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) {
  var m = mf.sharedMesh;
  var r = mf.GetComponent<UnityEngine.MeshRenderer>();
  var names = new System.Collections.Generic.List<string>();
  foreach (var x in r.sharedMaterials) names.Add(x == null ? "NULL" : x.name);
  info += mf.name + ": tris " + (m.triangles.Length / 3) + " verts " + m.vertexCount + " bounds centre " + m.bounds.center.ToString("F3") + " size " + m.bounds.size.ToString("F3")
        + " local pos " + mf.transform.localPosition.ToString("F3") + " rot " + mf.transform.localEulerAngles.ToString("F1") + " colours " + (m.colors32.Length > 0) + " materials " + string.Join(",", names) + "\n";
}
info += "base " + baseMap.width + " mask " + mask.width + " normal " + normal.width;
return info;
