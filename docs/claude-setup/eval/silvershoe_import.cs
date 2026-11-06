if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-197 SM_SilverShoe: import settings for its three textures, its URP Lit material M_SilverShoe (metallic in R, smoothness in
// the mask's alpha, normal map), and the FBX's slot M_SilverShoe remapped onto it. Reports what Unity made of it.
const string k_Dir = "Assets/_Project/Art/Environment/Ch7/SilverShoe/";
const string k_Fbx = "Assets/_Project/Art/Environment/Ch7/SM_SilverShoe.fbx";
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
var baseMap = Tex("T_SilverShoe_BaseColor.png", true, false);
var mask = Tex("T_SilverShoe_MetallicSmoothness.png", false, false);
var normal = Tex("T_SilverShoe_Normal.png", false, true);
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Dir + "M_SilverShoe.mat");
if (mat == null) {
  mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
  UnityEditor.AssetDatabase.CreateAsset(mat, k_Dir + "M_SilverShoe.mat");
}
mat.shader = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
mat.SetTexture("_BaseMap", baseMap);
mat.SetColor("_BaseColor", UnityEngine.Color.white);
mat.SetTexture("_MetallicGlossMap", mask);
mat.EnableKeyword("_METALLICSPECGLOSSMAP");
mat.SetFloat("_Metallic", 1f);
mat.SetFloat("_Smoothness", 1f);                 // with the mask: its alpha times this
mat.SetFloat("_SmoothnessTextureChannel", 0f);   // the metallic map's alpha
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
mi.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), "M_SilverShoe"), mat);
mi.SaveAndReimport();
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(k_Fbx);
foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) {
  var m = mf.sharedMesh;
  var r = mf.GetComponent<UnityEngine.MeshRenderer>();
  info += mf.name + ": tris " + (m.triangles.Length / 3) + " verts " + m.vertexCount + " bounds centre " + m.bounds.center.ToString("F4") + " size " + m.bounds.size.ToString("F4")
        + " local pos " + mf.transform.localPosition.ToString("F4") + " rot " + mf.transform.localEulerAngles.ToString("F1") + " scale " + mf.transform.localScale.ToString("F3")
        + " material " + (r.sharedMaterial ? r.sharedMaterial.name : "none") + " tangents " + (m.tangents.Length > 0) + "\n";
}
info += "base " + baseMap.width + " mask " + mask.width + " normal " + normal.width;
return info;
