// N-253: the rubbish job sampled at fixed steps (1/60 s) and fixed times for the finish, into docs/reviews/ch7-n253/. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-n253/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
UnityEngine.Texture2D[] Read(string field) { var p = ser.FindProperty(field); var a = new UnityEngine.Texture2D[p.arraySize]; for (int i = 0; i < a.Length; i++) a[i] = (UnityEngine.Texture2D)p.GetArrayElementAtIndex(i).objectReferenceValue; return a; }
var scrubArt = Read("m_ScrubArt"); var props = Read("m_ChoreProps"); var task = Read("m_ChoreTaskArt");
YBR.Narrative.Ch7ChorePanel.ScrubDirty = scrubArt[0]; YBR.Narrative.Ch7ChorePanel.ScrubClean = scrubArt[1]; YBR.Narrative.Ch7ChorePanel.ScrubRag = scrubArt[2];
YBR.Narrative.Ch7ChorePanel.Backdrops = Read("m_ChoreBackdrops");
YBR.Narrative.Ch7ChorePanel.Sack = props[0]; YBR.Narrative.Ch7ChorePanel.Broom = props[1]; YBR.Narrative.Ch7ChorePanel.Dustpan = props[2]; YBR.Narrative.Ch7ChorePanel.BinBack = props[3]; YBR.Narrative.Ch7ChorePanel.BinFront = props[4];
YBR.Narrative.Ch7ChorePanel.Hearth = task[0]; YBR.Narrative.Ch7ChorePanel.Fires = task[1..5]; YBR.Narrative.Ch7ChorePanel.Logs = task[5..8];
YBR.Narrative.Ch7ChorePanel.BeadLit = task[8]; YBR.Narrative.Ch7ChorePanel.BeadDark = task[9]; YBR.Narrative.Ch7ChorePanel.Glint = task[10];
YBR.Narrative.Ch7ChorePanel.Rubbish = task[11..15]; YBR.Narrative.Ch7ChorePanel.Stains = task[15..21]; YBR.Narrative.Ch7ChorePanel.DoneSeal = task[21];
sb.Append($"task parts {System.Linq.Enumerable.Count(task, t => t != null)} of {task.Length}\n");
var map = new System.Collections.Generic.Dictionary<string, string>();
foreach (var l in System.IO.File.ReadAllLines("Assets/_Project/Localization/Source/Ch7.tsv")) { var c = l.Split('\t'); if (c.Length >= 3) map[c[0]] = c[1]; }
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.enabled = false;
cam.transform.position = new UnityEngine.Vector3(0f, -500f, 0f); cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.black;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
// The HUD's own font, as the director gives the panel (any other TMP text in the scene may be a different face).
var font = UnityEngine.Object.FindFirstObjectByType<YBR.UI.Hud>(UnityEngine.FindObjectsInactive.Include).GetComponentInChildren<TMPro.TMP_Text>(true).font;
sb.Append($"font {font.name}\n");
var panel = YBR.Narrative.Ch7ChorePanel.Create(font, 0);
var canvas = panel.GetComponent<UnityEngine.Canvas>(); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
UnityEngine.Localization.LocalizedString L(string key) => new UnityEngine.Localization.LocalizedString("Ch7", key);
void Words()
{
    foreach (var t in panel.GetComponentsInChildren<YBR.UI.LocalizedTMP>(true))
    {
        var field = typeof(YBR.UI.LocalizedTMP).GetField("m_String", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var ls = field?.GetValue(t) as UnityEngine.Localization.LocalizedString;
        var key = ls != null ? ls.TableEntryReference.Key : null;
        if (key != null && map.TryGetValue(key, out var zh)) t.Text.text = zh;
    }
}
float clock = 0f;
void Shot(string name)
{
    panel.Opened();
    panel.Sample(clock);
    Words();
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
// A frame as the panel stands (no redraw first: the done flourish is posed by ShowDone).
void Frame(string name)
{
    Words();
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
const float dt = 1f / 60f;
YBR.Narrative.Ch7Trash trash = null;
void Hold(UnityEngine.Vector2 a, UnityEngine.Vector2 b, float s, bool held, bool press = false)
{
    int n = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(s / dt));
    for (int i = 0; i <= n; i++)
    {
        float k = UnityEngine.Mathf.SmoothStep(0f, 1f, i / (float)n);
        trash.Tick(dt, UnityEngine.Vector2.Lerp(a, b, k), held, press && i == 0);
        clock += dt;
        panel.Sample(clock);
    }
}
trash = new YBR.Narrative.Ch7Trash();
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Trash, trash, L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
Shot("t1_start");
// Taken low on its upper half (inside the bin's mouth), not at the neck; the hand over it first (the neck lights, the sack swells).
var grip = new UnityEngine.Vector2(0.52f, YBR.Narrative.Ch7Trash.Start + YBR.Narrative.Ch7Trash.BagHeight * 0.6f);
Hold(grip, grip, 0.4f, false);
Shot("t1b_hover");
sb.Append($"hover {trash.Hover}\n");
Hold(grip, grip, 0.1f, true, true);
sb.Append($"taken low on its upper half: holding {trash.Holding}\n");
// Pulled hard aside: it catches; frames as it bites and while the bin rocks.
var aside = grip + new UnityEngine.Vector2(0.2f, 0.16f);
Hold(grip, aside, 0.12f, true);
Shot("t2_caught_bite");
sb.Append($"caught {trash.Caught} pinch {trash.Pinch:F2} rock {trash.Rock:F2} bottom {trash.Bottom:F3}\n");
Hold(aside, aside, 0.25f, true);
Shot("t3_caught_held");
sb.Append($"held aside 0.25 s: pinch {trash.Pinch:F2} rock {trash.Rock:F2} bottom {trash.Bottom:F3} (gave at most 0.025)\n");
// Back over the middle and up: heavy, a beat behind.
var over = new UnityEngine.Vector2(0.53f, grip.y + 0.12f);
Hold(aside, over, 0.2f, true);
var up = new UnityEngine.Vector2(0.53f, grip.y + 0.38f);
float before = trash.Bottom;
Hold(over, up, 0.25f, true);
Shot("t4_lifting_behind");
sb.Append($"lifting: hand {up.y - grip.y:F3} up, sack {trash.Bottom - YBR.Narrative.Ch7Trash.Start:F3} up (behind it)\n");
// A sideways tug while carried: it swings.
var swingTo = up + new UnityEngine.Vector2(-0.04f, 0.03f);
Hold(up, swingTo, 0.1f, true);
Shot("t5_swing");
sb.Append($"swing {trash.Swing:F2}\n");
// The last of it: clear of the rim.
var outAt = swingTo + new UnityEngine.Vector2(0.04f, 0.3f);
Hold(swingTo, outAt, 0.35f, true);
sb.Append($"done {trash.Done}, beads {trash.StepsDone}/2\n");
// The finish at fixed times: the pop, the fling, gone with the seal.
foreach (var (tt, name) in new[] { (0.08f, "t6_pop"), (0.24f, "t7_fling"), (0.6f, "t8_done") })
{
    panel.ShowDone(tt);
    Frame(name);
}
UnityEngine.Object.DestroyImmediate(panel.gameObject); UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
