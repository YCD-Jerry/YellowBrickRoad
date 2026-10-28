// Em's rig in the prologue: director wiring, her controller, and where her right hand is (height above
// her feet, how far ahead) when it is lowest in OpenHatch: it should be near the floor about 0.35 m ahead.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
sb.AppendLine($"director: emAnimator={so.FindProperty("m_EmAnimator").objectReferenceValue} openHatch={so.FindProperty("m_EmOpenHatch").floatValue:0.00}s lift at {so.FindProperty("m_EmHatchLift").floatValue:0.00}s reach={so.FindProperty("m_EmHatchReach").floatValue}");
var em = UnityEngine.GameObject.Find("Environment/Kansas/Em");
var anim = em.GetComponentInChildren<UnityEngine.Animator>();
var ctrl = anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
sb.Append("controller " + UnityEditor.AssetDatabase.GetAssetPath(ctrl) + " default=" + ctrl.layers[0].stateMachine.defaultState.name + ":");
foreach (var s in ctrl.layers[0].stateMachine.states) sb.Append($" {s.state.name}={(s.state.motion ? s.state.motion.name : "-")} x{s.state.speed}");
sb.AppendLine();
var model = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(anim.gameObject);
UnityEngine.AnimationClip hatch = null;
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_PickUpGround2.fbx")) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) hatch = c;
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(model);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
    var pa = go.GetComponent<UnityEngine.Animator>(); pa.applyRootMotion = false; pa.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
    var graph = UnityEngine.Playables.PlayableGraph.Create("h");
    var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", pa);
    var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, hatch);
    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
    for (float t = 0; t <= hatch.length + 0.001f; t += 0.25f)
    {
        UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t); graph.Evaluate(0f);
        var r = pa.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand).position;
        sb.AppendLine($"  OpenHatch t={t:0.00} (x1.25 -> {t / 1.25f:0.00}s) R hand y {r.y:0.00} ahead {r.z:0.00}  hips y {pa.GetBoneTransform(UnityEngine.HumanBodyBones.Hips).position.y:0.00}");
    }
    graph.Destroy();
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
