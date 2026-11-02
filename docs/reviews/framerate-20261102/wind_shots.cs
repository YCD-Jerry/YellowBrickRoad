// G-5 check, edit mode, nothing saved: fixed-time samples of the wind (_YBR_WindClock), still vs moving, and a walk toward plants to see them appear.
// Reads "<tag> <x> <z> <yaw> <walk m>" from perf/wind_args.txt; writes perf/wind/<tag>_t<N>.png, _still.png, _walk<N>.png (960x540).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = System.IO.File.ReadAllText("D:/GameDev/_eval/perf/wind_args.txt").Trim().Split(' ');
string tag = a[0]; float x = float.Parse(a[1]), z = float.Parse(a[2]), yaw = float.Parse(a[3]), walk = float.Parse(a[4]);
var dir = "D:/GameDev/_eval/perf/wind"; System.IO.Directory.CreateDirectory(dir);
var go = new UnityEngine.GameObject("WindCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>();
cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
var fwd = UnityEngine.Quaternion.Euler(0f, yaw, 0f) * UnityEngine.Vector3.forward;
void Place(float along) { var f = new UnityEngine.Vector3(x, 0f, z) + fwd * along; float y = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(f.x, 300f, f.z), UnityEngine.Vector3.down, out var h, 600f, ~(1 << 2)) ? h.point.y : 0f; go.transform.SetPositionAndRotation(new UnityEngine.Vector3(f.x, y + 1.5f, f.z), UnityEngine.Quaternion.Euler(-2f, yaw, 0f)); }
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name) { cam.targetTexture = rt; for (int i = 0; i < 3; i++) cam.Render(); var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = old; System.IO.File.WriteAllBytes(dir + "/" + tag + "_" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); }
var shader = UnityEngine.Shader.Find("YBR/OzFoliage"); string messages = "";
if (shader == null) messages = "NO SHADER"; else foreach (var m in UnityEditor.ShaderUtil.GetShaderMessages(shader)) messages += m.severity + ": " + m.message + " line " + m.line + "; ";
bool asyncWas = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false;
try {
  Place(0f);
  UnityEngine.Shader.SetGlobalFloat("_YBR_WindStill", 1f); Shot("still"); UnityEngine.Shader.SetGlobalFloat("_YBR_WindStill", 0f);
  float[] times = { 0f, 1.5f, 3f, 4.5f, 6f, 7.5f };
  for (int i = 0; i < times.Length; i++) { UnityEngine.Shader.SetGlobalFloat("_YBR_WindClock", times[i]); Shot("t" + i); }
  UnityEngine.Shader.SetGlobalFloat("_YBR_WindClock", 0f);
  for (int i = 0; i < 6 && walk > 0f; i++) { Place(walk * i / 5f); Shot("walk" + i); }
} finally {
  UnityEngine.Shader.SetGlobalFloat("_YBR_WindClock", 0f); UnityEngine.Shader.SetGlobalFloat("_YBR_WindStill", 0f);
  UnityEditor.ShaderUtil.allowAsyncCompilation = asyncWas; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(go); rt.Release(); UnityEngine.Object.DestroyImmediate(tex);
}
return "wind shots " + tag + " shader messages: [" + messages + "]";
