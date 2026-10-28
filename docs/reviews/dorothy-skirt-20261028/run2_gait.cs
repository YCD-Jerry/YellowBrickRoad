// Dorothy's locomotion clips on SK_Dorothy in a preview scene, no controller: per clip, 120 fixed samples over one
// loop at rate 1. Native travel speed = mean horizontal speed of the planted foot (the lower one, within 3 cm of
// its lowest) sliding backwards; rate for a threshold = threshold / native. Phase: which foot is ahead (along +z,
// her facing) at normalized time 0, and when each foot is lowest, so the 1D blend can be kept in step.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Dorothy/SK_Dorothy.fbx"));
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
 var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
 var lf = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftFoot); var rf = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightFoot);
 foreach (var cn in new[] { "Walk", "Run", "Run2", "Run3" }) {
  UnityEngine.AnimationClip clip = null;
  foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath($"Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_{cn}.fbx")) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
  if (clip == null) { sb.AppendLine(cn + ": no clip"); continue; }
  const int N = 120;
  var L = new UnityEngine.Vector3[N]; var R = new UnityEngine.Vector3[N];
  var graph = UnityEngine.Playables.PlayableGraph.Create("gait");
  var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
  var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); play.SetApplyFootIK(false);
  UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
  for (int i = 0; i < N; i++) {
   UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * i / N)); graph.Evaluate(0f);
   L[i] = lf.position; R[i] = rf.position;
  }
  graph.Destroy();
  float dt = clip.length / N;
  float minL = float.MaxValue, minR = float.MaxValue; int iL = 0, iR = 0;
  for (int i = 0; i < N; i++) { if (L[i].y < minL) { minL = L[i].y; iL = i; } if (R[i].y < minR) { minR = R[i].y; iR = i; } }
  // As clip_native_speed.cs: the lower foot within 3 cm of the lowest any foot gets; median backward speed.
  float floor = UnityEngine.Mathf.Min(minL, minR);
  var backs = new System.Collections.Generic.List<float>();
  for (int i = 0; i < N; i++) {
   int j = (i + 1) % N;
   var P = L[i].y <= R[i].y ? L : R;
   if (P[i].y - floor >= 0.03f) continue;
   backs.Add(-(P[j].z - P[i].z) / dt);
  }
  backs.Sort();
  int n = backs.Count;
  float native = n > 0 ? backs[n / 2] : 0;
  sb.AppendLine($"{cn}: len {clip.length:0.00}s, native {native:0.00} m/s (planted-foot samples {n}/{2 * N}), left foot ahead at t=0: {L[0].z > R[0].z}, left lowest at {iL / (float)N:0.00}, right lowest at {iR / (float)N:0.00}, highest ankle {UnityEngine.Mathf.Max(maxY(L), maxY(R)):0.00} m");
 }
 float maxY(UnityEngine.Vector3[] P) { float m = -9; foreach (var p in P) m = UnityEngine.Mathf.Max(m, p.y); return m; }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
