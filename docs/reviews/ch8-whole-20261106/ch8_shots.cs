// Chapter 8's places in edit mode, and a data check. No play mode.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch8_HomeAgain.unity");
bool asyncWas = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;
var said = new System.Text.StringBuilder();
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch8-whole-20261106/";
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
if (main != null) cam.CopyFrom(main);
cam.fieldOfView = 55f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
void Sample(string name) { foreach (var a in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (a.isActiveAndEnabled && a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0.01f); } }
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look)
{
    Sample(name);
    cam.transform.position = at; cam.transform.LookAt(look);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(dir + name + ".png", tex.EncodeToPNG());
}
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
UnityEngine.Vector3 Q(float x, float y, float z) => YBR.Narrative.Ch8Layout.Quadling + V(x, y, z);
UnityEngine.Vector3 K(float x, float y, float z) => YBR.Narrative.Ch8Layout.Kansas + V(x, y, z);
var player = UnityEngine.GameObject.FindWithTag("Player");
foreach (var name in new[] { "Quadling", "Kansas", "EmeraldCity", "Country", "Balloon", "Crowd", "Tricks", "SewTable", "Em", "Henry", "Glinda" })
    said.Append(name + "=" + (UnityEngine.GameObject.Find(name) != null) + " ");
var director = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch8Director>();
var so = new UnityEditor.SerializedObject(director);
var it = so.GetIterator(); int nulls = 0; var missing = new System.Text.StringBuilder();
while (it.NextVisible(true))
    if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && it.name != "m_Script" && !it.propertyPath.Contains("Hint")) { nulls++; missing.Append(it.propertyPath + " "); }
said.Append("| null refs " + nulls + ": " + missing + " ");
foreach (var e in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.WorldEmerald>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    said.Append("| emerald " + e.Id + " at " + e.transform.position + " ");
var sun = UnityEngine.GameObject.Find("Directional Light") ? UnityEngine.GameObject.Find("Directional Light").GetComponent<UnityEngine.Light>() : UnityEngine.Object.FindAnyObjectByType<UnityEngine.Light>();
Shot("01_gate", V(0f, 2f, -20f), V(0f, 4f, 0f));
Shot("02_throne_room", V(0f, 1.7f, 97f), V(4.7f, 1.5f, 110.6f));
Shot("03_behind_screen", V(1.5f, 3.4f, 111.5f), V(7.5f, 0.8f, 113f));
Shot("04_balloon_square", V(2f, 3f, 50f), YBR.Narrative.Ch8Layout.BalloonAt + V(0f, 5f, 0f));
Shot("05_sew_table", V(-2f, 1.8f, 104f), V(-5.4f, 0.9f, 106.5f));
if (sun != null) { sun.color = new UnityEngine.Color(1f, 0.74f, 0.5f); sun.intensity = 2.2f; sun.transform.rotation = UnityEngine.Quaternion.Euler(14f, 90f, 0f); }
UnityEngine.RenderSettings.fogColor = new UnityEngine.Color(0.86f, 0.62f, 0.5f); UnityEngine.RenderSettings.fogDensity = 0.0035f;
Shot("06_quadling_road", Q(0f, 1.7f, -34f), Q(0f, 4f, 0f));
Shot("07_ruby_hall", Q(0f, 1.7f, 3f), Q(0f, 1.6f, 14f));
Shot("08_terrace", Q(-9f, 1.7f, 7f), Q(-24f, 1f, 7f));
if (sun != null) { sun.color = new UnityEngine.Color(1f, 0.8f, 0.6f); sun.intensity = 1.9f; sun.transform.rotation = UnityEngine.Quaternion.Euler(13f, 60f, 0f); }
UnityEngine.RenderSettings.fogColor = new UnityEngine.Color(0.72f, 0.66f, 0.58f); UnityEngine.RenderSettings.fogDensity = 0.004f;
Shot("09_kansas_start", K(0f, 1.3f, -52f), K(0f, 2f, 0f));
Shot("10_kansas_near", K(-8f, 1.6f, -16f), K(2f, 1.6f, 0f));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.EditorSettings.asyncShaderCompilation = asyncWas;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch8_HomeAgain.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var report = said.ToString();
System.IO.File.WriteAllText(dir + "data.txt", report);
return report;
