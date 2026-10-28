// Outer faces of the Tripo shell and of the HS_ walls, from the meshes themselves (no scene): in each
// window of wall, the outermost vertex.
var sb = new System.Text.StringBuilder();
var house = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch0/SM_House.fbx");
var shell = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch0/SM_HouseExterior.fbx");
System.Collections.Generic.List<UnityEngine.Vector3> Verts(UnityEngine.GameObject root, System.Func<string, bool> pick)
{
    var list = new System.Collections.Generic.List<UnityEngine.Vector3>();
    foreach (var mf in root.GetComponentsInChildren<UnityEngine.MeshFilter>())
        if (pick(mf.name))
            foreach (var v in mf.sharedMesh.vertices) list.Add(root.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
    return list;
}
var s = Verts(shell, n => true);
var h = Verts(house, n => n.StartsWith("HS_Wall_"));
string Face(string label, System.Func<UnityEngine.Vector3, bool> window, System.Func<UnityEngine.Vector3, float> outward)
{
    float So = float.MinValue, Si = float.MaxValue, Ho = float.MinValue, Hi = float.MaxValue;
    foreach (var v in s) if (window(v)) { So = UnityEngine.Mathf.Max(So, outward(v)); }
    foreach (var v in h) if (window(v)) { Ho = UnityEngine.Mathf.Max(Ho, outward(v)); Hi = UnityEngine.Mathf.Min(Hi, outward(v)); }
    // the shell's wall surface: the most common outward value among its vertices in the window (boards bulge)
    var vals = new System.Collections.Generic.List<float>(); foreach (var v in s) if (window(v)) vals.Add(outward(v)); vals.Sort();
    float median = vals.Count > 0 ? vals[vals.Count / 2] : float.NaN, low = vals.Count > 0 ? vals[vals.Count / 10] : float.NaN;
    return $"{label}: shell outermost {So:0.000} median {median:0.000} p10 {low:0.000} (n={vals.Count}) | HS outer {Ho:0.000} inner {Hi:0.000}";
}
sb.AppendLine(Face("front (x -3..-1, y .6-2)", v => v.x > -3f && v.x < -1f && v.y > 0.6f && v.y < 2f && v.z < -2.5f, v => -v.z));
sb.AppendLine(Face("back  (x -2..2, y .6-2)", v => v.x > -2f && v.x < 2f && v.y > 0.6f && v.y < 2f && v.z > 2.5f, v => v.z));
sb.AppendLine(Face("left  (z -2.5..-1, y .6-2)", v => v.z > -2.5f && v.z < -1f && v.y > 0.6f && v.y < 2f && v.x < -3f, v => -v.x));
sb.AppendLine(Face("right (z 1..2.5, y .6-2)", v => v.z > 1f && v.z < 2.5f && v.y > 0.6f && v.y < 2f && v.x > 3f, v => v.x));
return sb.ToString();
