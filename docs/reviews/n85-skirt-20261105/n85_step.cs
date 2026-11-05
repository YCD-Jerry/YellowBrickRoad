// N-85: the spring's running path (what LateUpdate calls), 240 fixed steps of Walk then KneelDown, in a preview scene: no NaN, the cloth settles, and what it costs.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 foreach (var model in new[] { "SK_DorothyKansas", "SK_DorothyOz" }) {
  var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Dorothy/" + model + ".fbx"));
  UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
  var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
  var spring = anim.gameObject.AddComponent<YBR.Gameplay.SkirtSpring>(); spring.Init();
  var guardAdded = YBR.Gameplay.SkirtSpring.HasSkirt(anim.transform);
  var step = typeof(YBR.Gameplay.SkirtSpring).GetMethod("Step", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
  if (step == null) throw new System.Exception("no Step");
  var bones = new System.Collections.Generic.List<UnityEngine.Transform>();
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>()) if (t.name.StartsWith("Skirt_C")) bones.Add(t);
  if (bones.Count != 64) throw new System.Exception("chain bones " + bones.Count);
  foreach (var cn in new[] { "Walk", "KneelDown" }) {
   UnityEngine.AnimationClip clip = null;
   foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_" + cn + ".fbx")) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
   var graph = UnityEngine.Playables.PlayableGraph.Create("s");
   var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
   var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
   UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
   long ticks = 0; int bad = 0; float maxJump = 0f; var last = new UnityEngine.Vector3[64];
   int frames = (int)(clip.length * 60f); int worstF = 0; for (int f = 0; f < frames; f++) {
    UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(f / 60f)); graph.Evaluate(0f);
    var w = System.Diagnostics.Stopwatch.StartNew(); step.Invoke(spring, new object[] { 1f / 60f, false }); w.Stop(); ticks += w.ElapsedTicks;
    for (int i = 0; i < 64; i++) { var p = bones[i].position; if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) bad++; if (f > 0 && (p - last[i]).magnitude > maxJump) { maxJump = (p - last[i]).magnitude; worstF = f; } last[i] = p; }
   }
   graph.Destroy();
   sb.AppendLine($"{model} {cn}: NaN {bad}, biggest joint move in one frame {maxJump * 100:0.0} cm, {ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / frames:0.000} ms a step, worst at frame {worstF} of {frames}");
  }
  sb.AppendLine($"  HasSkirt {guardAdded}, WaistY {spring.WaistY:0.000}, ExtraRadius front at 30 cm {spring.ExtraRadius(go.transform.forward, 0.3f):0.000}");
  UnityEngine.Object.DestroyImmediate(go);
 }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
