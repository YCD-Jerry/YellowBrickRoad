if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// N-175: the bare-head Dorothys and their hair material imported right; the Golden Cap's mount on her Head bone worked out from its
// pose in her model space (measured in Blender), in the convention Ch7Model uses (the cap's prefab at identity under the mount).
var info = "";
const string k_Dir = "Assets/_Project/Art/Characters/Dorothy/";
string[] Bones(string path, out UnityEngine.Mesh mesh)
{
    mesh = null;
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (go == null) return null;
    var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
    if (smr == null) return new string[0];
    mesh = smr.sharedMesh;
    var names = new string[smr.bones.Length];
    for (int i = 0; i < names.Length; i++) names[i] = smr.bones[i] ? smr.bones[i].name : "null";
    return names;
}
foreach (var (orig, bare) in new[] { ("SK_Dorothy", "SK_DorothyBareHead"), ("SK_DorothyStockings", "SK_DorothyStockingsBareHead") })
{
    var a = Bones(k_Dir + orig + ".fbx", out var ma);
    var b = Bones(k_Dir + bare + ".fbx", out var mb);
    if (b == null) { info += bare + ": NOT IMPORTED\n"; continue; }
    bool same = a != null && a.Length == b.Length;
    if (same) for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) { same = false; break; }
    var bp = "";
    if (ma != null && mb != null)
    {
        float worst = 0f;
        var pa = ma.bindposes; var pb = mb.bindposes;
        for (int i = 0; i < UnityEngine.Mathf.Min(pa.Length, pb.Length); i++)
            for (int k = 0; k < 16; k++) worst = UnityEngine.Mathf.Max(worst, UnityEngine.Mathf.Abs(pa[i][k] - pb[i][k]));
        bp = " bindposes " + pa.Length + "/" + pb.Length + " largest difference " + worst;
    }
    info += bare + ": bones " + b.Length + " same names in the same order as " + orig + ": " + same + bp
        + (mb ? " | verts " + mb.vertexCount + " submeshes " + mb.subMeshCount + " tris " + (mb.triangles.Length / 3) + " bounds " + mb.bounds.size.ToString("F3") : "") + "\n";
}
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(k_Dir + "Materials/M_DorothyHairCap.mat");
var tex = mat ? mat.GetTexture("_BaseMap") : null;
info += "M_DorothyHairCap: " + (mat ? mat.shader.name + " base map " + (tex ? tex.name + " " + tex.width + "x" + tex.height : "NONE") + " cull " + mat.GetFloat("_Cull") : "MISSING") + "\n";

// The mount: her Head bone in the bare-head prefab as it lies (bind pose, root at the origin).
var dor = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(k_Dir + "SK_DorothyBareHead.fbx");
UnityEngine.Transform head = null;
foreach (var t in dor.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "mixamorig:Head") head = t;
if (head == null) return info + "no mixamorig:Head";
info += "head bone in model space " + head.position.ToString("F4") + " rot " + head.rotation.eulerAngles.ToString("F2") + " lossy scale " + head.lossyScale.x.ToString("F5") + "\n";
var oldLocal = head.InverseTransformPoint(new UnityEngine.Vector3(-0.003f, 1.335f, -0.03f));
info += "check: the old behind-the-brim pose in the bone " + oldLocal.ToString("F4") + " (measured then: (4.4052, 8.3434, 0.9320))\n";
var capPos = new UnityEngine.Vector3(-0.0028f, 1.3489f, 0.0185f);
var capRot = UnityEngine.Quaternion.Euler(-6f, 0f, 0f);
const float k_CapScale = 0.64f;
var lp = head.InverseTransformPoint(capPos);
var lr = UnityEngine.Quaternion.Inverse(head.rotation) * capRot;
var ls = k_CapScale / head.lossyScale.x;
info += "CAP MOUNT under mixamorig:Head: localPosition (" + lp.x.ToString("F4") + ", " + lp.y.ToString("F4") + ", " + lp.z.ToString("F4") + ") localEulerAngles ("
    + lr.eulerAngles.x.ToString("F2") + ", " + lr.eulerAngles.y.ToString("F2") + ", " + lr.eulerAngles.z.ToString("F2") + ") localScale " + ls.ToString("F3") + "\n";
var cap = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/SM_GoldenCap.fbx");
if (cap)
{
    var mf = cap.GetComponentInChildren<UnityEngine.MeshFilter>(true);
    info += "SM_GoldenCap root local rot " + cap.transform.localRotation.eulerAngles.ToString("F1") + " scale " + cap.transform.localScale.ToString("F3")
        + (mf ? " mesh bounds " + mf.sharedMesh.bounds.min.ToString("F3") + ".." + mf.sharedMesh.bounds.max.ToString("F3") + " on " + mf.name + " local rot " + mf.transform.localRotation.eulerAngles.ToString("F1") : "") + "\n";
}
return info;
