// N-194: the night yard under its new sky, and the job panels (the needle dial, the bin, the scrubbing) at fixed moments. Edit mode, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-round8/chores/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var night = (UnityEngine.GameObject)ser.FindProperty("m_NightSky").objectReferenceValue;
var nightSky = (UnityEngine.Material)ser.FindProperty("m_NightSkybox").objectReferenceValue;
var daySky = UnityEngine.RenderSettings.skybox;
var sun = UnityEngine.RenderSettings.sun; float sunWas = sun != null ? sun.intensity : 0f; var ambientWas = UnityEngine.RenderSettings.ambientLight;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
var rt = new UnityEngine.RenderTexture(1600, 900, 24); var picture = new UnityEngine.Texture2D(1600, 900, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name)
{
    cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1600, 900), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
// The night: as the director makes it (SetDay 0.04, the night sky on).
if (night != null && nightSky != null)
{
    night.SetActive(true); UnityEngine.RenderSettings.skybox = nightSky;
    if (sun != null) sun.intensity = sunWas * UnityEngine.Mathf.Lerp(0.12f, 1f, 0.04f);
    UnityEngine.RenderSettings.ambientLight = ambientWas * UnityEngine.Mathf.Lerp(0.25f, 1f, 0.04f);
    cam.transform.position = new UnityEngine.Vector3(-196f, 1.5f, 2f); cam.transform.rotation = UnityEngine.Quaternion.Euler(-24f, 245f, 0f);
    Shot("night_yard_moon");
    cam.transform.rotation = UnityEngine.Quaternion.Euler(-55f, 40f, 0f);
    Shot("night_yard_up");
    night.SetActive(false); UnityEngine.RenderSettings.skybox = daySky;
    if (sun != null) sun.intensity = sunWas; UnityEngine.RenderSettings.ambientLight = ambientWas;
    sb.Append("night shot\n");
}
else sb.Append("no night sky wired\n");
// The panels, on a camera canvas so they can be drawn here.
var font = UnityEngine.Object.FindFirstObjectByType<TMPro.TMP_Text>(UnityEngine.FindObjectsInactive.Include).font;
var panel = YBR.Narrative.Ch7ChorePanel.Create(font, 0);
var canvas = panel.GetComponent<UnityEngine.Canvas>(); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
cam.transform.position = new UnityEngine.Vector3(0f, -500f, 0f); cam.transform.rotation = UnityEngine.Quaternion.identity; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.3f, 0.28f, 0.25f);
UnityEngine.Localization.LocalizedString L(string key) => new UnityEngine.Localization.LocalizedString("Ch7", key);
void Panel(string name, YBR.Narrative.Ch7ChorePanel.Kind kind, YBR.Narrative.Ch7Chore chore, string title, string how, int ticks, UnityEngine.Vector2 pointer, bool held)
{
    panel.Show(kind, chore, L(title), L(how), L("ch7_chore_leave"), L("ch7_chore_done"));
    for (int i = 0; i < ticks; i++) chore.Tick(1f / 30f, pointer, held, false);
    panel.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f;
    panel.SendMessage("Draw", ticks / 30f, UnityEngine.SendMessageOptions.DontRequireReceiver);
    UnityEngine.Canvas.ForceUpdateCanvases();
    Shot(name);
}
var stoke = new YBR.Narrative.Ch7Stoke(5);
Panel("stoke_dial", YBR.Narrative.Ch7ChorePanel.Kind.Stoke, stoke, "ch7_chore_stoke", "ch7_chore_stoke_how", 14, UnityEngine.Vector2.zero, false);
sb.Append($"stoke: needle {stoke.Mark:F2}, band at {stoke.Zone:F2}\n");
var trash = new YBR.Narrative.Ch7Trash();
trash.Tick(0.03f, new UnityEngine.Vector2(0.5f, 0.66f), true, true);
for (int i = 0; i < 10; i++) trash.Tick(0.03f, new UnityEngine.Vector2(0.5f, 0.66f + i * 0.012f), true, false);
for (int i = 0; i < 6; i++) trash.Tick(0.03f, new UnityEngine.Vector2(0.68f, 0.8f), true, false);
sb.Append($"trash pulled aside: bottom {trash.Bottom:F2}, caught {trash.Caught}\n");
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Trash, trash, L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
panel.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f; panel.SendMessage("Draw", 0.5f, UnityEngine.SendMessageOptions.DontRequireReceiver); UnityEngine.Canvas.ForceUpdateCanvases();
Shot("trash_caught");
for (int i = 0; i < 40; i++) trash.Tick(0.03f, new UnityEngine.Vector2(0.5f, 0.8f + i * 0.01f), true, false);
sb.Append($"trash straight up: bottom {trash.Bottom:F2}, done {trash.Done}\n");
var scrub = new YBR.Narrative.Ch7Scrub();
scrub.Tick(0.03f, new UnityEngine.Vector2(0.2f, 0.4f), true, true);
for (int i = 0; i < 40; i++) scrub.Tick(0.03f, new UnityEngine.Vector2(0.15f + (i % 10) * 0.025f, 0.3f + (i / 10) * 0.06f), true, false);
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Scrub, scrub, L("ch7_chore_scrub"), L("ch7_chore_scrub_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
panel.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f; panel.SendMessage("Draw", 0.5f, UnityEngine.SendMessageOptions.DontRequireReceiver); UnityEngine.Canvas.ForceUpdateCanvases();
Shot("scrub_drawn");
sb.Append($"scrub progress {scrub.Progress:F2}\n");
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Trash, trash, L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
panel.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f; panel.ShowDone(0.6f); UnityEngine.Canvas.ForceUpdateCanvases();
Shot("done_word");
UnityEngine.Object.DestroyImmediate(panel.gameObject); UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
System.IO.File.WriteAllText(folder + "chores.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
