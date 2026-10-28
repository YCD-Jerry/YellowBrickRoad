// When does Dorothy's hand reach the ground in A_Dorothy_PickUp? Samples both hands every 0.05 s on SK_Dorothy.
var C = "Assets/_Project/Art/Characters/Dorothy/";
UnityEngine.AnimationClip clip = null;
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(C + "Animations/A_Dorothy_PickUpGround.fbx"))
    if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
if (clip == null) return "no clip";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var sb = new System.Text.StringBuilder($"clip {clip.name} length {clip.length:0.00}s loop={clip.isLooping}\n");
try {
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(C + "SK_Dorothy.fbx"));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    var anim = go.GetComponent<UnityEngine.Animator>();
    anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
    var graph = UnityEngine.Playables.PlayableGraph.Create("probe");
    var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", anim);
    var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
    float bestR = 9, bestL = 9, tR = 0, tL = 0;
    for (float t = 0; t <= clip.length + 0.001f; t += 0.05f) {
        UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t); graph.Evaluate(0f);
        var r = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand).position;
        var l = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftHand).position;
        var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips).position;
        if (r.y < bestR) { bestR = r.y; tR = t; }
        if (l.y < bestL) { bestL = l.y; tL = t; }
        if ((int)(t * 20 + 0.5f) % 5 == 0) sb.AppendLine($"  t={t:0.00} R y={r.y:0.00} fwd={r.z:0.00}  L y={l.y:0.00}  hips y={hips.y:0.00}");
    }
    sb.AppendLine($"lowest right hand {bestR:0.00} m at {tR:0.00}s; left {bestL:0.00} m at {tL:0.00}s");
    graph.Destroy();
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();


