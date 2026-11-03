// N-31 in edit mode: keys, swaps, refusals, the words, saving and restoring. The player's saved keys are put back; nothing else is touched.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder(); int fails = 0;
void Check(string what, bool ok, string detail = "") { if (!ok) fails++; sb.AppendLine((ok ? "ok   " : "FAIL ") + what + (detail.Length > 0 ? "  [" + detail + "]" : "")); }
const string K = "ybr.keys"; bool had = UnityEngine.PlayerPrefs.HasKey(K); string kept = UnityEngine.PlayerPrefs.GetString(K, "");
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
void Restart() { typeof(YBR.Core.GameInput).GetMethod("ResetStatics", flags).Invoke(null, null); YBR.Core.GameInput.EnsureEnabled(); }
System.Func<string, YBR.Core.KeyBindings.Row> Row = YBR.Core.KeyBindings.Find;
string Apply(string t) => YBR.Core.KeyBindings.Apply(t);
int changed = 0; System.Action count = () => changed++; 
try
{
    YBR.Core.KeyBindings.Changed += count;
    YBR.Core.KeyBindings.RestoreDefaults(); Restart();
    var rows = YBR.Core.KeyBindings.Rows;
    Check("14 rows", rows.Count == 14, rows.Count.ToString());
    foreach (var r in rows) Check("default " + r.Id, r.Path == r.DefaultPath, r.Path);
    Check("interact default is F", Row("Interact").Path == "<Keyboard>/f" && YBR.Core.KeyBindings.InteractIsDefault);
    Check("settings default is U", Row("Settings").Path == "<Keyboard>/u");
    Check("default words", Apply("[Bag] [Map] [Settings] [Skip] [SkipMode] [AutoPlay]") == "B M U E I R", Apply("[Bag] [Map] [Settings] [Skip] [SkipMode] [AutoPlay]"));
    Check("move words", Apply("[Move] 移动") == "WASD 移动", Apply("[Move] 移动"));
    Check("F stays F at default", Apply("F  看一看") == "F  看一看");
    Check("unknown token stays", Apply("[Nope]") == "[Nope]");
    var result = YBR.Core.KeyBindings.Assign(Row("Interact"), "<Keyboard>/g", out var with);
    Check("bound", result == YBR.Core.KeyBindings.AssignResult.Bound && with == null, result.ToString());
    Check("effectivePath", YBR.Core.GameInput.Interact.bindings[0].effectivePath == "<Keyboard>/g", YBR.Core.GameInput.Interact.bindings[0].effectivePath);
    Check("prompt follows", Apply("F  看一看") == "G  看一看", Apply("F  看一看"));
    Check("hold prompt follows", Apply("按住 F  上油") == "按住 G  上油");
    Check("objective follows", Apply("上木筏（按 F）") == "上木筏（按 G）" && Apply("Board the raft (press F).") == "Board the raft (press G).");
    Check("a word is not a key", Apply("From Fair F-") == "From Fair G-" && Apply("<color=#F00>Oz</color>") == "<color=#F00>Oz</color>", Apply("From Fair F-"));
    Check("gamepad binding untouched", YBR.Core.GameInput.Interact.bindings[1].effectivePath == "<Gamepad>/buttonWest");
    result = YBR.Core.KeyBindings.Assign(Row("Interact"), "<Keyboard>/g", out with);
    Check("same key", result == YBR.Core.KeyBindings.AssignResult.Same);
    result = YBR.Core.KeyBindings.Assign(Row("Interact"), "<Keyboard>/e", out with);
    Check("swap", result == YBR.Core.KeyBindings.AssignResult.Swapped && with == Row("Skip"), result.ToString());
    Check("swap both ways", Row("Interact").Path == "<Keyboard>/e" && Row("Skip").Path == "<Keyboard>/g", Row("Skip").Path);
    Check("words after swap", Apply("[Skip]") == "G" && Apply("F") == "E");
    foreach (var bad in new[] { "<Keyboard>/escape", "<Keyboard>/enter", "<Keyboard>/upArrow", "<Keyboard>/rightShift", "<Keyboard>/rightAlt" })
    {
        result = YBR.Core.KeyBindings.Assign(Row("Bag"), bad, out with);
        Check("refused " + bad, result == YBR.Core.KeyBindings.AssignResult.Refused && Row("Bag").Path == "<Keyboard>/b", Row("Bag").Path);
    }
    // No two rows share a key.
    var seen = new System.Collections.Generic.HashSet<string>(); bool unique = true; foreach (var r in rows) unique &= seen.Add(r.Path.ToLowerInvariant());
    Check("no two rows share", unique);
    // Saved: as the game starting again finds it.
    Check("saved", UnityEngine.PlayerPrefs.GetString(K, "").Contains("<Keyboard>/g"), UnityEngine.PlayerPrefs.GetString(K, "").Length.ToString());
    Restart();
    Check("kept over a restart", Row("Interact").Path == "<Keyboard>/e" && Row("Skip").Path == "<Keyboard>/g", Row("Interact").Path);
    Check("words after restart", Apply("F") == "E");
    Check("Esc is no row", !System.Linq.Enumerable.Any(YBR.Core.KeyBindings.Rows, r => r.Action == YBR.Core.GameInput.Pause));
    Check("Esc still Esc", YBR.Core.GameInput.Pause.bindings[0].effectivePath == "<Keyboard>/escape");
    int before = changed; YBR.Core.KeyBindings.RestoreDefaults();
    Check("restore tells", changed == before + 1);
    Check("restore clears", !UnityEngine.PlayerPrefs.HasKey(K));
    foreach (var r in YBR.Core.KeyBindings.Rows) Check("restored " + r.Id, r.Path == r.DefaultPath, r.Path);
    Restart();
    Check("default after restart", Row("Interact").Path == "<Keyboard>/f" && Apply("F") == "F");
}
finally
{
    YBR.Core.KeyBindings.Changed -= count;
    if (had) UnityEngine.PlayerPrefs.SetString(K, kept); else UnityEngine.PlayerPrefs.DeleteKey(K);
    UnityEngine.PlayerPrefs.Save();
    typeof(YBR.Core.GameInput).GetMethod("ResetStatics", flags).Invoke(null, null);
}
sb.AppendLine("fails " + fails);
System.IO.File.WriteAllText("D:/GameDev/_eval/n31_test.txt", sb.ToString());
return "fails " + fails;
