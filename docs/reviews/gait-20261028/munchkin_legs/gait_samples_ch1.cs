// Fixed-time gait samples after the X Bot T-pose avatar fix (2026-10-28): every figure that uses the Mixamo clips,
// sampled through a PlayableGraph in a preview scene (edit mode, no play mode). Per sample: knee bend L/R (0 =
// straight), toe yaw L/R against the figure's forward (+ = outward), toe pitch L/R (+ = toes down), hips height,
// lowest skinned vertex. Walk/Run symmetry: left knee at phase p against right knee at p + 1/2.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var outDir = "D:/GameDev/YellowBrickRoad/docs/reviews/gait-20261028/munchkin_legs";
System.IO.Directory.CreateDirectory(outDir);
var C = "Assets/_Project/Art/Characters/";
var figures = new (string name, string model, string clipFolder, string prefix)[] {
  ("Munchkin", C + "Munchkin/SK_Munchkin.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
  ("MunchkinElder", C + "Munchkin/SK_MunchkinElder.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
  ("MunchkinMoustache", C + "Munchkin/SK_MunchkinMoustache.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
  ("MunchkinThird", C + "Munchkin/SK_MunchkinThird.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
  ("WitchNorth", C + "Witch/SK_WitchNorth.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
  ("Dorothy", C + "Dorothy/SK_DorothyOz.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
  ("XBot (source, control)", C + "Mixamo/XBot_TPose.fbx", C + "Dorothy/Animations/", "A_Dorothy_"),
};
var kinds = new[] { "Idle", "Walk", "Run" };
var phases = new[] { 0f, 0.25f, 0.5f, 0.75f };
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
const int W = 360;
var sheet = new UnityEngine.Texture2D(W * (kinds.Length * phases.Length), W * figures.Length, UnityEngine.TextureFormat.RGB24, false);
try {
 var lightGo = new UnityEngine.GameObject("Key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
 var light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.6f; light.transform.rotation = UnityEngine.Quaternion.Euler(35, -30, 0);
 var camGo = new UnityEngine.GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
 var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(.22f, .25f, .27f); cam.fieldOfView = 32;
 var floor = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(floor, scene); floor.transform.localScale = UnityEngine.Vector3.one * 0.5f;
 var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
 for (int fi = 0; fi < figures.Length; fi++) {
  var fig = figures[fi];
  var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fig.model);
  if (prefab == null) { sb.AppendLine(fig.name + ": no model " + fig.model); continue; }
  var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
  go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
  var anim = go.GetComponentInChildren<UnityEngine.Animator>();
  anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
  var skins = go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
  UnityEngine.Transform B(UnityEngine.HumanBodyBones b) => anim.GetBoneTransform(b);
  float Knee(UnityEngine.HumanBodyBones up, UnityEngine.HumanBodyBones lo, UnityEngine.HumanBodyBones ft) {
   var u = B(up); var l = B(lo); var f = B(ft); return UnityEngine.Vector3.Angle(l.position - u.position, f.position - l.position); }
  (float yaw, float pitch) Toe(UnityEngine.HumanBodyBones ft, UnityEngine.HumanBodyBones toe, float side) {
   var f = B(ft); var t = B(toe); if (!f || !t) return (float.NaN, float.NaN);
   var d = t.position - f.position; var flat = new UnityEngine.Vector3(d.x, 0, d.z);
   float yaw = UnityEngine.Vector3.SignedAngle(go.transform.forward, flat, UnityEngine.Vector3.up) * side;  // + = outward
   float pitch = -UnityEngine.Mathf.Asin(UnityEngine.Mathf.Clamp(d.normalized.y, -1, 1)) * UnityEngine.Mathf.Rad2Deg; // + = toes down
   return (yaw, pitch); }
  float height = 0; foreach (var s in skins) height = UnityEngine.Mathf.Max(height, s.bounds.max.y);
  cam.transform.position = new UnityEngine.Vector3(height * 1.15f, height * 0.55f, height * 1.45f);
  cam.transform.LookAt(new UnityEngine.Vector3(0, height * 0.48f, 0));
  sb.AppendLine($"== {fig.name} ({fig.model.Replace(C, "")}), height {height:0.00} m, clips {fig.prefix}*");
  for (int ki = 0; ki < kinds.Length; ki++) {
   var path = fig.clipFolder + fig.prefix + kinds[ki] + ".fbx";
   UnityEngine.AnimationClip clip = null;
   foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
   if (clip == null) { sb.AppendLine("  " + kinds[ki] + ": no clip " + path); continue; }
   var kneeL = new float[phases.Length]; var kneeR = new float[phases.Length];
   for (int pi = 0; pi < phases.Length; pi++) {
    var graph = UnityEngine.Playables.PlayableGraph.Create("gait");
    var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", anim);
    var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
    play.SetApplyFootIK(false);
    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
    UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * phases[pi])); graph.Evaluate(0f);
    kneeL[pi] = Knee(UnityEngine.HumanBodyBones.LeftUpperLeg, UnityEngine.HumanBodyBones.LeftLowerLeg, UnityEngine.HumanBodyBones.LeftFoot);
    kneeR[pi] = Knee(UnityEngine.HumanBodyBones.RightUpperLeg, UnityEngine.HumanBodyBones.RightLowerLeg, UnityEngine.HumanBodyBones.RightFoot);
    var tl = Toe(UnityEngine.HumanBodyBones.LeftFoot, UnityEngine.HumanBodyBones.LeftToes, -1f);
    var tr = Toe(UnityEngine.HumanBodyBones.RightFoot, UnityEngine.HumanBodyBones.RightToes, 1f);
    float lowest = 99f; var baked = new System.Collections.Generic.List<UnityEngine.GameObject>();
    foreach (var s in skins) { var m = new UnityEngine.Mesh(); s.BakeMesh(m); var g = new UnityEngine.GameObject("baked"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
     g.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation); g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m; g.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = s.sharedMaterials; s.enabled = false; baked.Add(g);
     foreach (var v in m.vertices) lowest = UnityEngine.Mathf.Min(lowest, g.transform.TransformPoint(v).y); }
    var hips = B(UnityEngine.HumanBodyBones.Hips);
    sb.AppendLine($"  {kinds[ki],-4} t={phases[pi]:0.00}  knee L/R {kneeL[pi],5:0}/{kneeR[pi],-5:0} toeYaw L/R {tl.yaw,5:0}/{tr.yaw,-5:0} toePitch L/R {tl.pitch,5:0}/{tr.pitch,-5:0} hipsY {hips.position.y:0.000} lowest {lowest:0.000}");
    cam.Render(); var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
    sheet.ReadPixels(new UnityEngine.Rect(0, 0, W, W), (ki * phases.Length + pi) * W, (figures.Length - 1 - fi) * W); UnityEngine.RenderTexture.active = old;
    foreach (var g in baked) UnityEngine.Object.DestroyImmediate(g); foreach (var s in skins) s.enabled = true;
    graph.Destroy();
   }
   if (kinds[ki] == "Idle") {
    float d = 0; for (int i = 0; i < phases.Length; i++) d = UnityEngine.Mathf.Max(d, UnityEngine.Mathf.Abs(kneeL[i] - kneeR[i]));
    sb.AppendLine($"  Idle symmetry: max |kneeL - kneeR| = {d:0} deg");
   } else {
    float d = 0; for (int i = 0; i < phases.Length; i++) d = UnityEngine.Mathf.Max(d, UnityEngine.Mathf.Abs(kneeL[i] - kneeR[(i + 2) % phases.Length]));
    sb.AppendLine($"  {kinds[ki]} symmetry: max |kneeL(p) - kneeR(p+1/2)| = {d:0} deg");
   }
  }
  UnityEngine.Object.DestroyImmediate(go);
 }
 sheet.Apply();
 System.IO.File.WriteAllBytes(outDir + "/samples_sheet.png", UnityEngine.ImageConversion.EncodeToPNG(sheet));
 cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); UnityEngine.Object.DestroyImmediate(sheet); }
System.IO.File.WriteAllText(outDir + "/samples.txt", sb.ToString());
return sb.ToString();
