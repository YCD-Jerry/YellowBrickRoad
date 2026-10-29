// How fast do the shared in-place Walk and Run (A_Dorothy_Walk/Run) travel on a given model? While a foot
// is planted (within 3 cm of its lowest), it slides backward relative to the hips at the travel speed.
// Averaged over both feet and the whole cycle, sampled every 1/120 s.
var C = "Assets/_Project/Art/Characters/";
var sb = new System.Text.StringBuilder();
UnityEngine.AnimationClip Clip(string path, string name) { foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (a is UnityEngine.AnimationClip c && c.name == name) return c; return null; }
var walk = Clip(C + "Dorothy/Animations/A_Dorothy_Walk.fbx", "Walk");
var run = Clip(C + "Dorothy/Animations/A_Dorothy_Run.fbx", "Run");
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
    foreach (var modelPath in new[] { C + "Henry/SK_Henry.fbx", C + "Em/SK_Em.fbx", C + "Dorothy/SK_DorothyKansas.fbx" })
    {
        var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
        var anim = go.GetComponent<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
        foreach (var clip in new[] { walk, run })
        {
            var graph = UnityEngine.Playables.PlayableGraph.Create("s");
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", anim);
            var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(false);
            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
            const float dt = 1f / 120f;
            int n = UnityEngine.Mathf.CeilToInt(clip.length / dt);
            var feet = new[] { UnityEngine.HumanBodyBones.LeftFoot, UnityEngine.HumanBodyBones.RightFoot };
            var y = new float[2, n + 1]; var z = new float[2, n + 1];
            for (int i = 0; i <= n; i++)
            {
                UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(i * dt)); graph.Evaluate(0f);
                var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips).position;
                for (int f = 0; f < 2; f++) { var p = anim.GetBoneTransform(feet[f]).position; y[f, i] = p.y; z[f, i] = p.z - hips.z; }
            }
            double sum = 0; int count = 0;
            for (int f = 0; f < 2; f++)
            {
                float low = 9; for (int i = 0; i <= n; i++) low = UnityEngine.Mathf.Min(low, y[f, i]);
                for (int i = 1; i <= n; i++)
                    if (y[f, i] < low + 0.03f && y[f, i - 1] < low + 0.03f) { sum += -(z[f, i] - z[f, i - 1]) / dt; count++; }
            }
            float h = 0; foreach (var s in go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) { }
            sb.AppendLine($"{System.IO.Path.GetFileNameWithoutExtension(modelPath)} {clip.name}: travels {(count > 0 ? sum / count : 0):0.00} m/s at 1x (cycle {clip.length:0.00}s, planted samples {count})");
            graph.Destroy();
        }
        UnityEngine.Object.DestroyImmediate(go);
    }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
