// N-228: the three jobs played by a bot at fixed steps (1/60 s), four frames each (start, under way, nearly done, done) into docs/reviews/ch7-n228/, and how
// long each took. 1920x1080 through a camera canvas. Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-n228/";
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
// The done frame: 0.6 s after the last step (the flourish and the word up).
void Done(string name, YBR.Narrative.Ch7Chore chore)
{
    for (float k = 0f; k < 0.62f; k += 1f / 60f) { chore.Tick(1f / 60f, new UnityEngine.Vector2(0.5f, 0.5f), false, false); clock += 1f / 60f; panel.ShowDone(k); panel.Sample(clock); }
    Words();
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
const float dt = 1f / 60f;
// A hand moving from a to b over s seconds with the button held (ease in-out), ticking the job.
void Move(YBR.Narrative.Ch7Chore chore, UnityEngine.Vector2 a, UnityEngine.Vector2 b, float s, bool held, bool pressFirst = false)
{
    int n = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(s / dt));
    for (int i = 0; i <= n; i++)
    {
        float k = UnityEngine.Mathf.SmoothStep(0f, 1f, i / (float)n);
        chore.Tick(dt, UnityEngine.Vector2.Lerp(a, b, k), held, pressFirst && i == 0);
        clock += dt;
        panel.Sample(clock);
    }
}

// ---- Stoke: three logs, each dragged from the pile onto the grate ----
{
    clock = 0f;
    var stoke = new YBR.Narrative.Ch7Stoke();
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Stoke, stoke, L("ch7_chore_stoke"), L("ch7_chore_stoke_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    Move(stoke, new UnityEngine.Vector2(0.3f, 0.5f), new UnityEngine.Vector2(0.3f, 0.5f), 0.3f, false);
    Shot("stoke_1_start");
    float took = 0f;
    for (int i = 0; i < 3; i++)
    {
        var from = (UnityEngine.Vector2)YBR.Narrative.Ch7Stoke.Ready[i];
        var to = new UnityEngine.Vector2(0.46f + 0.05f * i, 0.3f);
        Move(stoke, from, from, 0.15f, true, true);
        Move(stoke, from, to, 0.7f, true);
        if (i == 1) { Move(stoke, to, to, 0.05f, true); Shot("stoke_2_dragging"); }
        Move(stoke, to, to, 0.4f, false);
        if (i == 1) Shot("stoke_3_two_laid");
    }
    took = clock;
    sb.Append($"stoke: done {stoke.Done} after {took:F1} s (bot), beads {stoke.StepsDone}/{stoke.Steps}\n");
    Done("stoke_4_done", stoke);
    // Let go off the grate: back to the pile.
    var again = new YBR.Narrative.Ch7Stoke();
    var r0 = (UnityEngine.Vector2)YBR.Narrative.Ch7Stoke.Ready[0];
    again.Tick(dt, r0, true, true); for (int i = 0; i < 30; i++) again.Tick(dt, new UnityEngine.Vector2(0.85f, 0.7f), true, false);
    for (int i = 0; i < 30; i++) again.Tick(dt, new UnityEngine.Vector2(0.85f, 0.7f), false, false);
    sb.Append($"stoke, let go off the grate: log back on the pile {again.Is[0]}, laid {again.StepsDone}\n");
}

// ---- Scrub: rub each patch with small strokes ----
{
    clock = 0f;
    var scrub = new YBR.Narrative.Ch7Scrub(YBR.Narrative.Ch7ChorePanel.HaveScrubArt ? YBR.Narrative.Ch7ChorePanel.PotAt : null);
    YBR.Narrative.Ch7ChorePanel.SampleRag = null;
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Scrub, scrub, L("ch7_chore_scrub"), L("ch7_chore_scrub_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    Shot("scrub_1_start");
    for (int p = 0; p < 6; p++)
    {
        var c = YBR.Narrative.Ch7Scrub.PatchAt[p];
        var mid = new UnityEngine.Vector2(c.x, c.y);
        for (int stroke = 0; stroke < 12 && !scrub.Clean[p]; stroke++)
        {
            float off = (stroke % 2 == 0 ? 1f : -1f) * c.z * 0.9f, up = ((stroke / 2) % 3 - 1) * c.z * 0.5f;
            YBR.Narrative.Ch7ChorePanel.SampleRag = mid + new UnityEngine.Vector2(off, up);
            Move(scrub, mid + new UnityEngine.Vector2(-off, up), mid + new UnityEngine.Vector2(off, up), 0.14f, true);
            if (p == 2 && stroke == 2) Shot("scrub_2_rubbing");
        }
        if (p == 4) { Move(scrub, mid, mid, 0.12f, false); Shot("scrub_3_glint"); }
    }
    sb.Append($"scrub: done {scrub.Done} after {clock:F1} s (bot), beads {scrub.StepsDone}/{scrub.Steps}\n");
    YBR.Narrative.Ch7ChorePanel.SampleRag = null;
    Done("scrub_4_done", scrub);
}

// ---- Sweep: each heap pushed to the pan's mouth ----
{
    clock = 0f;
    var sweep = new YBR.Narrative.Ch7Sweep(3);
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Sweep, sweep, L("ch7_chore_sweep"), L("ch7_chore_sweep_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    Move(sweep, new UnityEngine.Vector2(0.45f, 0.4f), new UnityEngine.Vector2(0.45f, 0.4f), 0.3f, false);
    Shot("sweep_1_start");
    var hand = new UnityEngine.Vector2(0.45f, 0.4f);
    for (int i = 0; i < 4; i++)
    {
        for (int tries = 0; tries < 6 && !sweep.Gathered[i]; tries++)
        {
            var heap = sweep.Heap[i];
            var behind = heap + (heap - YBR.Narrative.Ch7Sweep.PanAt).normalized * 0.08f;
            Move(sweep, hand, behind, 0.25f, false);
            var past = heap + (YBR.Narrative.Ch7Sweep.PanAt - heap).normalized * 0.22f;
            Move(sweep, behind, past, 0.3f, true);
            hand = past;
            if (i == 1 && tries == 0) Shot("sweep_2_pushing");
        }
        Move(sweep, hand, hand, 0.25f, false);
        if (i == 2) Shot("sweep_3_three_in");
    }
    sb.Append($"sweep: done {sweep.Done} after {clock:F1} s (bot), beads {sweep.StepsDone}/{sweep.Steps}\n");
    Move(sweep, hand, hand, 0.3f, false);
    Shot("sweep_4_done");
}

// ---- Trash: take the sack by its neck, lift it straight out ----
{
    clock = 0f;
    var trash = new YBR.Narrative.Ch7Trash();
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Trash, trash, L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    Shot("trash_1_start");
    var neck = new UnityEngine.Vector2(0.5f, YBR.Narrative.Ch7Trash.Start + YBR.Narrative.Ch7Trash.BagHeight - 0.05f);
    Move(trash, neck, neck, 0.1f, true, true);
    // Pulled aside first: it rubs on the rim and stays.
    Move(trash, neck, neck + new UnityEngine.Vector2(0.18f, 0.12f), 0.4f, true);
    Shot("trash_2_caught");
    Move(trash, neck + new UnityEngine.Vector2(0.18f, 0.12f), neck + new UnityEngine.Vector2(0f, 0.3f), 0.5f, true);
    Shot("trash_3_half_out");
    Move(trash, neck + new UnityEngine.Vector2(0f, 0.3f), neck + new UnityEngine.Vector2(0f, 0.62f), 0.5f, true);
    sb.Append($"trash: done {trash.Done} after {clock:F1} s (bot), beads {trash.StepsDone}/{trash.Steps}\n");
    Done("trash_4_done", trash);
    foreach (var im in panel.GetComponentsInChildren<UnityEngine.UI.Image>(true)) if (im.name == "DoneScrim") sb.Append($"scrim {im.color} active {im.gameObject.activeInHierarchy} sibling {im.transform.GetSiblingIndex()}/{im.transform.parent.childCount} sprite {(im.sprite != null ? im.sprite.texture != null : false)} size {((UnityEngine.RectTransform)im.transform).rect} cr {im.canvasRenderer.GetAlpha()}\n");
}

UnityEngine.Object.DestroyImmediate(panel.gameObject); UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
