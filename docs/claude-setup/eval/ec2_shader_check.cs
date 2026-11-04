if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-city-20261105/";
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
var info = "";
var shader = UnityEngine.Shader.Find("YBR/OzCityStone");
info += "shader supported " + shader.isSupported + " messages " + UnityEditor.ShaderUtil.GetShaderMessageCount(shader) + "\n";
foreach (var m in UnityEditor.ShaderUtil.GetShaderMessages(shader)) info += "  " + m.severity + " " + m.line + " " + m.message + "\n";
var marble = UnityEditor.AssetDatabase.FindAssets("City_EC_Marble t:Material");
UnityEngine.Material mat = null;
foreach (var g in marble) { mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); info += "mat " + UnityEditor.AssetDatabase.GUIDToAssetPath(g) + " shader " + mat.shader.name + "\n"; }
if (mat != null) foreach (var p in new[] { "_Lift", "_Emission", "_Glow", "_BaseColor" }) info += p + " " + mat.GetColor(p) + "\n";
if (mat != null) foreach (var p in new[] { "_FogAmount", "_Ao", "_Smoothness", "_Breakup", "_TileSize", "_GlowPower", "_Fade", "_Pale" }) info += p + " " + mat.GetFloat(p) + "\n";
var street = UnityEngine.GameObject.Find("EC2_PalacePortal");
if (street != null) foreach (var r in street.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { var c = r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.colors; info += r.name + " colours " + c.Length + "\n"; foreach (var m in r.sharedMaterials) info += "  " + m.name + " shader " + m.shader.name + " fog " + m.GetFloat("_FogAmount") + " lift " + m.GetColor("_Lift") + "\n"; }
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
string Probe(string label) {
  cam.fieldOfView = 62f; cam.transform.position = new UnityEngine.Vector3(0f, 1.7f, 12f); cam.transform.LookAt(new UnityEngine.Vector3(0f, 16f, 60f));
  var rt = new UnityEngine.RenderTexture(320, 180, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(320, 180, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 320, 180), 0, 0); tex.Apply();
  var a = tex.GetPixel(70, 90); var b = tex.GetPixel(250, 90); var d = tex.GetPixel(160, 110);
  System.IO.File.WriteAllBytes(root + "probe_" + label + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex);
  return label + " left " + a + " right " + b + " mid " + d + "\n"; }
var mats = new System.Collections.Generic.List<UnityEngine.Material>();
foreach (var g in UnityEditor.AssetDatabase.FindAssets("City_EC_ t:Material")) { var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); if (m.shader == shader) mats.Add(m); }
info += "materials " + mats.Count + "\n";
try {
  info += Probe("as_is");
  var fog = new float[mats.Count]; var lift = new UnityEngine.Color[mats.Count];
  for (int i = 0; i < mats.Count; i++) { fog[i] = mats[i].GetFloat("_FogAmount"); lift[i] = mats[i].GetColor("_Lift"); }
  foreach (var m in mats) m.SetColor("_Lift", UnityEngine.Color.black);
  info += Probe("no_lift");
  for (int i = 0; i < mats.Count; i++) { mats[i].SetColor("_Lift", lift[i]); mats[i].SetFloat("_FogAmount", 0f); }
  info += Probe("no_fog");
  for (int i = 0; i < mats.Count; i++) mats[i].SetFloat("_FogAmount", fog[i]);
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); }
System.IO.File.WriteAllText(root + "shader_check.txt", info);
return info;
