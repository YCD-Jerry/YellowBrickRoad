// The same walk at several LOD biases (2026-11-02, PC quality's lodBias 2 -> 3), edit mode only, nothing saved, bias put back. Reads
// "<tag> <x|bird> <z> <yaw> <bias> [<bias>...]" from D:/GameDev/_eval/flicker/args3.txt. Writes opt_<tag>_b<bias>/f_NN.png (960x540, 90 frames)
// and shot_<tag>_b<bias>.png (1600x900). "bird": 66 m from the Ch1 birds' tree, walking at it, on the first clear side.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = System.IO.File.ReadAllText("D:/GameDev/_eval/flicker/args3.txt").Trim().Split(' ');
string tag = a[0]; float x0 = 0f, z0 = 0f, yaw = 0f; string note = "";
if (a[1] == "bird") {
  UnityEngine.Transform far = null; foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None)) if (t.name == "BirdTreeFar") { far = t; break; }
  if (far == null) return "no BirdTreeFar";
  var lg = far.parent.GetComponent<UnityEngine.LODGroup>(); var c = lg.transform.TransformPoint(lg.localReferencePoint); var ls = lg.transform.lossyScale; float gs = lg.size * UnityEngine.Mathf.Max(ls.x, ls.y, ls.z);
  float tanH = UnityEngine.Mathf.Tan(30f * UnityEngine.Mathf.Deg2Rad); var lods = lg.GetLODs(); float model = lods[0].screenRelativeTransitionHeight;
  note = "size " + gs.ToString("0.0") + " model to " + (gs * 2f / (2f * tanH * model)).ToString("0") + " m at bias 2, " + (gs * 3f / (2f * tanH * model)).ToString("0") + " m at bias 3; ";
  var all = UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsSortMode.None); int best = int.MaxValue; float bestAng = 0f; float back = gs * 2.5f / (2f * tanH * model);
  for (int h = 0; h < 8; h++) { float ang = h * 45f; var dir = UnityEngine.Quaternion.Euler(0f, ang, 0f) * UnityEngine.Vector3.forward; var eye = c + dir * back; int hits = 0; var ray = new UnityEngine.Ray(eye, -dir);
    foreach (var g in all) { if (g == lg) continue; var gc = g.transform.TransformPoint(g.localReferencePoint); var gl = g.transform.lossyScale; float r = g.size * gl.y * 0.35f; if (r > 1.2f && UnityEngine.Vector3.Cross(ray.direction, gc - eye).magnitude < r && UnityEngine.Vector3.Dot(gc - eye, ray.direction) > 0f && UnityEngine.Vector3.Dot(gc - eye, ray.direction) < back) hits++; }
    if (hits < best) { best = hits; bestAng = ang; } }
  var bd = UnityEngine.Quaternion.Euler(0f, bestAng, 0f) * UnityEngine.Vector3.forward; var be = c + bd * back; x0 = be.x; z0 = be.z; yaw = bestAng + 180f; note += "tree centre " + c.x.ToString("0") + "," + c.y.ToString("0") + "," + c.z.ToString("0") + " side " + bestAng + " back " + back.ToString("0") + " m, " + best + " trees in line";
  foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) if (!r.transform.IsChildOf(lg.transform)) r.enabled = false;   // the tree alone; the job reopens the scene unsaved
} else { x0 = float.Parse(a[1]); z0 = float.Parse(a[2]); yaw = float.Parse(a[3]); }
float biasWas = UnityEngine.QualitySettings.lodBias; var fwd = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward;
UnityEngine.Vector3 Eye(float along) { var flat = new UnityEngine.Vector3(x0, 0f, z0) + fwd * along; float y = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(flat.x, 300f, flat.z), UnityEngine.Vector3.down, out var hit, 600f, ~(1 << 2)) ? hit.point.y : 0f; return new UnityEngine.Vector3(flat.x, y + 1.3f, flat.z); }
try {
  for (int m = 4; m < a.Length; m++) {
    UnityEngine.QualitySettings.lodBias = float.Parse(a[m]);
    var folder = "D:/GameDev/_eval/flicker/opt_" + tag + "_b" + a[m]; System.IO.Directory.CreateDirectory(folder);
    var go = new UnityEngine.GameObject("FlickerCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
    var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
    void Shot(int w, int h, string path) { var rt = new UnityEngine.RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render(); var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, w, h), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = old; cam.targetTexture = null; System.IO.File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(tex)); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); }
    try {
      cam.transform.SetPositionAndRotation(Eye(0f), UnityEngine.Quaternion.Euler(-4f, yaw, 0f)); for (int w = 0; w < 12; w++) { Shot(960, 540, folder + "/warm.png"); System.Threading.Thread.Sleep(33); }   // the first renders of a run come out differently
      for (int i = 0; i < 90; i++) { cam.transform.SetPositionAndRotation(Eye(0.06f * i), UnityEngine.Quaternion.Euler(-4f, yaw, 0f)); Shot(960, 540, folder + "/f_" + i.ToString("00") + ".png"); System.Threading.Thread.Sleep(33); }
      cam.transform.SetPositionAndRotation(Eye(0f), UnityEngine.Quaternion.Euler(-4f, yaw, 0f)); Shot(1600, 900, "D:/GameDev/_eval/flicker/shot_" + tag + "_b" + a[m] + ".png");
    } finally { UnityEngine.Object.DestroyImmediate(go); }
  }
} finally { UnityEngine.QualitySettings.lodBias = biasWas; }
return "walks done " + tag + " " + note;
