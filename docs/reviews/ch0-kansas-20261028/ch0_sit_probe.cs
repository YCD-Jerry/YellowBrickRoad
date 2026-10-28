// Henry sitting (A_Henry_SitIdle on SK_Henry): hips/knee/feet heights and where they sit against his root;
// and the house chair (PR_Chair) and the doorstep, as seats.
var sb = new System.Text.StringBuilder();
var H = "Assets/_Project/Art/Characters/Henry/";
UnityEngine.AnimationClip Clip(string path) { foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) return c; return null; }
var sit = Clip(H + "Animations/A_Henry_SitIdle.fbx");
var stand = Clip(H + "Animations/A_Henry_StandUp.fbx");
sb.AppendLine($"SitIdle {(sit ? sit.length.ToString("0.00") + "s loop=" + sit.isLooping : "missing")}  StandUp {(stand ? stand.length.ToString("0.00") + "s loop=" + stand.isLooping : "missing")}");
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(H + "SK_Henry.fbx"));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    var anim = go.GetComponent<UnityEngine.Animator>();
    anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
    var skins = go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>();
    void Sample(UnityEngine.AnimationClip clip, float t)
    {
        var graph = UnityEngine.Playables.PlayableGraph.Create("sit");
        var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", anim);
        var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
        play.SetApplyFootIK(false);
        UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
        UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t); graph.Evaluate(0f);
        UnityEngine.Vector3 B(UnityEngine.HumanBodyBones b) => anim.GetBoneTransform(b).position;
        // The seat: the lowest skin vertex within 0.2 m (x, z) of the hips, above knee-ish height band.
        var hips = B(UnityEngine.HumanBodyBones.Hips);
        float seat = 99, lowest = 99;
        foreach (var s in skins) { var m = new UnityEngine.Mesh(); s.BakeMesh(m); foreach (var v in m.vertices) { var w = s.transform.TransformPoint(v); lowest = UnityEngine.Mathf.Min(lowest, w.y);
            if (UnityEngine.Mathf.Abs(w.x - hips.x) < 0.15f && UnityEngine.Mathf.Abs(w.z - hips.z) < 0.12f && w.y > 0.2f) seat = UnityEngine.Mathf.Min(seat, w.y); } UnityEngine.Object.DestroyImmediate(m); }
        var footL = B(UnityEngine.HumanBodyBones.LeftFoot); var knee = B(UnityEngine.HumanBodyBones.LeftLowerLeg);
        sb.AppendLine($"  {clip.name} t={t:0.00}: hips {hips.ToString("F2")} seat(under hips) {seat:0.00} knee {knee.ToString("F2")} footL {footL.ToString("F2")} lowest {lowest:0.00} head {B(UnityEngine.HumanBodyBones.Head).y:0.00}");
        graph.Destroy();
    }
    if (sit) { Sample(sit, 0f); Sample(sit, sit.length * 0.5f); }
    if (stand) { Sample(stand, 0f); Sample(stand, stand.length * 0.5f); Sample(stand, stand.length); }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
var furniture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch0/SM_Ch0_Furniture.fbx");
var chair = furniture ? furniture.transform.Find("PR_Chair") : null;
if (chair) { var mf = chair.GetComponent<UnityEngine.MeshFilter>(); var b = mf.sharedMesh.bounds; sb.AppendLine($"PR_Chair mesh bounds min {b.min.ToString("F2")} max {b.max.ToString("F2")} scale {chair.lossyScale.ToString("F2")}");
    // seat height: most common y among upward-facing vertices in the middle
    var vs = mf.sharedMesh.vertices; var ns = mf.sharedMesh.normals; var ys = new System.Collections.Generic.List<float>();
    for (int i = 0; i < vs.Length; i++) if (ns[i].y > 0.9f && UnityEngine.Mathf.Abs(vs[i].x - b.center.x) < 0.2f && UnityEngine.Mathf.Abs(vs[i].z - b.center.z) < 0.2f) ys.Add(chair.TransformPoint(vs[i]).y - furniture.transform.position.y);
    ys.Sort(); sb.AppendLine("  up-facing y in the middle: " + string.Join(",", ys.Select(y => y.ToString("0.00")).Distinct().Take(12))); }
return sb.ToString();
