// Dorothy (Oz clothes) through Walk and Run: how far the skirt reaches out to her right, and where her right hand is,
// both in her own frame (x = right, z = forward), sampled at 8 phases. Edit mode, preview scene.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Dorothy/SK_DorothyOz.fbx");
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    var anim = go.GetComponentInChildren<UnityEngine.Animator>();
    anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
    var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
    var hand = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
    foreach (var kind in new[] { "Walk", "Run" })
    {
        UnityEngine.AnimationClip clip = null;
        foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_" + kind + ".fbx"))
            if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
        var graph = UnityEngine.Playables.PlayableGraph.Create();
        var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
        var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
        play.SetApplyFootIK(false);
        UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
        float worstSkirt = 0, minHandX = 9, maxHandX = 0; var worstBands = new float[10];
        for (int i = 0; i < 8; i++)
        {
            UnityEngine.Playables.PlayableExtensions.SetTime(play, clip.length * i / 8f); graph.Evaluate();
            go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
            var m = new UnityEngine.Mesh(); smr.BakeMesh(m, true);
            float skirt = 0;
            var ua = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightUpperArm).position; var la = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightLowerArm).position; var ha = hand.position;
            float ToArm(UnityEngine.Vector3 p) { float best = 9f; foreach (var (a0, a1) in new[] { (ua, la), (la, ha), (ha, ha + (ha - la).normalized * 0.16f) }) { var ab = a1 - a0; float t = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - a0, ab) / ab.sqrMagnitude); best = UnityEngine.Mathf.Min(best, (a0 + ab * t - p).magnitude); } return best; }
            var bands = new float[10];
            foreach (var v in m.vertices)
            {
                var w = smr.transform.TransformPoint(v);
                if (w.x <= 0 || ToArm(w) < 0.08f) continue;
                int b = (int)(w.y / 0.1f); if (b >= 0 && b < 10) bands[b] = UnityEngine.Mathf.Max(bands[b], w.x);
                if (w.y > 0.3f && w.y < 0.85f) skirt = UnityEngine.Mathf.Max(skirt, w.x);
            }
            for (int b = 0; b < 10; b++) worstBands[b] = UnityEngine.Mathf.Max(worstBands[b], bands[b]);
            worstSkirt = UnityEngine.Mathf.Max(worstSkirt, skirt);
            var h = hand.position;
            minHandX = UnityEngine.Mathf.Min(minHandX, h.x); maxHandX = UnityEngine.Mathf.Max(maxHandX, h.x);
            sb.Append(kind + " " + (i / 8f).ToString("0.000") + " skirtRight=" + skirt.ToString("0.000") + " hand=" + h.ToString("0.000") + "\n");
            UnityEngine.Object.DestroyImmediate(m);
        }
        for (int b = 0; b < 10; b++) sb.Append(kind + " height " + (b * 0.1f).ToString("0.0") + "-" + (b * 0.1f + 0.1f).ToString("0.0") + " widest right " + worstBands[b].ToString("0.000") + "\n");
        sb.Append(kind + " worst skirt right=" + worstSkirt.ToString("0.000") + " handX " + minHandX.ToString("0.000") + ".." + maxHandX.ToString("0.000") + "\n");
        graph.Destroy();
    }
}
finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
