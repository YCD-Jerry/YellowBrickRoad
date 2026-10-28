// Chapter 2 gait check (edit mode): Dorothy and the Scarecrow as built in the scene. For each, the controller and its
// Idle/Walk/Run clips sampled at fixed times through a PlayableGraph: lowest skinned vertex against the root (feet level),
// hips height, knee bend L/R, each clip's heightOffset. Writes a sheet to Temp/claude_shots/ch2_gait.png.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch2_Scarecrow.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var cam = new UnityEngine.GameObject("TmpCam").AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main); cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f;
const int W = 320; var rt = new UnityEngine.RenderTexture(W, W * 3 / 2, 24);
var names = new[] { "Idle", "Walk", "Run" }; var phases = new[] { 0f, 0.25f, 0.5f, 0.75f };
var sheet = new UnityEngine.Texture2D(W * 12, W * 3 / 2 * 2, UnityEngine.TextureFormat.RGB24, false);
int row = 0;
foreach (var who in new[] { "Dorothy", "Scarecrow" })
{
    var root = UnityEngine.GameObject.Find(who);
    if (root == null) { sb.AppendLine(who + ": not found"); row++; continue; }
    var anim = root.GetComponentInChildren<UnityEngine.Animator>();
    var ctrl = anim.runtimeAnimatorController;
    sb.AppendLine($"== {who}: root {root.transform.position.ToString("F2")} animator on {anim.name} controller {(ctrl != null ? UnityEditor.AssetDatabase.GetAssetPath(ctrl) : "none")} avatar {(anim.avatar != null ? anim.avatar.name : "none")}");
    var skins = anim.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>();
    float feet = root.transform.position.y;
    for (int ni = 0; ni < names.Length; ni++)
    {
        UnityEngine.AnimationClip clip = null;
        if (ctrl != null) foreach (var c in ctrl.animationClips) if (c.name == names[ni]) clip = c;
        if (clip == null) { sb.AppendLine("  " + names[ni] + ": no clip"); continue; }
        var imp = UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GetAssetPath(clip)) as UnityEditor.ModelImporter;
        float offset = imp != null && imp.clipAnimations.Length > 0 ? imp.clipAnimations[0].heightOffset : (imp != null && imp.defaultClipAnimations.Length > 0 ? imp.defaultClipAnimations[0].heightOffset : float.NaN);
        string src = imp != null ? imp.sourceAvatar != null ? imp.sourceAvatar.name : imp.avatarSetup.ToString() : "?";
        for (int pi = 0; pi < phases.Length; pi++)
        {
            var graph = UnityEngine.Playables.PlayableGraph.Create("g");
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
            var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); play.SetApplyFootIK(false);
            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
            UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * phases[pi])); graph.Evaluate(0f);
            float lowest = 99f; var baked = new System.Collections.Generic.List<UnityEngine.GameObject>();
            foreach (var s in skins) { var m = new UnityEngine.Mesh(); s.BakeMesh(m); var g = new UnityEngine.GameObject("baked");
                g.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation); g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m; g.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = s.sharedMaterials; s.enabled = false; baked.Add(g);
                foreach (var v in m.vertices) lowest = UnityEngine.Mathf.Min(lowest, g.transform.TransformPoint(v).y); }
            UnityEngine.Transform B(UnityEngine.HumanBodyBones b) => anim.GetBoneTransform(b);
            float Knee(UnityEngine.HumanBodyBones u, UnityEngine.HumanBodyBones l, UnityEngine.HumanBodyBones f) => UnityEngine.Vector3.Angle(B(l).position - B(u).position, B(f).position - B(l).position);
            float kl = Knee(UnityEngine.HumanBodyBones.LeftUpperLeg, UnityEngine.HumanBodyBones.LeftLowerLeg, UnityEngine.HumanBodyBones.LeftFoot);
            float kr = Knee(UnityEngine.HumanBodyBones.RightUpperLeg, UnityEngine.HumanBodyBones.RightLowerLeg, UnityEngine.HumanBodyBones.RightFoot);
            sb.AppendLine($"  {names[ni],-4} t={phases[pi]:0.00} lowest-feet {lowest - feet:+0.000;-0.000} hips {B(UnityEngine.HumanBodyBones.Hips).position.y - feet:0.000} knee L/R {kl:0}/{kr:0}  (heightOffset {offset}, avatar {src})");
            var fwd = root.transform.forward; var right = root.transform.right;
            var c0 = root.transform.position + UnityEngine.Vector3.up * 0.85f;
            cam.transform.position = c0 + right * 3.2f + fwd * 1.2f; cam.transform.LookAt(c0);
            cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt;
            sheet.ReadPixels(new UnityEngine.Rect(0, 0, W, W * 3 / 2), (ni * 4 + pi) * W, (1 - row) * W * 3 / 2); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
            foreach (var g in baked) UnityEngine.Object.DestroyImmediate(g); foreach (var s in skins) s.enabled = true;
            graph.Destroy();
        }
    }
    row++;
}
sheet.Apply(); System.IO.Directory.CreateDirectory("Temp/claude_shots"); System.IO.File.WriteAllBytes("Temp/claude_shots/ch2_gait.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
