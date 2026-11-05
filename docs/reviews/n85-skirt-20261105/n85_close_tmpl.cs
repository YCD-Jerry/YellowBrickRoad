// N-85 (2026-11-05): does a leg really cross the cloth? The older ray test (dorothy_skirt_check) calls a leg "poking" whenever
// the cloth lies between the body's axis and the leg, which is true of every leg under a lifted skirt. Here: bake the mesh, and
// count the leg's mesh edges that actually pass through a cloth triangle (a uniform grid keeps it fast). Sheets at fixed times,
// double-sided cloth on a floor. Edit mode only, preview scene.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var modelPath = "Assets/_Project/Art/Characters/Dorothy/@MODEL@.fbx";
var texPath = "Assets/_Project/Art/Characters/Dorothy/Textures/@TEX@";
var outPng = "D:/GameDev/YellowBrickRoad/docs/reviews/n85-skirt-20261105/close_@TAG@.png";
var clipNames = new[] { "Walk", "Run", "PickUp", "PickUpGround2", "KneelDown", "ReachLoop", "PullUp", "RideLion" };
const int times = 4, W = 300, H = 400;
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath));
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
 var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
 var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
 var spring = anim.gameObject.AddComponent<YBR.Gameplay.SkirtSpring>(); spring.Init();
 var mat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
 mat.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath)); mat.SetFloat("_Smoothness", 0.15f); mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true;
 smr.sharedMaterial = mat;
 var bones = smr.bones; var bw = smr.sharedMesh.boneWeights; var tris = smr.sharedMesh.triangles;
 int chainBones = 0; foreach (var b in bones) if (b != null && b.name.StartsWith("Skirt_C")) chainBones++;
 sb.AppendLine($"{modelPath}: {bones.Length} skinned bones, {chainBones} chain bones");
 float Cloth(UnityEngine.BoneWeight b) { float s = 0; if (bones[b.boneIndex0].name.StartsWith("Skirt_")) s += b.weight0; if (bones[b.boneIndex1].name.StartsWith("Skirt_")) s += b.weight1; if (bones[b.boneIndex2].name.StartsWith("Skirt_")) s += b.weight2; if (bones[b.boneIndex3].name.StartsWith("Skirt_")) s += b.weight3; return s; }
 var isCloth = new bool[bw.Length]; var isLeg = new bool[bw.Length]; int nc = 0, nl = 0;
 for (int i = 0; i < bw.Length; i++) {
  isCloth[i] = Cloth(bw[i]) > 0.2f; if (isCloth[i]) { nc++; continue; }
  var d = bones[bw[i].boneIndex0].name; isLeg[i] = d.Contains("UpLeg") || d.Contains("LeftLeg") || d.Contains("RightLeg") || d.Contains("Foot") || d.Contains("Toe"); if (isLeg[i]) nl++;
 }
 var clothTris = new System.Collections.Generic.List<int>(); var legEdges = new System.Collections.Generic.HashSet<long>();
 for (int t = 0; t < tris.Length; t += 3) {
  int a = tris[t], b = tris[t + 1], c = tris[t + 2];
  if (isCloth[a] && isCloth[b] && isCloth[c]) { clothTris.Add(a); clothTris.Add(b); clothTris.Add(c); }
  if (isLeg[a] && isLeg[b] && isLeg[c]) foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) }) legEdges.Add(((long)System.Math.Min(p, q) << 32) | (uint)System.Math.Max(p, q));
 }
 sb.AppendLine($"cloth verts {nc}, cloth tris {clothTris.Count / 3}, leg verts {nl}, leg edges {legEdges.Count}");
 if (clothTris.Count == 0 || legEdges.Count == 0) throw new System.Exception("nothing to test: the check would pass by itself");
 var floor = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(floor, scene); floor.transform.rotation = UnityEngine.Quaternion.Euler(90, 0, 0); floor.transform.localScale = new UnityEngine.Vector3(20, 20, 1);
 var floorMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); floorMat.SetColor("_BaseColor", new UnityEngine.Color(.38f, .36f, .32f)); floor.GetComponent<UnityEngine.Renderer>().sharedMaterial = floorMat;
 var lightGo = new UnityEngine.GameObject("Key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
 var light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.6f; light.transform.rotation = UnityEngine.Quaternion.Euler(40, -30, 0);
 var camGo = new UnityEngine.GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
 var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(.62f, .64f, .66f); cam.fieldOfView = 20;
 var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
 var views = new[] { new UnityEngine.Vector3(1.3f, 0.85f, 2.6f), new UnityEngine.Vector3(-1.3f, 0.85f, -2.6f) };
 var sheet = new UnityEngine.Texture2D(W * times * 2, H * clipNames.Length, UnityEngine.TextureFormat.RGB24, false);
 int row = 0, total = 0;
 float Cross(UnityEngine.Vector3 o, UnityEngine.Vector3 e, UnityEngine.Vector3 a, UnityEngine.Vector3 b, UnityEngine.Vector3 c) {
  var e1 = b - a; var e2 = c - a; var pv = UnityEngine.Vector3.Cross(e, e2); float det = UnityEngine.Vector3.Dot(e1, pv); if (UnityEngine.Mathf.Abs(det) < 1e-10f) return -1; float inv = 1f / det; var tv = o - a; float u = UnityEngine.Vector3.Dot(tv, pv) * inv; if (u < 0 || u > 1) return -1;
  var qv = UnityEngine.Vector3.Cross(tv, e1); float v = UnityEngine.Vector3.Dot(e, qv) * inv; if (v < 0 || u + v > 1) return -1; float t = UnityEngine.Vector3.Dot(e2, qv) * inv; return t >= 0 && t <= 1 ? t : -1; }
 foreach (var cn in clipNames) {
  var path = cn == "RideLion" ? "Assets/_Project/Art/Characters/Mixamo/A_RideLion.anim" : "Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_" + cn + ".fbx";
  UnityEngine.AnimationClip clip = null;
  foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
  if (clip == null) throw new System.Exception("no clip " + cn);
  var line = new System.Text.StringBuilder($"{cn,-15}"); int clipCross = 0; float lowest = 9f;
  for (int f = 0; f < times; f++) {
   var graph = UnityEngine.Playables.PlayableGraph.Create("skirt");
   var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
   var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); play.SetApplyFootIK(false);
   UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
   UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * (f + 0.5f) / times)); graph.Evaluate(0f);
   // Standing on the floor: lowest foot at 0, as the game's feet are.
   float footY = 9f; foreach (var fb in new[] { UnityEngine.HumanBodyBones.LeftFoot, UnityEngine.HumanBodyBones.RightFoot, UnityEngine.HumanBodyBones.LeftToes, UnityEngine.HumanBodyBones.RightToes, UnityEngine.HumanBodyBones.LeftLowerLeg, UnityEngine.HumanBodyBones.RightLowerLeg }) footY = UnityEngine.Mathf.Min(footY, anim.GetBoneTransform(fb).position.y);
   spring.Settle();
   var m = new UnityEngine.Mesh(); smr.BakeMesh(m); var pv = m.vertices;
   var wp = new UnityEngine.Vector3[pv.Length]; for (int i = 0; i < pv.Length; i++) { wp[i] = smr.transform.position + smr.transform.rotation * pv[i]; if (isCloth[i]) lowest = UnityEngine.Mathf.Min(lowest, wp[i].y); }
   const float cell = 0.08f; var grid = new System.Collections.Generic.Dictionary<long, System.Collections.Generic.List<int>>();
   long Key(int x, int y, int z) => ((long)(x + 512) << 20) | ((long)(y + 512) << 10) | (long)(z + 512);
   for (int t = 0; t < clothTris.Count; t += 3) {
    var A = wp[clothTris[t]]; var B = wp[clothTris[t + 1]]; var C = wp[clothTris[t + 2]];
    var lo = UnityEngine.Vector3.Min(A, UnityEngine.Vector3.Min(B, C)); var hi = UnityEngine.Vector3.Max(A, UnityEngine.Vector3.Max(B, C));
    for (int x = UnityEngine.Mathf.FloorToInt(lo.x / cell); x <= UnityEngine.Mathf.FloorToInt(hi.x / cell); x++) for (int y = UnityEngine.Mathf.FloorToInt(lo.y / cell); y <= UnityEngine.Mathf.FloorToInt(hi.y / cell); y++) for (int z = UnityEngine.Mathf.FloorToInt(lo.z / cell); z <= UnityEngine.Mathf.FloorToInt(hi.z / cell); z++) {
     var k = Key(x, y, z); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new System.Collections.Generic.List<int>(); l.Add(t); }
   }
   int crossing = 0;
   foreach (var ek in legEdges) {
    var P = wp[(int)(ek >> 32)]; var Q = wp[(int)(ek & 0xffffffffL)]; bool hit = false;
    var mid = (P + Q) * 0.5f; int gx = UnityEngine.Mathf.FloorToInt(mid.x / cell), gy = UnityEngine.Mathf.FloorToInt(mid.y / cell), gz = UnityEngine.Mathf.FloorToInt(mid.z / cell);
    for (int x = gx - 1; x <= gx + 1 && !hit; x++) for (int y = gy - 1; y <= gy + 1 && !hit; y++) for (int z = gz - 1; z <= gz + 1 && !hit; z++)
     if (grid.TryGetValue(Key(x, y, z), out var l)) foreach (var t in l) if (Cross(P, Q - P, wp[clothTris[t]], wp[clothTris[t + 1]], wp[clothTris[t + 2]]) >= 0) { hit = true; break; }
    if (hit) crossing++;
   }
   clipCross += crossing; line.Append($" {crossing}");
   var g2 = new UnityEngine.GameObject("baked"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g2, scene);
   g2.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation); g2.AddComponent<UnityEngine.MeshFilter>().sharedMesh = m; g2.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = mat; smr.enabled = false;
   floor.transform.position = new UnityEngine.Vector3(0, footY - 0.04f, 0);
   for (int vi = 0; vi < 2; vi++) {
    cam.transform.position = views[vi] + new UnityEngine.Vector3(0, footY, 0); cam.transform.LookAt(new UnityEngine.Vector3(0, footY + 0.55f, 0)); cam.Render();
    var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
    sheet.ReadPixels(new UnityEngine.Rect(0, 0, W, H), (f * 2 + vi) * W, (clipNames.Length - 1 - row) * H); UnityEngine.RenderTexture.active = old;
   }
   UnityEngine.Object.DestroyImmediate(g2); UnityEngine.Object.DestroyImmediate(m); smr.enabled = true;
   graph.Destroy();
  }
  line.Append($"  -> {clipCross} leg edges through the cloth over {times} times; cloth's lowest {lowest * 100:0.0} cm"); sb.AppendLine(line.ToString()); total += clipCross; row++;
 }
 sheet.Apply(); System.IO.File.WriteAllBytes(outPng, UnityEngine.ImageConversion.EncodeToPNG(sheet)); UnityEngine.Object.DestroyImmediate(sheet);
 sb.AppendLine($"TOTAL {total}");
 cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(mat); UnityEngine.Object.DestroyImmediate(floorMat);
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
System.IO.File.WriteAllText(outPng.Replace(".png", ".txt"), sb.ToString());
return sb.ToString();
