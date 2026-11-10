// English end card (user, 2026-11-10: "Jerry @ycdjry"): the same as shot_menu3.cs with the page in English and no 试玩链接 line.
// End card (user, 2026-11-10): the real title page; the language button gone; the play link (ART-360 lettering) where "开始旅程" stands;
// on a bar the link and "黄砖路之旅" fade out and the name and handle (ART-360) fade in, the two lines close together, the name a little
// lower than the subtitle was. The lettering is shown by the page's own RawImages; nothing in the project is changed.
var every = EVERY; var suffix = "SUFFIX";
const string DIR = @"D:\GameDev\YellowBrickRoad\SourceArt\concept\lettering\";
UnityEngine.GameObject Find(string path)
{
    foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
    {
        var p = t.name; var x = t; for (int k = 0; k < 3 && x.parent != null; k++) { x = x.parent; p = x.name + "/" + p; }
        if (p.EndsWith(path)) return t.gameObject;
    }
    return null;
}
UnityEngine.Texture2D Load(string file) { var tx = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, true); UnityEngine.ImageConversion.LoadImage(tx, System.IO.File.ReadAllBytes(DIR + file)); tx.wrapMode = UnityEngine.TextureWrapMode.Clamp; return tx; }
float SS(float a, float b, float x) { float t = UnityEngine.Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    // English, for this page only: the locale is set directly, not through GameSettings, so the saved language (ybr.language) is untouched.
    var prefBefore = UnityEngine.PlayerPrefs.GetString("ybr.language", "<none>");
    // The game's own switch (MainMenu.CycleLanguage) without its Save(): the page turns English the way the game does it (logo, subtitle,
    // layout), and nothing is written to PlayerPrefs.
    var langBefore = YBR.Core.GameSettings.Language;
    YBR.Core.GameSettings.Language = "en"; YBR.Core.GameSettings.Apply();
    for (int i = 0; i < 90; i++) yield return null;
    var lang = Find("Title/Language"); if (lang != null) lang.SetActive(false);
    var settings = Find("Title/Column/Settings"); if (settings != null) settings.SetActive(false);     // user: the Settings button goes too
    var startArt = Find("Start/Label/Lettering").GetComponent<UnityEngine.UI.RawImage>();
    var subArt = Find("Subtitle/Text/Lettering").GetComponent<UnityEngine.UI.RawImage>();
    foreach (var ll in UnityEngine.Object.FindObjectsByType<YBR.UI.LetteringLabel>(UnityEngine.FindObjectsSortMode.None)) ll.enabled = false;
    // A RawImage like `like`, showing `tex` at `height` (in the page's units) with its own aspect, centred at screen point (x, y).
    UnityEngine.UI.RawImage Art(UnityEngine.UI.RawImage like, UnityEngine.Texture2D tex, float height, float x, float y)
    {
        var go = UnityEngine.Object.Instantiate(like.gameObject, like.transform.parent);
        var im = go.GetComponent<UnityEngine.UI.RawImage>(); im.texture = tex; im.enabled = true;
        var rt = im.rectTransform; rt.sizeDelta = new UnityEngine.Vector2(height * tex.width / tex.height, height); rt.position = new UnityEngine.Vector3(x, y, 0f);
        return im;
    }
    float startH = startArt.rectTransform.rect.height, subH = subArt.rectTransform.rect.height, scale = startArt.rectTransform.lossyScale.y;
    var sp = startArt.rectTransform.position; var bp = subArt.rectTransform.position;
    startArt.enabled = false;
    var link = Art(startArt, Load("LT_promo_link_v2.png"), startH * LINKSCALE, sp.x, sp.y);
    // The name a little below where the subtitle stood, the handle close under it.
    float nameH = subH * NAMESCALE, handleH = subH * HANDLESCALE;
    float nameY = bp.y - NAMEDROP * scale;
    var name = Art(subArt, Load("LT_promo_name_en_v2.png"), nameH, bp.x, nameY);
    var handle = Art(subArt, Load("LT_promo_handle_en_v2.png"), handleH, bp.x, nameY - (nameH + handleH) * 0.5f * scale - GAP * scale);
    void Alpha(UnityEngine.UI.Graphic g, float a) { var col = g.color; col.a = a; g.color = col; }
    const int SWAP = SWAPFRAME;            // on a bar of the waltz (3 bars into the card)
    for (int f = 0; f < 60 * 9; f++)
    {
        float outA = 1f - SS(SWAP, SWAP + 30, f), inA = SS(SWAP + 24, SWAP + 60, f);
        Alpha(link, outA); Alpha(subArt, outA); Alpha(name, inA); Alpha(handle, inA);
        Keys(); yield return end; if (Keep(f, every)) Grab("menu_en" + suffix, f);
    }
    YBR.Core.GameSettings.Language = langBefore; YBR.Core.GameSettings.Apply();
    Finish("menu_en done; english " + YBR.Core.GameSettings.IsEnglish + "; pref before " + prefBefore + " after " + UnityEngine.PlayerPrefs.GetString("ybr.language", "<none>") + "; startH " + startH + " subH " + subH + " scale " + scale + " start " + sp + " sub " + bp);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
