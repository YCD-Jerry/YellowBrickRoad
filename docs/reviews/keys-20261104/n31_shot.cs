// The settings page and keyboard page, built as at run time (BuildKeys), with the tables' words filled by hand. Never saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/keys-20261104"; System.IO.Directory.CreateDirectory(folder);
var map = new System.Collections.Generic.Dictionary<string, string[]>();
foreach (var f in System.IO.Directory.GetFiles("Assets/_Project/Localization/Source", "*.tsv")) foreach (var l in System.IO.File.ReadAllLines(f)) { var c = l.Split('\t'); if (c.Length >= 3) map[c[0]] = new[] { c[1], c[2] }; }
var menu = UnityEngine.Object.FindFirstObjectByType<YBR.UI.MainMenu>(); var so = new UnityEditor.SerializedObject(menu);
var panel = (YBR.UI.SettingsPanel)so.FindProperty("m_SettingsPanel").objectReferenceValue;
var settings = (UnityEngine.CanvasGroup)so.FindProperty("m_Settings").objectReferenceValue;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var canvas = menu.GetComponent<UnityEngine.Canvas>(); var cam = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
var sb = new System.Text.StringBuilder();
try
{
    foreach (var g in menu.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) if (g.transform.parent == settings.transform.parent) g.alpha = g == settings ? 1f : 0f;
    typeof(YBR.UI.SettingsPanel).GetMethod("BuildKeys", flags).Invoke(panel, null);
    var page = (YBR.UI.KeysPage)typeof(YBR.UI.SettingsPanel).GetField("m_Keys", flags).GetValue(panel);
    void Fill(int lang)
    {
        foreach (var t in menu.GetComponentsInChildren<YBR.UI.LocalizedTMP>(true))
        {
            string key = null;
            var st = t.GetComponent<YBR.UI.StaticLabel>();
            if (st != null) key = new UnityEditor.SerializedObject(st).FindProperty("m_Key").stringValue;
            var ls = typeof(YBR.UI.LocalizedTMP).GetField("m_String", flags).GetValue(t) as UnityEngine.Localization.LocalizedString;
            if (ls != null && ls.TableEntryReference.Key != null) key = ls.TableEntryReference.Key;
            if (key != null && map.TryGetValue(key, out var v)) t.Text.text = YBR.Core.KeyBindings.Apply(v[lang]);
        }
    }
    void Shoot(string name) { UnityEngine.Canvas.ForceUpdateCanvases(); var rt = new UnityEngine.RenderTexture(1920, 1080, 24); cam.targetTexture = rt; cam.Render(); cam.Render(); var old = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(folder + "/" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); UnityEngine.RenderTexture.active = old; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); }
    foreach (var (tag, lang) in new[] { ("zh", 0), ("en", 1) })
    {
        typeof(YBR.UI.SettingsPanel).GetMethod("Sync", flags)?.Invoke(panel, null);
        Fill(lang); Shoot("settings_" + tag);
        typeof(YBR.UI.SettingsPanel).GetMethod("OpenKeys", flags).Invoke(panel, null);
        Fill(lang); Shoot("keys_" + tag);
        panel.CloseKeys();
    }
    sb.AppendLine("rows " + YBR.Core.KeyBindings.Rows.Count);
}
catch (System.Exception e) { sb.AppendLine("ERROR " + e); }
finally { UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity"); }
return sb.ToString();
