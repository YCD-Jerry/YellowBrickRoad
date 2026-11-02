// G-6/G-7: every story page and title card, in both languages, set by the game's own StoryLayout on the prologue's HUD, measured and shot.
// Pages come from the directors' sources (every ShowNarration's L("key")), words from the tsv tables, pictures from the table below.
// Measures: size not under the floor, lines per page, block inside the screen, divider-to-text gap, text never over the continue line, and contrast of the
// ink against what is under it (a render with and without the words). Writes report.tsv and sheets to docs/reviews/card-layout-20261102. Scene not saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity");
var root = "D:/GameDev/YellowBrickRoad";
var folder = root + "/docs/reviews/card-ch1-v4-20261103";
System.IO.Directory.CreateDirectory(folder);
var words = new System.Collections.Generic.Dictionary<string, string[]>();
foreach (var file in System.IO.Directory.GetFiles(root + "/Assets/_Project/Localization/Source", "*.tsv"))
    foreach (var row in System.IO.File.ReadAllLines(file))
    {
        var c = row.Split('\t');
        if (c.Length >= 3) words[c[0]] = new[] { c[1].Replace("\\n", "\n"), c[2].Replace("\\n", "\n") };
    }
UnityEngine.Texture2D Art(string n) => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>($"Assets/_Project/Art/Narration/{n}.png");
// Pages with a picture, as the directors and builders pair them; everything else is a plain page.
var pictured = new System.Collections.Generic.Dictionary<string, string>
{
    {"ch0_intro_1","N_Intro1"},{"ch0_intro_2","N_Intro2"},{"ch0_intro_3","N_Intro3"},{"ch0_flight_1","N_Flight"},{"ch0_end_1","N_End1"},{"ch0_end_2","N_End2"},
    {"ch1_intro_2","N1_Intro"},{"ch1_end_1","N1_End1"},{"ch1_end_3","N1_End3"},{"ch1_kiss_cut","N1_Kiss"},{"ch1_kiss_page","N1_KissMark"},
    {"ch2_intro_2","N2_Intro"},{"ch2_end_1","N2_End1"},{"ch2_end_2","N2_End2"},{"ch2_end_3","N2_End3"},
    {"ch3_intro_2","N3_Intro"},{"ch3_end_1","N3_End1"},{"ch3_end_2","N3_End2"},
    {"ch3_story_1","N3_Story_1"},{"ch3_story_2","N3_Story_2"},{"ch3_story_3","N3_Story_3"},{"ch3_story_4","N3_Story_4"},{"ch3_story_5","N3_Story_5"},{"ch3_story_6","N3_Story_6"},
    {"ch4_intro_2","N4_Intro"},{"ch4_end_1","N4_End1"},{"ch4_end_2","N4_End2"},
    {"ch5_intro_2","N5_Intro"},{"ch5_end_1","N5_End1"},{"ch5_end_2","N5_End2"},
    {"ch6_intro_2","N6_Intro"},{"ch6_end_1","N6_End1"},{"ch6_end_2","N6_End2"},
};
var keys = new System.Collections.Generic.List<string>();
foreach (var file in System.IO.Directory.GetFiles(root + "/Assets/_Project/Scripts/Narrative", "Ch*Director.cs"))
{
    var src = System.IO.File.ReadAllText(file);
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src, @"ShowNarration\(null,[^;]*;"))
        foreach (System.Text.RegularExpressions.Match k in System.Text.RegularExpressions.Regex.Matches(m.Value, "L\\(\"([^\"]+)\"\\)"))
            if (!keys.Contains(k.Groups[1].Value)) keys.Add(k.Groups[1].Value);
}
foreach (var k in pictured.Keys) if (!keys.Contains(k)) keys.Add(k);
// The throne room's pages come in as arguments of Audience(...): every quoted key in those calls that is in the tables, set as a pictured page (the picture is a live camera, so a bright stand-in).
var tableauKeys = new System.Collections.Generic.List<string>();
foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(root + "/Assets/_Project/Scripts/Narrative/Ch6Director.cs"), @"Audience\([^;]*;"))
    foreach (System.Text.RegularExpressions.Match k in System.Text.RegularExpressions.Regex.Matches(m.Value, "\"(ch6_[a-z0-9_]+)\""))
        if (words.ContainsKey(k.Groups[1].Value) && !keys.Contains(k.Groups[1].Value)) { keys.Add(k.Groups[1].Value); pictured[k.Groups[1].Value] = "N1_End1"; tableauKeys.Add(k.Groups[1].Value); }
keys.Sort(System.StringComparer.Ordinal);

var hud = UnityEngine.Object.FindFirstObjectByType<YBR.UI.Hud>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(hud);
T Get<T>(string name) where T : UnityEngine.Object => (T)so.FindProperty(name).objectReferenceValue;
var narration = Get<UnityEngine.CanvasGroup>("m_NarrationGroup");
var body = Get<YBR.UI.LocalizedTMP>("m_NarrationBody").Text;
var bodyGroup = Get<UnityEngine.CanvasGroup>("m_NarrationBodyGroup");
var divider = Get<UnityEngine.GameObject>("m_BodyDivider");
var scrim = Get<UnityEngine.GameObject>("m_Scrim");
var paper = Get<UnityEngine.GameObject>("m_Paper");
var illustration = Get<UnityEngine.CanvasGroup>("m_IllustrationGroup");
var illustrationImage = Get<UnityEngine.UI.RawImage>("m_IllustrationImage");
var card = Get<UnityEngine.CanvasGroup>("m_CardGroup");
var cardPainting = Get<UnityEngine.UI.RawImage>("m_CardPainting");
var cardTitle = Get<YBR.UI.LocalizedTMP>("m_CardTitle");
var cardNumber = Get<YBR.UI.ChoiceLettering>("m_CardNumber");
var cardName = Get<YBR.UI.ChoiceLettering>("m_CardName");
var canvas = hud.GetComponent<UnityEngine.Canvas>();
var cam = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
foreach (var g in hud.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) g.alpha = 0f;
canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera;
canvas.worldCamera = cam;
canvas.planeDistance = 1f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24);
var shot = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
UnityEngine.Color32[] Render()
{
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; shot.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); shot.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    return shot.GetPixels32();
}
float Lum(UnityEngine.Color32 c)
{
    float L(float v) { v /= 255f; return v <= 0.03928f ? v / 12.92f : UnityEngine.Mathf.Pow((v + 0.055f) / 1.055f, 2.4f); }
    return 0.2126f * L(c.r) + 0.7152f * L(c.g) + 0.0722f * L(c.b);
}
// Contrast of the pixels the words changed against what they covered. The 75th percentile is the letters' core: anti-aliased edges and the shadow are the rest.
(float mean, float worst, int ink) Contrast(UnityEngine.Color32[] with, UnityEngine.Color32[] without)
{
    var ratios = new System.Collections.Generic.List<float>();
    for (int i = 0; i < with.Length; i += 2)
    {
        var a = with[i]; var b = without[i];
        if (System.Math.Abs(a.r - b.r) + System.Math.Abs(a.g - b.g) + System.Math.Abs(a.b - b.b) < 120) continue;
        float la = Lum(a), lb = Lum(b);
        ratios.Add((UnityEngine.Mathf.Max(la, lb) + 0.05f) / (UnityEngine.Mathf.Min(la, lb) + 0.05f));
    }
    if (ratios.Count == 0) return (0f, 0f, 0);
    ratios.Sort();
    float sum = 0f; foreach (var r in ratios) sum += r;
    return (sum / ratios.Count, ratios[ratios.Count * 3 / 4], ratios.Count);
}
var inkLog = new System.Text.StringBuilder();
var report = new System.Text.StringBuilder("kind\tkey\tlang\tpicture\tsize\tlines\tpages\tblock_top\tgap\tinframe\tcontrast_mean\tcontrast_core\tverdict\n");
int fails = 0, total = 0;
var shots = new System.Collections.Generic.Dictionary<string, byte[]>();
var scores = new System.Collections.Generic.List<(float score, string name)>();
string[] langs = { "zh", "en" };
var groupRect = (UnityEngine.RectTransform)bodyGroup.transform;
var dividerRect = (UnityEngine.RectTransform)divider.transform;
var scrimRect = (UnityEngine.RectTransform)scrim.transform;
var canvasRect = (UnityEngine.RectTransform)canvas.transform;
float bottom(UnityEngine.RectTransform r) { var c = new UnityEngine.Vector3[4]; r.GetWorldCorners(c); return canvasRect.InverseTransformPoint(c[0]).y + canvasRect.rect.height / 2f; }
float top(UnityEngine.RectTransform r) { var c = new UnityEngine.Vector3[4]; r.GetWorldCorners(c); return canvasRect.InverseTransformPoint(c[1]).y + canvasRect.rect.height / 2f; }
narration.alpha = 1f;
Get<UnityEngine.GameObject>("m_TitleOrnament").SetActive(false);   // as ShowNarration does on a page without a title
foreach (var key in keys)
{
    if (!words.TryGetValue(key, out var pair)) { report.Append($"missing\t{key}\n"); continue; }
    pictured.TryGetValue(key, out var pic);
    var tex = pic != null ? Art(pic) : null;
    for (int l = 0; l < 2; l++)
    {
        total++;
        bool illustrated = tex != null;
        paper.SetActive(!illustrated);
        scrim.SetActive(illustrated);
        illustration.alpha = illustrated ? 1f : 0f;
        illustrationImage.texture = tex;
        divider.SetActive(true);
        bodyGroup.alpha = 0f;
        var without = Render();
        var pageTexts = YBR.UI.StoryLayout.LayOutPage(body, groupRect, dividerRect, scrimRect, illustrated, pair[l]);
        int pages = pageTexts.Length;
        // Every page's lines, and how its break falls: a page ending mid-sentence is reported.
        float pageMeasure = YBR.UI.StoryLayout.Measure(pair[l], canvasRect.rect.width);
        int mostLines = 0; bool cleanBreaks = true;
        for (int pi = 0; pi < pages; pi++)
        {
            mostLines = System.Math.Max(mostLines, YBR.UI.StoryLayout.CountLines(body, pageTexts[pi], pageMeasure));
            string bare = pageTexts[pi].TrimEnd('"', '\u201d', '\u2019');
            if (pi < pages - 1 && (bare.Length == 0 || ".!?\u3002\uff01\uff1f\u2026".IndexOf(bare[bare.Length - 1]) < 0)) cleanBreaks = false;
        }
        var withoutScrimmed = Render();
        bodyGroup.alpha = 1f;
        body.ForceMeshUpdate();
        var with = Render();
        int lines = mostLines;
        var (mean, worst, ink) = Contrast(with, withoutScrimmed);
        float gap = bottom(dividerRect) - top(groupRect);
        float blockTop = top(dividerRect);
        float foot = bottom(groupRect);
        float textBottom = 1e9f; float textTop = -1e9f; float textLeft = 1e9f, textRight = -1e9f;
        for (int i = 0; i < body.textInfo.characterCount; i++)
        {
            var ci = body.textInfo.characterInfo[i];
            if (!ci.isVisible || ci.pageNumber != 0) continue;
            var a = body.transform.TransformPoint(ci.bottomLeft); var b = body.transform.TransformPoint(ci.topRight);
            a = canvasRect.InverseTransformPoint(a); b = canvasRect.InverseTransformPoint(b);
            textBottom = UnityEngine.Mathf.Min(textBottom, a.y + 540f); textTop = UnityEngine.Mathf.Max(textTop, b.y + 540f);
            textLeft = UnityEngine.Mathf.Min(textLeft, a.x + 960f); textRight = UnityEngine.Mathf.Max(textRight, b.x + 960f);
        }
        bool inFrame = textLeft >= 60f && textRight <= 1860f && blockTop <= 1040f && textBottom >= 110f;
        bool textClearOfDivider = textTop + YBR.UI.StoryLayout.DividerGap * 0.5f <= bottom(dividerRect);
        bool sizeOk = body.fontSize >= (l == 0 ? 38f : 34f);
        bool linesOk = cleanBreaks && lines <= (illustrated ? YBR.UI.StoryLayout.MaxLinesIllustrated : YBR.UI.StoryLayout.MaxLinesPlain);
        bool contrastOk = worst >= 4.5f;
        bool ok = inFrame && textClearOfDivider && sizeOk && linesOk && contrastOk && gap >= 24f;
        string verdict = ok ? "ok" : string.Join(",", System.Linq.Enumerable.Where(new[] { inFrame ? null : "frame", textClearOfDivider ? null : "divider", sizeOk ? null : "size", linesOk ? null : "lines", contrastOk ? null : "contrast", gap >= 24f ? null : "gap" }, x => x != null));
        if (!ok) fails++;
        report.Append($"page\t{key}\t{langs[l]}\t{pic ?? "-"}\t{body.fontSize:0}\t{lines}\t{pages}\t{blockTop:0}\t{gap:0}\t{inFrame}\t{mean:0.0}\t{worst:0.0}\t{verdict}\n");
        // The hardest for the sheets: most lines, then lowest contrast.
        string name = $"{key}_{langs[l]}";
        float score = (illustrated ? 100f : 0f) + lines * 10f + (20f - UnityEngine.Mathf.Min(20f, worst)) + (ok ? 0f : 1000f);
        scores.Add((score, name));
        shots[name] = UnityEngine.ImageConversion.EncodeToJPG(shot, 88);
        bodyGroup.alpha = 0f;
    }
}
// Title cards: every chapter, both languages.
narration.alpha = 0f;
card.alpha = 1f;
cardTitle.Text.text = "";
var titleRect = (UnityEngine.RectTransform)cardTitle.transform;
var cardScrim = new UnityEngine.GameObject("CardScrim", typeof(UnityEngine.RectTransform), typeof(UnityEngine.UI.RawImage));
var cardScrimRect = (UnityEngine.RectTransform)cardScrim.transform;
cardScrimRect.SetParent(card.transform, false);
cardScrimRect.SetSiblingIndex(cardPainting.transform.GetSiblingIndex() + 1);
var so2 = new UnityEditor.SerializedObject(hud);
var paintings = so2.FindProperty("m_CardPaintings");
var numberImage = cardNumber.GetComponentInChildren<UnityEngine.UI.RawImage>(true);
var nameImage = cardName.GetComponentInChildren<UnityEngine.UI.RawImage>(true);
for (int chapter = 0; chapter < paintings.arraySize; chapter++)
{
    var painting = paintings.GetArrayElementAtIndex(chapter).objectReferenceValue as UnityEngine.Texture2D;
    if (painting != null) cardPainting.texture = painting;
    YBR.UI.StoryLayout.LayOutCard(titleRect, (UnityEngine.RectTransform)cardNumber.transform, (UnityEngine.RectTransform)cardName.transform, cardNumber, cardName, cardScrimRect, YBR.UI.StoryLayout.CardStyleFor(chapter));
    for (int l = 0; l < 2; l++)
    {
        total++;
        cardNumber.Show("ch_number_" + chapter, langs[l]);
        cardName.Show("ch_title_" + chapter, langs[l]);
        bool hasName = nameImage.gameObject.activeSelf && nameImage.texture != null;
        if (!hasName) { cardName.Show("ch_name_" + chapter, langs[l]); hasName = nameImage.gameObject.activeSelf; }
        // The letters against what is really under them: the painting, the gradient and their own light.
        numberImage.enabled = nameImage.enabled = false;
        var without = Render();
        numberImage.enabled = nameImage.enabled = true;
        var with = Render();
        var (mean, worst, ink) = Contrast(with, without);
        if (chapter == 1) foreach (var (who, img) in new[] { ("number", numberImage), ("name", nameImage) }) { var t = img.texture as UnityEngine.Texture2D; var r = UnityEngine.RenderTexture.GetTemporary(t.width, t.height); UnityEngine.Graphics.Blit(t, r); var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = r; var cp = new UnityEngine.Texture2D(t.width, t.height, UnityEngine.TextureFormat.RGBA32, false); cp.ReadPixels(new UnityEngine.Rect(0, 0, t.width, t.height), 0, 0); UnityEngine.RenderTexture.active = prev; UnityEngine.RenderTexture.ReleaseTemporary(r); var px = cp.GetPixels32(); int x0 = t.width, x1 = 0, y0 = t.height, y1 = 0; for (int i = 0; i < px.Length; i++) if (px[i].a > 40) { int x = i % t.width, y = i / t.width; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } UnityEngine.Object.DestroyImmediate(cp); var c4 = new UnityEngine.Vector3[4]; img.rectTransform.GetWorldCorners(c4); var a = canvasRect.InverseTransformPoint(c4[0]); var b = canvasRect.InverseTransformPoint(c4[2]); float W = b.x - a.x, H = b.y - a.y; inkLog.AppendLine($"{langs[l]} {who}: ink x {a.x + 960f + W * x0 / t.width:0}..{a.x + 960f + W * x1 / t.width:0}, y-from-bottom {a.y + 540f + H * y0 / t.height:0}..{a.y + 540f + H * y1 / t.height:0}"); }
        var numberSize = numberImage.rectTransform.rect.size; var nameSize = nameImage.rectTransform.rect.size;
        bool inFrame = top((UnityEngine.RectTransform)numberImage.transform) <= 1060f && bottom((UnityEngine.RectTransform)nameImage.transform) >= 40f && nameSize.x <= 1700f;
        bool bigEnough = numberSize.y >= 60f && nameSize.y >= 90f;
        bool ok = inFrame && bigEnough && mean >= 3f;
        if (!ok) fails++;
        report.Append($"card\tch{chapter}\t{langs[l]}\t{(painting ? painting.name : "-")}\t{numberSize.y:0}/{nameSize.y:0}\t-\t-\t{top((UnityEngine.RectTransform)numberImage.transform):0}\t-\t{inFrame}\t{mean:0.0}\t{worst:0.0}\t{(ok ? "ok" : (inFrame ? "" : "frame,") + (bigEnough ? "" : "size,") + (mean >= 3f ? "" : "contrast"))}\n");
        shots[$"card_ch{chapter}_{langs[l]}"] = UnityEngine.ImageConversion.EncodeToJPG(shot, 88);
    }
}
foreach (var f in System.IO.Directory.GetFiles(folder, "*.jpg")) System.IO.File.Delete(f);
scores.Sort((a, b) => b.score.CompareTo(a.score));
for (int i = 0; i < scores.Count && i < 14; i++)
    System.IO.File.WriteAllBytes($"{folder}/hard_{i:00}_{scores[i].name}.jpg", shots[scores[i].name]);
foreach (var kv in shots)
    if (kv.Key.StartsWith("card_")) System.IO.File.WriteAllBytes($"{folder}/{kv.Key}.jpg", kv.Value);
System.IO.File.WriteAllText(folder + "/report.tsv", report.ToString());
UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(shot);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity");
return $"{total} checked, {fails} failing, {keys.Count} page keys`n" + inkLog;
