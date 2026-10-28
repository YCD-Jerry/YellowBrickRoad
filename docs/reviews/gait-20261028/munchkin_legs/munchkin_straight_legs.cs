// Straighten the knees in the Munchkins' avatar reference pose (HumanDescription.skeleton) to X Bot's 4 degrees,
// keeping each hip-to-foot direction and the foot's world rotation; the mesh and its bind pose are untouched.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try
{
    foreach (var name in new[] { "SK_Munchkin", "SK_MunchkinElder", "SK_MunchkinMoustache", "SK_MunchkinThird" })
    {
        string path = "Assets/_Project/Art/Characters/Munchkin/" + name + ".fbx";
        var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(path);
        var hd = imp.humanDescription;
        var skel = hd.skeleton;
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
        var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        var byName = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>();
        foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) byName[t.name] = t;
        foreach (var b in skel) if (byName.TryGetValue(b.name, out var tt) && tt != go.transform) { tt.localPosition = b.position; tt.localRotation = b.rotation; tt.localScale = b.scale; }
        string Bone(string human) { foreach (var h in hd.human) if (h.humanName == human) return h.boneName; return null; }
        foreach (var side in new[] { "Left", "Right" })
        {
            var up = byName[Bone(side + "UpperLeg")]; var lo = byName[Bone(side + "LowerLeg")]; var ft = byName[Bone(side + "Foot")];
            var footRot = ft.rotation;
            var footBefore = ft.position;
            float knee = UnityEngine.Vector3.Angle(lo.position - up.position, ft.position - lo.position);
            var axis = UnityEngine.Vector3.Cross(lo.position - up.position, ft.position - lo.position).normalized;
            if (knee > 4f && axis.sqrMagnitude > 0.5f)
                lo.rotation = UnityEngine.Quaternion.AngleAxis(-(knee - 4f), axis) * lo.rotation;
            // keep the hip-to-foot direction
            up.rotation = UnityEngine.Quaternion.FromToRotation(ft.position - up.position, footBefore - up.position) * up.rotation;
            ft.rotation = footRot;
            float after = UnityEngine.Vector3.Angle(lo.position - up.position, ft.position - lo.position);
            sb.Append(name + " " + side + " knee " + knee.ToString("0.0") + " -> " + after.ToString("0.0") + "; ");
        }
        for (int i = 0; i < skel.Length; i++)
            if (byName.TryGetValue(skel[i].name, out var tt) && tt != go.transform) skel[i].rotation = tt.localRotation;
        hd.skeleton = skel;
        imp.humanDescription = hd;
        imp.SaveAndReimport();
        UnityEngine.Object.DestroyImmediate(go);
        sb.AppendLine();
    }
}
finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
