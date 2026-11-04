if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var art = "Assets/_Project/Art/Environment/";
var info = "";
void Tex(string path, bool normal, int size) {
  var ti = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
  if (ti == null) { info += path + " MISSING\n"; return; }
  ti.textureType = normal ? UnityEditor.TextureImporterType.NormalMap : UnityEditor.TextureImporterType.Default;
  ti.maxTextureSize = size;
  ti.SaveAndReimport();
  var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
  info += path + " " + t.width + "x" + t.height + " " + t.format + "\n";
}
Tex(art + "Ch5/T_Raft_BaseColor.png", false, 2048);
Tex(art + "Ch5/T_Raft_Normal.png", true, 2048);
Tex(art + "Ch4/T_DeadTree_BaseColor.png", false, 8192);
Tex(art + "Ch4/T_DeadTree_Normal.png", true, 8192);
Tex(art + "Ch4/T_DeadTreeStump_BaseColor.png", false, 4096);
Tex(art + "Ch4/T_DeadTreeStump_Normal.png", true, 4096);
void Mesh(string path) {
  var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  if (go == null) { info += path + " MISSING\n"; return; }
  foreach (var f in go.GetComponentsInChildren<UnityEngine.MeshFilter>()) {
    var b = f.sharedMesh.bounds; var lossy = f.transform.lossyScale;
    info += path + " mesh " + f.sharedMesh.name + " tris " + f.sharedMesh.triangles.Length / 3 + " bounds c " + b.center.ToString("F2") + " size " + b.size.ToString("F2") + " scale " + lossy.ToString("F2") + " rot " + f.transform.localEulerAngles.ToString("F0") + "\n";
  }
}
Mesh(art + "Ch5/SM_Raft.fbx");
Mesh(art + "Ch4/SM_DeadTree.fbx");
Mesh(art + "Ch4/SM_DeadTreeStump.fbx");
return info;
