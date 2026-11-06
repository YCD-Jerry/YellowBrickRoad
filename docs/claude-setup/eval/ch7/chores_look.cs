// The job screens after the commander's review of N-194: scrubbing (dirty, half wiped, the word), stoking, the rubbish, sweeping, with the kitchen behind.
// 1920x1080 through a camera canvas. Edit mode, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-round8/chores/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var art = ser.FindProperty("m_ScrubArt");
if (art.arraySize == 3)
{
    YBR.Narrative.Ch7ChorePanel.ScrubDirty = (UnityEngine.Texture2D)art.GetArrayElementAtIndex(0).objectReferenceValue;
    YBR.Narrative.Ch7ChorePanel.ScrubClean = (UnityEngine.Texture2D)art.GetArrayElementAtIndex(1).objectReferenceValue;
    YBR.Narrative.Ch7ChorePanel.ScrubRag = (UnityEngine.Texture2D)art.GetArrayElementAtIndex(2).objectReferenceValue;
}
var bg = ser.FindProperty("m_ChoreBackdrops");
var backdrops = new UnityEngine.Texture2D[bg.arraySize];
for (int i = 0; i < backdrops.Length; i++) backdrops[i] = (UnityEngine.Texture2D)bg.GetArrayElementAtIndex(i).objectReferenceValue;
YBR.Narrative.Ch7ChorePanel.Backdrops = backdrops;
var props = ser.FindProperty("m_ChoreProps");
UnityEngine.Texture2D Prop(int i) => props.arraySize > i ? (UnityEngine.Texture2D)props.GetArrayElementAtIndex(i).objectReferenceValue : null;
YBR.Narrative.Ch7ChorePanel.Sack = Prop(0); YBR.Narrative.Ch7ChorePanel.Broom = Prop(1); YBR.Narrative.Ch7ChorePanel.Dustpan = Prop(2); YBR.Narrative.Ch7ChorePanel.BinBack = Prop(3); YBR.Narrative.Ch7ChorePanel.BinFront = Prop(4);
sb.Append($"backdrops {backdrops.Length} ({System.Linq.Enumerable.Count(backdrops, b => b != null)} set), scrub art {YBR.Narrative.Ch7ChorePanel.HaveScrubArt}\n");
var map = new System.Collections.Generic.Dictionary<string, string>();
foreach (var l in System.IO.File.ReadAllLines("Assets/_Project/Localization/Source/Ch7.tsv")) { var c = l.Split('\t'); if (c.Length >= 3) map[c[0]] = c[1]; }
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.enabled = false;
cam.transform.position = new UnityEngine.Vector3(0f, -500f, 0f); cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.black;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
var font = UnityEngine.Object.FindFirstObjectByType<TMPro.TMP_Text>(UnityEngine.FindObjectsInactive.Include).font;
var panel = YBR.Narrative.Ch7ChorePanel.Create(font, 0);
var canvas = panel.GetComponent<UnityEngine.Canvas>(); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
UnityEngine.Localization.LocalizedString L(string key) => new UnityEngine.Localization.LocalizedString("Ch7", key);
void Words()
{
    // Edit mode has no string tables loaded: write the Chinese in by hand, by each label's key.
    foreach (var t in panel.GetComponentsInChildren<YBR.UI.LocalizedTMP>(true))
    {
        var field = typeof(YBR.UI.LocalizedTMP).GetField("m_String", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var ls = field?.GetValue(t) as UnityEngine.Localization.LocalizedString;
        var key = ls != null ? ls.TableEntryReference.Key : null;
        if (key != null && map.TryGetValue(key, out var zh)) t.Text.text = zh;
    }
}
void Shot(string name, float drawAt)
{
    panel.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f;
    panel.SendMessage("Draw", drawAt, UnityEngine.SendMessageOptions.DontRequireReceiver);
    Words();
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var K = typeof(YBR.Narrative.Ch7ChorePanel.Kind);
var scrub = new YBR.Narrative.Ch7Scrub(YBR.Narrative.Ch7ChorePanel.HaveScrubArt ? YBR.Narrative.Ch7ChorePanel.PotAt : null);
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Scrub, scrub, L("ch7_chore_scrub"), L("ch7_chore_scrub_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
Shot("v2_scrub_dirty", 0.5f);
scrub.Tick(0.03f, new UnityEngine.Vector2(0.3f, 0.3f), true, true);
// A zigzag, as a hand wipes: left half of the pot, back and forth, working down.
for (int i = 0; i < 240; i++) { float k = UnityEngine.Mathf.PingPong(i / 30f, 1f); scrub.Tick(0.03f, new UnityEngine.Vector2(0.3f + 0.2f * k, 0.72f - i * 0.0022f), true, false); }
Shot("v2_scrub_half", 1.5f);
sb.Append($"scrub after a patch {scrub.Progress:F2}\n");
for (int i = 0; i < scrub.Grime.Length; i++) scrub.Grime[i] = 0f; panel.SendMessage("Draw", 2f, UnityEngine.SendMessageOptions.DontRequireReceiver); panel.ShowDone(0.35f + 0.6f); UnityEngine.Canvas.ForceUpdateCanvases();
Words(); cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
System.IO.File.WriteAllBytes(folder + "v2_scrub_done.png", picture.EncodeToPNG());
var stoke = new YBR.Narrative.Ch7Stoke(5);
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Stoke, stoke, L("ch7_chore_stoke"), L("ch7_chore_stoke_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
for (int i = 0; i < 14; i++) stoke.Tick(1f / 30f, UnityEngine.Vector2.zero, false, false);
Shot("v2_stoke", 0.5f);
var trash = new YBR.Narrative.Ch7Trash();
trash.Tick(0.03f, new UnityEngine.Vector2(0.5f, 0.66f), true, true);
for (int i = 0; i < 12; i++) trash.Tick(0.03f, new UnityEngine.Vector2(0.5f, 0.66f + i * 0.012f), true, false);
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Trash, trash, L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
Shot("v2_trash", 0.5f);
var sweep = new YBR.Narrative.Ch7Sweep(5);
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Sweep, sweep, L("ch7_chore_sweep"), L("ch7_chore_sweep_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
for (int i = 0; i < 20; i++) sweep.Tick(1f / 30f, new UnityEngine.Vector2(0.3f + i * 0.01f, 0.5f), false, false);
Shot("v2_sweep", 0.5f);
UnityEngine.Object.DestroyImmediate(panel.gameObject); UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
