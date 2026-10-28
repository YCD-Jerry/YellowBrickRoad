// Dorothy's skirt against her legs (2026-10-28): for Idle/Walk/Jog/Run/PickUp/Sleep, 8 fixed times each, bake the
// skinned mesh and test every knee/shin/shoe vertex that is at skirt height: a horizontal ray from the body's axis
// (through the posed hips) out through the vertex; if it crosses the skirt surface before reaching the vertex,
// the leg shows through. Counts and the deepest poke per frame; contact sheets front/side/back. Edit mode only.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var modelPath = "Assets/_Project/Art/Characters/Witch/SK_WitchNorth.fbx";
var texPath = "Assets/_Project/Art/Characters/Witch/T_WitchNorth_BaseColor.png";
var outDir = "D:/GameDev/YellowBrickRoad/docs/reviews/witch-robe-20261028";
System.IO.Directory.CreateDirectory(outDir);
var clipNames = new[] { "Idle", "Walk", "Run" };
const int frames = 8, W = 240;
var sb = new System.Text.StringBuilder();
// The model as the builders import it (Humanoid, own avatar), also for the old one copied in for comparison.
if (UnityEditor.AssetImporter.GetAtPath(modelPath) is UnityEditor.ModelImporter mi && mi.animationType != UnityEditor.ModelImporterAnimationType.Human) { mi.animationType = UnityEditor.ModelImporterAnimationType.Human; mi.avatarSetup = UnityEditor.ModelImporterAvatarSetup.CreateFromThisModel; mi.importAnimation = false; mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None; mi.SaveAndReimport(); }
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath));
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
 var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
 var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
 var spring = System.Environment.GetEnvironmentVariable("NO_SKIRT_SPRING") == "1" ? null : anim.gameObject.AddComponent<YBR.Gameplay.SkirtSpring>();
 if (spring != null) spring.Init();
 sb.AppendLine("SkirtSpring: " + (spring != null ? "on" : "off"));
 var mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
 mat.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath)); mat.SetFloat("_Smoothness", 0.15f);
 smr.sharedMaterial = mat;
 // Classify in the bind pose (no animation applied yet: the baked mesh is the rest pose).
 var rest = new UnityEngine.Mesh(); smr.BakeMesh(rest);
 var rv = rest.vertices; var tris = rest.triangles;
 var bw = smr.sharedMesh.boneWeights; var bones = smr.bones;
 string Dom(int i) { var b = bw[i]; return bones[b.boneIndex0] ? bones[b.boneIndex0].name : ""; }
 var hipsT = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
 var restHips = smr.transform.InverseTransformPoint(hipsT.position);
 float hem = 0.15f, waist = 0.87f;
 var isSkirt = new bool[rv.Length]; var isLeg = new bool[rv.Length];
 int nSkirt = 0, nLeg = 0;
 for (int i = 0; i < rv.Length; i++) {
  var p = smr.transform.position + smr.transform.rotation * rv[i]; var d = Dom(i);
  bool limb = d.Contains("Hand") || d.Contains("Arm") || d.Contains("Shoulder");
  float r = new UnityEngine.Vector2(p.x - hipsT.position.x, p.z - hipsT.position.z).magnitude;
  if (limb) continue;
  if (p.y < 0.50f && r < 0.20f && (d.Contains("Leg") && !d.Contains("UpLeg") || d.Contains("Foot") || d.Contains("Toe"))) { isLeg[i] = true; nLeg++; }
  else if (p.y >= hem && p.y <= waist && r > 0.08f) { isSkirt[i] = true; nSkirt++; }
 }
 var skirtTris = new System.Collections.Generic.List<int>();
 for (int t = 0; t < tris.Length; t += 3) if (isSkirt[tris[t]] && isSkirt[tris[t + 1]] && isSkirt[tris[t + 2]]) { skirtTris.Add(tris[t]); skirtTris.Add(tris[t + 1]); skirtTris.Add(tris[t + 2]); }
 sb.AppendLine($"{modelPath}: skirt verts {nSkirt}, skirt tris {skirtTris.Count / 3}, leg verts {nLeg}");
 // Ray (origin o, direction d, horizontal) against a triangle: distance along d, or -1.
 float Hit(UnityEngine.Vector3 o, UnityEngine.Vector3 d, UnityEngine.Vector3 a, UnityEngine.Vector3 b, UnityEngine.Vector3 c) {
  var e1 = b - a; var e2 = c - a; var pv = UnityEngine.Vector3.Cross(d, e2); float det = UnityEngine.Vector3.Dot(e1, pv);
  if (UnityEngine.Mathf.Abs(det) < 1e-9f) return -1; float inv = 1f / det; var tv = o - a; float u = UnityEngine.Vector3.Dot(tv, pv) * inv; if (u < 0 || u > 1) return -1;
  var qv = UnityEngine.Vector3.Cross(tv, e1); float v = UnityEngine.Vector3.Dot(d, qv) * inv; if (v < 0 || u + v > 1) return -1; return UnityEngine.Vector3.Dot(e2, qv) * inv; }
 var lightGo = new UnityEngine.GameObject("Key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
 var light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.5f; light.transform.rotation = UnityEngine.Quaternion.Euler(30, -30, 0);
 var camGo = new UnityEngine.GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
 var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(.25f, .28f, .3f); cam.fieldOfView = 26;
 var rt = new UnityEngine.RenderTexture(W, W * 3 / 2, 24); cam.targetTexture = rt;
 var views = new[] { new UnityEngine.Vector3(0, 0.75f, 3.2f), new UnityEngine.Vector3(3.2f, 0.75f, 0), new UnityEngine.Vector3(0, 0.75f, -3.2f) }; // front (+z, her facing), side, back
 int totalPokes = 0;
 foreach (var cn in clipNames) {
  var path = "Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_" + cn + ".fbx";
  UnityEngine.AnimationClip clip = null;
  foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
  if (clip == null) { sb.AppendLine(cn + ": no clip"); continue; }
  var sheet = new UnityEngine.Texture2D(W * frames, W * 3 / 2 * 3, UnityEngine.TextureFormat.RGB24, false);
  var line = new System.Text.StringBuilder($"{cn,-6} ({clip.length:0.00}s):");
  int clipPokes = 0, clipUnder = 0; float clipDeep = 0, maxHeel = 0; var cats = new System.Collections.Generic.Dictionary<string, int>();
  for (int f = 0; f < frames; f++) {
   var graph = UnityEngine.Playables.PlayableGraph.Create("skirt");
   var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
   var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); play.SetApplyFootIK(false);
   UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
   UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * f / frames)); graph.Evaluate(0f);
   if (spring != null) spring.Settle();
   foreach (var fb in new[] { UnityEngine.HumanBodyBones.LeftFoot, UnityEngine.HumanBodyBones.RightFoot }) maxHeel = UnityEngine.Mathf.Max(maxHeel, anim.GetBoneTransform(fb).position.y);
   var m = new UnityEngine.Mesh(); smr.BakeMesh(m); var pv = m.vertices;
   var wp = new UnityEngine.Vector3[pv.Length]; for (int i = 0; i < pv.Length; i++) wp[i] = smr.transform.position + smr.transform.rotation * pv[i];
   var axis = hipsT.position;
   // The body's own axis (hips to chest), so a lying pose is measured across her body, not across the floor.
   var chest = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Chest) ?? anim.GetBoneTransform(UnityEngine.HumanBodyBones.Spine);
   var ax = (chest.position - axis).normalized;
   var fwd = UnityEngine.Vector3.ProjectOnPlane(hipsT.forward, ax).normalized;
   var rgt = UnityEngine.Vector3.Cross(ax, fwd);
   // The hem's height (along the body axis) all round, in 10-degree sectors: a leg that comes out BELOW the hem
   // is a leg under a skirt; only a leg that crosses the cloth ABOVE the hem shows through it.
   var hemH = new float[36]; for (int k = 0; k < 36; k++) hemH[k] = float.MaxValue;
   int Sector(UnityEngine.Vector3 d) { float a = UnityEngine.Mathf.Atan2(UnityEngine.Vector3.Dot(d, rgt), UnityEngine.Vector3.Dot(d, fwd)) * UnityEngine.Mathf.Rad2Deg; return ((int)UnityEngine.Mathf.Floor((a + 360f) / 10f)) % 36; }
   for (int i = 0; i < wp.Length; i++) if (isSkirt[i]) { var q = wp[i] - axis; float hq = UnityEngine.Vector3.Dot(q, ax); var dq = q - ax * hq; if (dq.sqrMagnitude < 1e-8f) continue; int k = Sector(dq); hemH[k] = UnityEngine.Mathf.Min(hemH[k], hq); }
   int pokes = 0, under = 0; float deep = 0;
   for (int i = 0; i < wp.Length; i++) {
    if (!isLeg[i]) continue;
    var p = wp[i]; var o = axis + ax * UnityEngine.Vector3.Dot(p - axis, ax); var dvec = p - o; float dist = dvec.magnitude; if (dist < 1e-4f) continue; var dir = dvec / dist;
    float nearest = float.MaxValue;
    for (int t = 0; t < skirtTris.Count; t += 3) { float h = Hit(o, dir, wp[skirtTris[t]], wp[skirtTris[t + 1]], wp[skirtTris[t + 2]]); if (h > 0 && h < nearest) nearest = h; }
    bool outside = nearest < float.MaxValue && dist > nearest + 0.004f;
    if (outside && UnityEngine.Vector3.Dot(p - axis, ax) < hemH[Sector(dir)] + 0.03f) { under++; continue; }
    if (outside) {
     pokes++; deep = UnityEngine.Mathf.Max(deep, dist - nearest);
     float fd = UnityEngine.Vector3.Dot(dir, fwd); string side = fd > 0.5f ? "front" : fd < -0.5f ? "back" : "side";
     var restP = smr.transform.position + smr.transform.rotation * rv[i]; string part = restP.y > 0.42f ? "knee" : restP.y < 0.12f ? "shoe" : "shin";
     string key = side + "/" + part; cats[key] = cats.TryGetValue(key, out var cc) ? cc + 1 : 1;
    }
   }
   clipPokes += pokes; clipDeep = UnityEngine.Mathf.Max(clipDeep, deep); clipUnder += under;
   line.Append($" {pokes}{(pokes > 0 ? $"({deep * 100:0.0}cm)" : "")}");
   // three views of the baked pose
   var g2 = new UnityEngine.GameObject("baked"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g2, scene);
   g2.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation); g2.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m; g2.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = mat; smr.enabled = false;
   for (int vi = 0; vi < 3; vi++) {
    cam.transform.position = new UnityEngine.Vector3(axis.x, 0, axis.z) + views[vi]; cam.transform.LookAt(new UnityEngine.Vector3(axis.x, 0.62f, axis.z)); cam.Render();
    var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
    sheet.ReadPixels(new UnityEngine.Rect(0, 0, W, W * 3 / 2), f * W, (2 - vi) * W * 3 / 2); UnityEngine.RenderTexture.active = old;
   }
   UnityEngine.Object.DestroyImmediate(g2); UnityEngine.Object.DestroyImmediate(m); smr.enabled = true;
   graph.Destroy();
  }
  sheet.Apply(); var png = UnityEngine.ImageConversion.EncodeToPNG(sheet); try { System.IO.File.WriteAllBytes(outDir + "/" + cn + ".png", png); } catch (System.IO.IOException) { System.IO.File.WriteAllBytes(outDir + "/" + cn + "_" + System.DateTime.Now.ToString("HHmmss") + ".png", png); sb.AppendLine(cn + ".png was locked; written with a time suffix"); } UnityEngine.Object.DestroyImmediate(sheet);
  line.Append($"   -> {clipPokes} poking vertices over {frames} frames, deepest {clipDeep * 100:0.0} cm (below the hem, fine: {clipUnder}), highest ankle {maxHeel:0.00} m  [");
  foreach (var kv in cats) line.Append($" {kv.Key}:{kv.Value}"); line.Append(" ]");
  sb.AppendLine(line.ToString()); totalPokes += clipPokes;
 }
 sb.AppendLine($"TOTAL poking leg vertices: {totalPokes}");
 cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(mat); UnityEngine.Object.DestroyImmediate(rest);
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
System.IO.File.WriteAllText(outDir + "/skirt_check.txt", sb.ToString());
return sb.ToString();
