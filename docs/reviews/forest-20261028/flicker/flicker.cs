// Forest flicker check (the commander, 2026-10-30): 30 frames from one camera standing still, then 30 frames
// walking up the road (0.12 m a frame, about a walk at 30 fps, 33 ms apart in real time so LOD fades can run).
// Reads "<chapter> <tag> <x> <z> <yaw>" from D:/GameDev/_eval/flicker/args.txt; writes frames to
// D:/GameDev/_eval/flicker/<chapter>_<tag>/{still,walk}_NN.png.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = System.IO.File.ReadAllText("D:/GameDev/_eval/flicker/args.txt").Trim().Split(' ');
string chapter = a[0], tag = a[1];
float x0 = float.Parse(a[2]), z0 = float.Parse(a[3]), yaw = float.Parse(a[4]);
string mode = a.Length > 5 ? a[5] : "normal";   // diagnostics: noshadow, lod0, nopost (nothing saved; undone after)
var folder = $"D:/GameDev/_eval/flicker/{chapter}_{tag}";
System.IO.Directory.CreateDirectory(folder);
var camGo = new UnityEngine.GameObject("FlickerCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
var camData = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
camData.renderPostProcessing = mode != "nopost";
if (mode == "smaa") { camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; camData.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High; }
if (mode == "fxaa") camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
if (mode == "taa") camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.TemporalAntiAliasing;
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
int msaaWas = urp != null ? urp.msaaSampleCount : 1;
if (mode == "msaa" && urp != null) urp.msaaSampleCount = 4;
var shadowed = new System.Collections.Generic.List<(UnityEngine.Renderer r, UnityEngine.Rendering.ShadowCastingMode m)>();
if (mode == "noshadow")
  foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { shadowed.Add((r, r.shadowCastingMode)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
float bias = UnityEngine.QualitySettings.lodBias;
if (mode == "lod0") UnityEngine.QualitySettings.lodBias = 100f;
var rt = new UnityEngine.RenderTexture(960, 540, 24); if (mode == "msaa") rt.antiAliasing = 4; cam.allowMSAA = mode == "msaa"; cam.targetTexture = rt;
var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false);
var fwd = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward;
void Shot(UnityEngine.Vector3 flat, string name) {
  var top = new UnityEngine.Vector3(flat.x, 300f, flat.z);
  float y = UnityEngine.Physics.Raycast(top, UnityEngine.Vector3.down, out var hit, 600f, ~(1 << 2)) ? hit.point.y : 0f;
  cam.transform.SetPositionAndRotation(new UnityEngine.Vector3(flat.x, y + 1.3f, flat.z), UnityEngine.Quaternion.Euler(-4f, yaw, 0f));
  cam.Render();
  var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
  tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply();
  UnityEngine.RenderTexture.active = old;
  System.IO.File.WriteAllBytes($"{folder}/{name}.png", UnityEngine.ImageConversion.EncodeToPNG(tex));
  System.Threading.Thread.Sleep(33);
}
try {
  var start = new UnityEngine.Vector3(x0, 0f, z0);
  Shot(start, "warm"); Shot(start, "warm");
  for (int i = 0; i < 30; i++) Shot(start, $"still_{i:00}");
  for (int i = 0; i < 30; i++) Shot(start + fwd * (0.12f * i), $"walk_{i:00}");
} finally { if (urp != null) urp.msaaSampleCount = msaaWas; UnityEngine.QualitySettings.lodBias = bias; foreach (var (r, m) in shadowed) r.shadowCastingMode = m; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(camGo); }
return $"{folder} | scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}";
