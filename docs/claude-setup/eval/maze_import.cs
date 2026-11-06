if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-195 the castle's west half and the maze (建模): import settings for the seven FBXs in Ch7/Castle as Ch7PropArt.Import gives
// its models, every slot remapped onto Ch7's own material of that name; C7_Verdigris (the dais's copper) made the way
// Ch7PropArt.GetOrCreate makes a slot, at the path it would use, until Chapter 7 adds it to k_Slots. Reports what Unity made.
const string k_Castle = "Assets/_Project/Art/Environment/Ch7/Castle/";
const string k_Mats = "Assets/_Project/Art/Environment/Ch7/Materials/";
var names = new[] { "SM_CastleWalls_v2", "SM_CastleYardWest", "SM_MazeWall_2m", "SM_MazeWall_2m_B", "SM_MazeWall_Post", "SM_WitchDais", "SM_RainBarrel" };
var slots = new[] { "C7_Stone_A", "C7_Stone_B", "C7_Stone_C", "C7_Mortar", "C7_Shadow", "C7_Tile", "C7_TileGold", "C7_GateWood", "C7_GateIron", "C7_Banner",
                    "C7_Flag_A", "C7_Flag_B", "C7_Flag_C", "C7_Dust", "C7_Slate", "C7_Verdigris", "C7_Soot", "C7_Water", "C7_Brass", "C7_Board" };
var info = "";
var vpath = k_Mats + "C7_Verdigris.mat";
var shader = UnityEngine.Shader.Find("YBR/OzCityStone");
var v = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(vpath);
if (v == null) { v = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(v, vpath); info += "made " + vpath + "\n"; }
v.shader = shader;
v.enableInstancing = true;
v.SetTexture("_BaseMap", null);
v.SetTextureScale("_BaseMap", UnityEngine.Vector2.one);
v.SetColor("_BaseColor", new UnityEngine.Color(0.06f, 0.24f, 0.18f).gamma);
v.SetFloat("_TileSize", 0f);
v.SetFloat("_Smoothness", 0.35f);
v.SetFloat("_Metallic", 0.3f);
v.SetFloat("_Fade", 0f);
v.SetFloat("_Pale", 0f);
v.SetFloat("_Breakup", 0f);
v.SetColor("_Emission", UnityEngine.Color.black);
v.SetColor("_Glow", UnityEngine.Color.black);
v.SetFloat("_Ao", 1f);
v.SetColor("_Lift", new UnityEngine.Color(0.05f, 0.05f, 0.05f, 0f));
v.SetFloat("_FogAmount", 1f);
UnityEditor.EditorUtility.SetDirty(v);
UnityEditor.AssetDatabase.SaveAssets();
foreach (var name in names) {
  var path = k_Castle + name + ".fbx";
  var mi = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.ModelImporter;
  if (mi == null) { info += "NO IMPORTER " + path + "\n"; continue; }
  mi.globalScale = 1f;
  mi.useFileScale = true;
  mi.importAnimation = false;
  mi.importCameras = false;
  mi.importLights = false;
  mi.isReadable = false;
  mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.ImportStandard;
  foreach (var slot in slots) {
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Mats + slot + ".mat");
    if (m != null) mi.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), slot), m);
  }
  mi.SaveAndReimport();
  var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  int tris = 0;
  var b = new UnityEngine.Bounds();
  bool first = true;
  var mats = new System.Collections.Generic.SortedSet<string>();
  foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) {
    tris += mf.sharedMesh.triangles.Length / 3;
    var r = mf.GetComponent<UnityEngine.MeshRenderer>();
    foreach (var m in r.sharedMaterials) mats.Add(m == null ? "NULL" : (UnityEditor.AssetDatabase.GetAssetPath(m).StartsWith(k_Mats) ? m.name : "EMBEDDED:" + m.name));
    var wb = new UnityEngine.Bounds(mf.transform.TransformPoint(mf.sharedMesh.bounds.center), UnityEngine.Vector3.zero);
    foreach (var c in new[] { -1f, 1f }) foreach (var d in new[] { -1f, 1f }) foreach (var e in new[] { -1f, 1f })
      wb.Encapsulate(mf.transform.TransformPoint(mf.sharedMesh.bounds.center + UnityEngine.Vector3.Scale(mf.sharedMesh.bounds.extents, new UnityEngine.Vector3(c, d, e))));
    if (first) { b = wb; first = false; } else b.Encapsulate(wb);
  }
  info += name + ": tris " + tris + " bounds min " + b.min.ToString("F3") + " max " + b.max.ToString("F3") + " materials " + string.Join(",", mats) + "\n";
}
return info;
