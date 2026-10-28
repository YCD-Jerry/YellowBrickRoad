// Does A_Dorothy_Sleep (and the Scarecrow's Fall) actually lie down after the avatar fix? Hips height and
// lowest vertex over the clip on SK_DorothyOz, edit mode.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 foreach (var (model, clipPath) in new[] {
   ("Assets/_Project/Art/Characters/Dorothy/SK_DorothyOz.fbx", "Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_Sleep.fbx"),
   ("Assets/_Project/Art/Characters/Scarecrow/SK_Scarecrow.fbx", "Assets/_Project/Art/Characters/Scarecrow/Animations/A_Scarecrow_Fall.fbx") }) {
  var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(model));
  UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
  var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
  UnityEngine.AnimationClip clip = null;
  foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(clipPath)) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
  sb.AppendLine(clipPath.Substring(clipPath.LastIndexOf('/') + 1) + " on " + model.Substring(model.LastIndexOf('/') + 1) + " len " + clip.length.ToString("0.00"));
  foreach (var p in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }) {
   var graph = UnityEngine.Playables.PlayableGraph.Create("s");
   var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
   var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
   UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
   UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * p)); graph.Evaluate(0f);
   var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
   var head = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
   sb.AppendLine($"  t={p:0.00} hipsY {hips.position.y:0.000} headY {head.position.y:0.000}");
   graph.Destroy();
  }
  UnityEngine.Object.DestroyImmediate(go);
 }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
