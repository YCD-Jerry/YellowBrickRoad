// N-290: in the World scene with Chapter 4's tile, Mobile tier, from the first gulf: the trees over it are missing (PC has them). One thing
// changed at a time, the bark pixels counted: sun shadows off, fog off, LOD cross-fade off, shadow distance 200, cascades 4, every LOD forced to 0.
// Everything is put back. Stops after 150 s.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var started = System.DateTime.Now; bool Late() => (System.DateTime.Now - started).TotalSeconds > 150;
var sb = new System.Text.StringBuilder();
int keep = UnityEngine.QualitySettings.GetQualityLevel();
var world = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var tile = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEditor.SceneManagement.EditorSceneManager.SetActiveScene(world);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
UnityEngine.Vector3 off = UnityEngine.Vector3.zero; foreach (var r in tile.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) off = r.transform.position;
UnityEngine.Light sun = null; foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None)) if (l.type == UnityEngine.LightType.Directional && (sun == null || l.intensity > sun.intensity)) sun = l;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false); cam.targetTexture = rt; cam.aspect = 960f / 540f;
var at = off + new UnityEngine.Vector3(1f, 0f, -14f); at.y = (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 60f, UnityEngine.Vector3.down, out var hit, 200f, ~(1 << 2)) ? hit.point.y : off.y) + 1.7f;
cam.transform.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(0f, -0.08f, 1f)));
var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.QualitySettings.GetRenderPipelineAssetAt(0);
int Bark(string name) { if (Late()) return -1; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; int n = 0; var px = tex.GetPixels32(); for (int y = 180; y < 540; y++) for (int x = 0; x < 960; x++) { var c = px[y * 960 + x]; if (c.r > c.g + 12 && c.g > c.b && c.r > 60 && c.r < 200) n++; } if (name != null) System.IO.File.WriteAllBytes("D:/GameDev/_wip/n290/which_" + name + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 80)); return n; }
UnityEngine.QualitySettings.SetQualityLevel(1, true); sb.Append("PC as it is: " + Bark(null) + "\n");
UnityEngine.QualitySettings.SetQualityLevel(0, true); sb.Append("Mobile as it is: " + Bark(null) + "\n");
var shadows = sun.shadows; sun.shadows = UnityEngine.LightShadows.None; sb.Append("Mobile, sun shadows off: " + Bark("noshadow") + "\n"); sun.shadows = shadows;
bool fog = UnityEngine.RenderSettings.fog; UnityEngine.RenderSettings.fog = false; sb.Append("Mobile, fog off: " + Bark("nofog") + "\n"); UnityEngine.RenderSettings.fog = fog;
bool cross = UnityEngine.QualitySettings.enableLODCrossFade; UnityEngine.QualitySettings.enableLODCrossFade = false; sb.Append("Mobile, LOD cross-fade off: " + Bark(null) + "\n"); UnityEngine.QualitySettings.enableLODCrossFade = cross;
float dist = urp.shadowDistance; urp.shadowDistance = 200f; sb.Append("Mobile, shadow distance 200 (was " + dist + "): " + Bark(null) + "\n"); urp.shadowDistance = dist;
int cascades = urp.shadowCascadeCount; urp.shadowCascadeCount = 4; sb.Append("Mobile, cascades 4 (was " + cascades + "): " + Bark(null) + "\n"); urp.shadowCascadeCount = cascades;
var groups = UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsSortMode.None);
foreach (var g in groups) g.ForceLOD(0); sb.Append("Mobile, every LOD forced to 0: " + Bark(null) + "\n"); foreach (var g in groups) g.ForceLOD(-1);
UnityEngine.QualitySettings.SetQualityLevel(keep, true);
UnityEditor.EditorUtility.SetDirty(urp);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
sb.Append("seconds " + (System.DateTime.Now - started).TotalSeconds.ToString("F0") + "\n");
System.IO.File.WriteAllText("D:/GameDev/_wip/n290/which.txt", sb.ToString());
return sb.ToString();
