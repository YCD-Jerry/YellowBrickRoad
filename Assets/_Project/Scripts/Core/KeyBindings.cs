using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace YBR.Core
{
    /// <summary>
    /// The keys the player chose (N-31, the user, 2026-11-03: 「在设置里头增加一个自定义键盘，让用户选择自己喜爱的操控方式」): the
    /// rows of the keyboard page, their saving, and the words on screen. It all reads one source, the bindings' effectivePath in
    /// GameInput, saved as binding overrides. Each row changes an action's first keyboard key; the others (Right Shift, Enter,
    /// the arrows, Right Alt) stay as they are and can't be taken. Esc is never rebound, so the menu and from it the settings
    /// can always be reached. Text carries "[Bag]" for a key by name; chapter tables still write a bare F for interact, which
    /// follows it here too, so a table must not use a standalone capital F for anything else.
    /// </summary>
    public static class KeyBindings
    {
        const string k_Saved = "ybr.keys";
        const string k_Interact = "<Keyboard>/f";

        public enum AssignResult { Same, Bound, Swapped, Refused }

        public class Row
        {
            public string Id;
            public InputAction Action;
            public int Binding;
            public string DefaultPath;
            public string LabelKey => "key_act_" + Id.ToLowerInvariant();
            public string Path => Action.bindings[Binding].effectivePath;
        }

        static List<Row> s_Rows;
        static StringTable s_Table;
        static bool s_TableAsked;

        /// <summary>A key changed: whatever shows one draws itself again.</summary>
        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Rows = null;
            s_Table = null;
            s_TableAsked = false;
            Changed = null;
        }

        /// <summary>The page's rows, in its order.</summary>
        public static IReadOnlyList<Row> Rows
        {
            get
            {
                if (s_Rows != null && s_Rows.Count > 0 && s_Rows[0].Action == GameInput.Move)
                    return s_Rows;
                s_Rows = new List<Row>();
                void Add(string id, InputAction action, string path)
                {
                    int binding = action.bindings.IndexOf(b => b.path == path);
                    if (binding >= 0)
                        s_Rows.Add(new Row { Id = id, Action = action, Binding = binding, DefaultPath = path });
                }
                Add("Up", GameInput.Move, "<Keyboard>/w");
                Add("Down", GameInput.Move, "<Keyboard>/s");
                Add("Left", GameInput.Move, "<Keyboard>/a");
                Add("Right", GameInput.Move, "<Keyboard>/d");
                Add("Sprint", GameInput.Sprint, "<Keyboard>/leftShift");
                Add("Interact", GameInput.Interact, k_Interact);
                Add("Advance", GameInput.AdvanceAction, "<Keyboard>/space");
                Add("Skip", GameInput.Skip, "<Keyboard>/e");
                Add("StepSkip", GameInput.StepSkip, "<Keyboard>/o");
                Add("SkipMode", GameInput.SkipMode, "<Keyboard>/i");
                Add("AutoPlay", GameInput.AutoPlay, "<Keyboard>/r");
                Add("Map", GameInput.Map, "<Keyboard>/m");
                Add("Settings", GameInput.Settings, "<Keyboard>/u");
                Add("Bag", GameInput.BagKey, "<Keyboard>/b");
                Add("Achievements", GameInput.AchievementsKey, "<Keyboard>/n");
                Add("Hint", GameInput.HintKey, "<Keyboard>/h");
                Add("Cursor", GameInput.ShowCursor, "<Keyboard>/leftAlt");
                return s_Rows;
            }
        }

        public static Row Find(string id)
        {
            foreach (var row in Rows)
                if (row.Id == id)
                    return row;
            return null;
        }

        // ---- Saving ----

        /// <summary>
        /// GameInput calls this as it makes the actions. Saved by row, one "id=path" a line, not as the Input System's override JSON:
        /// that goes by binding id, and bindings made in code get new ids every run, so nothing would match after a restart.
        /// </summary>
        public static void Load()
        {
            string saved = PlayerPrefs.GetString(k_Saved, "");
            if (string.IsNullOrEmpty(saved))
                return;
            foreach (string line in saved.Split('\n'))
            {
                int mark = line.IndexOf('=');
                var row = mark > 0 ? Find(line.Substring(0, mark)) : null;
                if (row != null)
                    row.Action.ApplyBindingOverride(row.Binding, line.Substring(mark + 1));
            }
        }

        static void Save()
        {
            var lines = new List<string>();
            foreach (var row in Rows)
                if (!Same(row.Path, row.DefaultPath))
                    lines.Add(row.Id + "=" + row.Path);
            PlayerPrefs.SetString(k_Saved, string.Join("\n", lines));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Every key back to where the game starts them.</summary>
        public static void RestoreDefaults()
        {
            GameInput.Actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(k_Saved);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ---- Changing a key ----

        /// <summary>
        /// Gives <paramref name="row"/> the key at <paramref name="path"/>. Another row's key: they swap, so no two rows ever share
        /// one. Esc, a second key of some action (Enter, the arrows) or a debug key: refused.
        /// </summary>
        public static AssignResult Assign(Row row, string path, out Row swappedWith)
        {
            swappedWith = null;
            if (Same(row.Path, path))
                return AssignResult.Same;
            if (IsTaken(path))
                return AssignResult.Refused;
            foreach (var other in Rows)
                if (other != row && Same(other.Path, path))
                    swappedWith = other;
            string old = row.Path;
            row.Action.ApplyBindingOverride(row.Binding, path);
            if (swappedWith != null)
                swappedWith.Action.ApplyBindingOverride(swappedWith.Binding, old);
            Save();
            return swappedWith != null ? AssignResult.Swapped : AssignResult.Bound;
        }

        /// <summary>Can't be anyone's: Esc, a key held by something that is not a row.</summary>
        static bool IsTaken(string path)
        {
            if (Same(path, "<Keyboard>/escape"))
                return true;
            if ((Application.isEditor || Debug.isDebugBuild) && (Same(path, "<Keyboard>/l") || Same(path, "<Keyboard>/f5")))
                return true;        // DebugHotkeys
            var rows = Rows;
            foreach (var action in GameInput.Actions.actions)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || !Same(binding.effectivePath, path))
                        continue;
                    bool isRow = false;
                    foreach (var row in rows)
                        isRow |= row.Action == action && row.Binding == i;
                    if (!isRow)
                        return true;
                }
            return false;
        }

        static bool Same(string a, string b) => string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);

        // ---- The words ----

        public static bool InteractIsDefault => Same(Find("Interact")?.Path, k_Interact);

        public static string InteractLabel => LabelOf(Find("Interact"));

        /// <summary>A row's key as the player reads it.</summary>
        public static string LabelOf(Row row)
        {
            if (row == null)
                return string.Empty;
            string path = row.Path;
            AskForTable();
            int slash = path.LastIndexOf('/');
            string key = slash >= 0 ? path.Substring(slash + 1) : path;
            var entry = s_Table != null ? s_Table.GetEntry("key_name_" + key) : null;
            if (entry != null)
                return entry.GetLocalizedString();
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        // The names of the keys come from UI.tsv, read ahead: nothing here may wait for a load (the web can't).
        static void AskForTable()
        {
            if (s_TableAsked || !Application.isPlaying)
                return;
            s_TableAsked = true;
            LocalizationSettings.SelectedLocaleChanged += _ => FetchTable();
            FetchTable();
        }

        static void FetchTable()
        {
            LocalizationSettings.StringDatabase.GetTableAsync("UI").Completed += handle =>
            {
                s_Table = handle.Result;
                Changed?.Invoke();
            };
        }

        static readonly Regex k_Token = new(@"\[(\w+)\]");
        // A bare capital F: not in a word, not a colour in a rich text tag.
        static readonly Regex k_BareF = new(@"(?<![A-Za-z0-9#])F(?![A-Za-z0-9])");

        /// <summary>The text with today's keys in it: "[Bag]" by name, and a bare F if interact has moved off it.</summary>
        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            if (text.IndexOf('[') >= 0)
                text = k_Token.Replace(text, match =>
                {
                    string id = match.Groups[1].Value;
                    if (id == "Move")
                        return MoveKeys();
                    var row = Find(id);
                    return row != null ? LabelOf(row) : match.Value;
                });
            if (!InteractIsDefault)
                text = k_BareF.Replace(text, InteractLabel);
            return text;
        }

        /// <summary>The four walking keys: "WASD" together when they are single letters, else with strokes between.</summary>
        static string MoveKeys()
        {
            string[] labels = { LabelOf(Find("Up")), LabelOf(Find("Left")), LabelOf(Find("Down")), LabelOf(Find("Right")) };
            bool letters = System.Array.TrueForAll(labels, l => l.Length == 1);
            return string.Join(letters ? "" : "/", labels);
        }
    }

    static class BindingListExtensions
    {
        public static int IndexOf(this UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputBinding> bindings, System.Predicate<InputBinding> match)
        {
            for (int i = 0; i < bindings.Count; i++)
                if (match(bindings[i]))
                    return i;
            return -1;
        }
    }
}
