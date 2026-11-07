// N-228 (commander, after the NaN broom): every job played by a bot at uneven steps (0.008, 0.033, 0.1, 0.25 s and random), the rules at the raw step,
// the panel drawn each step; done or not, any NaN, anything held leaving the picture. Edit mode; nothing saved, the scene reopened after.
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
UnityEngine.Localization.LocalizedString L(string key) => new UnityEngine.Localization.LocalizedString("Ch7", key);
bool Ok(UnityEngine.Vector2 v) => float.IsFinite(v.x) && float.IsFinite(v.y);
bool Inside(UnityEngine.Vector2 v) => v.x > -0.25f && v.x < 1.25f && v.y > -0.25f && v.y < 1.25f;

// The old step-by-step spring, for the record: how far it gets at a long frame.
{
    var at = UnityEngine.Vector2.zero; var vel = UnityEngine.Vector2.zero; var target = new UnityEngine.Vector2(0.3f, 0.2f);
    for (int i = 0; i < 40; i++) { float w = 1f / 0.05f; var acc = (target - at) * (w * w) - vel * (2f * w); vel += acc * 0.1f; at += vel * 0.1f; }
    var nv = UnityEngine.Vector2.zero;
    var at2 = YBR.Narrative.Ch7Chore.Spring(UnityEngine.Vector2.zero, ref nv, new UnityEngine.Vector2(0.3f, 0.2f), 0.05f, 0.1f);
    for (int i = 1; i < 40; i++) at2 = YBR.Narrative.Ch7Chore.Spring(at2, ref nv, new UnityEngine.Vector2(0.3f, 0.2f), 0.05f, 0.1f);
    sb.Append($"old spring after 40 steps of 0.1 s: {at.magnitude:E1}; new: {at2.ToString("F4")} (target 0.3, 0.2)\n");
}

var modes = new (string name, System.Func<float> step)[]
{
    ("0.008", () => 0.008f), ("0.033", () => 0.033f), ("0.1", () => 0.1f), ("0.25", () => 0.25f),
    ("random", null),
};
var rnd = new System.Random(7);
foreach (var mode in modes)
{
    System.Func<float> step = mode.step ?? (() => 0.005f + (float)rnd.NextDouble() * (rnd.NextDouble() < 0.15 ? 0.3f : 0.06f));
    int bad = 0, outside = 0, ticks = 0;
    float clock = 0f;
    void Check(YBR.Narrative.Ch7Chore chore)
    {
        switch (chore)
        {
            case YBR.Narrative.Ch7Sweep s:
                if (!Ok(s.Broom) || !float.IsFinite(s.Lean)) bad++;
                if (!Inside(s.Broom)) outside++;
                foreach (var h in s.Heap) { if (!Ok(h)) bad++; if (!Inside(h)) outside++; }
                break;
            case YBR.Narrative.Ch7Stoke st:
                foreach (var a in st.At) { if (!Ok(a)) bad++; if (!Inside(a)) outside++; }
                if (!float.IsFinite(st.Fire)) bad++;
                break;
            case YBR.Narrative.Ch7Trash tr:
                if (!float.IsFinite(tr.X) || !float.IsFinite(tr.Bottom)) bad++;
                break;
        }
        // What the panel turned: every part's rotation and place must be ordinary numbers.
        foreach (var r in panel.GetComponentsInChildren<UnityEngine.RectTransform>(true))
        {
            var q = r.localRotation; var p = r.anchoredPosition;
            if (!float.IsFinite(q.x) || !float.IsFinite(q.w) || !Ok(p)) { bad++; break; }
        }
    }
    void Move(YBR.Narrative.Ch7Chore chore, UnityEngine.Vector2 a, UnityEngine.Vector2 b, float s, bool held, bool pressFirst = false)
    {
        // Steps of this mode until s seconds have gone (at least one), the hand eased from a to b.
        float gone = 0f; bool first = true;
        while (first || gone < s)
        {
            float dt = step();
            gone += dt;
            float k = UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.Clamp01(gone / s));
            chore.Tick(dt, UnityEngine.Vector2.Lerp(a, b, k), held, pressFirst && first);
            first = false;
            clock += dt; ticks++;
            panel.Sample(clock, dt);
            Check(chore);
        }
    }
    var line = new System.Text.StringBuilder($"dt {mode.name}: ");

    // Stoke
    clock = 0f;
    var stoke = new YBR.Narrative.Ch7Stoke();
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Stoke, stoke, L("ch7_chore_stoke"), L("ch7_chore_stoke_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    for (int i = 0; i < 3; i++)
    {
        var from = (UnityEngine.Vector2)YBR.Narrative.Ch7Stoke.Ready[i];
        var to = new UnityEngine.Vector2(0.46f + 0.05f * i, 0.3f);
        Move(stoke, from, from, 0.15f, true, true);
        Move(stoke, from, to, 0.7f, true);
        Move(stoke, to, to, 0.4f, false);
    }
    line.Append($"stoke {(stoke.Done ? "done" : "NOT done")} {stoke.StepsDone}/3 in {clock:F1} s; ");

    // Scrub
    clock = 0f;
    var scrub = new YBR.Narrative.Ch7Scrub(YBR.Narrative.Ch7ChorePanel.HaveScrubArt ? YBR.Narrative.Ch7ChorePanel.PotAt : null);
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Scrub, scrub, L("ch7_chore_scrub"), L("ch7_chore_scrub_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    for (int p = 0; p < 6; p++)
    {
        var c = YBR.Narrative.Ch7Scrub.PatchAt[p];
        var mid = new UnityEngine.Vector2(c.x, c.y);
        for (int stroke = 0; stroke < 30 && !scrub.Clean[p]; stroke++)
        {
            float off = (stroke % 2 == 0 ? 1f : -1f) * c.z * 0.9f, up = ((stroke / 2) % 3 - 1) * c.z * 0.5f;
            Move(scrub, mid + new UnityEngine.Vector2(-off, up), mid + new UnityEngine.Vector2(off, up), 0.14f, true);
        }
    }
    line.Append($"scrub {(scrub.Done ? "done" : "NOT done")} {scrub.StepsDone}/6 in {clock:F1} s; ");

    // Sweep
    clock = 0f;
    var sweep = new YBR.Narrative.Ch7Sweep(3);
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Sweep, sweep, L("ch7_chore_sweep"), L("ch7_chore_sweep_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    var hand = new UnityEngine.Vector2(0.45f, 0.4f);
    Move(sweep, hand, hand, 0.3f, false);
    for (int i = 0; i < 4; i++)
        for (int tries = 0; tries < 12 && !sweep.Gathered[i]; tries++)
        {
            var heap = sweep.Heap[i];
            var behind = heap + (heap - YBR.Narrative.Ch7Sweep.PanAt).normalized * 0.08f;
            Move(sweep, hand, behind, 0.25f, false);
            var past = heap + (YBR.Narrative.Ch7Sweep.PanAt - heap).normalized * 0.22f;
            Move(sweep, behind, past, 0.3f, true);
            hand = past;
        }
    line.Append($"sweep {(sweep.Done ? "done" : "NOT done")} {sweep.StepsDone}/4 in {clock:F1} s; ");

    // Trash
    clock = 0f;
    var trash = new YBR.Narrative.Ch7Trash();
    panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Trash, trash, L("ch7_chore_trash"), L("ch7_chore_trash_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
    var neck = new UnityEngine.Vector2(0.5f, YBR.Narrative.Ch7Trash.Start + YBR.Narrative.Ch7Trash.BagHeight - 0.05f);
    Move(trash, neck, neck, 0.1f, true, true);
    Move(trash, neck, neck + new UnityEngine.Vector2(0f, 0.62f), 0.8f, true);
    line.Append($"trash {(trash.Done ? "done" : "NOT done")} {trash.StepsDone}/2 in {clock:F1} s; ");

    line.Append($"NaN {bad}, outside {outside}, {ticks} steps");
    sb.Append(line).Append('\n');
}

UnityEngine.Object.DestroyImmediate(panel.gameObject);
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
