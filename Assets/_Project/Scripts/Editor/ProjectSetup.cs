using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.TextCore.LowLevel;

namespace YBR.EditorTools
{
    /// <summary>
    /// One-click project setup that is safe to re-run: TMP resources, the Chinese font asset,
    /// locales, and string tables imported from the TSV files under Localization/Source.
    /// </summary>
    public static class ProjectSetup
    {
        public const string LocalizationRoot = "Assets/_Project/Localization";
        const string k_SourceDir = LocalizationRoot + "/Source";
        const string k_TablesDir = LocalizationRoot + "/Tables";
        const string k_LocalesDir = LocalizationRoot + "/Locales";
        const string k_FontSource = LocalizationRoot + "/Fonts/NotoSansSC-Regular.otf";
        public const string FontAssetPath = LocalizationRoot + "/Fonts/NotoSansSC SDF.asset";

        static readonly string[] k_LocaleCodes = { "zh-Hans", "en" };

        [MenuItem("YBR/Setup/1. Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0)
            {
                Debug.Log("[YBR] TMP essentials already imported.");
                return;
            }
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        [MenuItem("YBR/Setup/2. Create Font Asset")]
        public static void CreateFontAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null)
            {
                Debug.Log("[YBR] Font asset already exists.");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(k_FontSource);
            if (font == null)
            {
                Debug.LogError($"[YBR] Missing font file at {k_FontSource}");
                return;
            }

            // Dynamic so any character used in the string tables renders; a static subset comes before web release.
            var fontAsset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fontAsset.name = "NotoSansSC SDF";
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
            fontAsset.atlasTextures[0].name = "NotoSansSC SDF Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            fontAsset.material.name = "NotoSansSC SDF Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Created " + FontAssetPath);
        }

        [MenuItem("YBR/Setup/3. Import Localization Tables")]
        public static void ImportLocalization()
        {
            EnsureFolder(k_TablesDir);
            EnsureFolder(k_LocalesDir);

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, LocalizationRoot + "/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            foreach (var code in k_LocaleCodes)
            {
                var id = new LocaleIdentifier(code);
                if (LocalizationEditorSettings.GetLocale(id) != null)
                    continue;
                var locale = Locale.CreateLocale(id);
                AssetDatabase.CreateAsset(locale, $"{k_LocalesDir}/{code}.asset");
                LocalizationEditorSettings.AddLocale(locale);
            }

            // Command line first, then the player's system language, then Chinese.
            var selectors = settings.GetStartupLocaleSelectors();
            selectors.Clear();
            selectors.Add(new CommandLineLocaleSelector());
            selectors.Add(new SystemLocaleSelector());
            selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier("zh-Hans") });
            EditorUtility.SetDirty(settings);

            foreach (var path in Directory.GetFiles(k_SourceDir, "*.tsv"))
                ImportTable(path);

            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Localization tables imported.");
        }

        static void ImportTable(string tsvPath)
        {
            string name = Path.GetFileNameWithoutExtension(tsvPath);
            var collection = LocalizationEditorSettings.GetStringTableCollection(name)
                             ?? LocalizationEditorSettings.CreateStringTableCollection(name, k_TablesDir);

            var lines = File.ReadAllLines(tsvPath);
            var header = lines[0].Split('\t');
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                var columns = line.Split('\t');
                string key = columns[0].Trim();
                for (int c = 1; c < header.Length && c < columns.Length; c++)
                {
                    var table = collection.GetTable(new LocaleIdentifier(header[c].Trim())) as StringTable;
                    if (table == null)
                        continue;
                    var entry = table.GetEntry(key);
                    if (entry == null)
                        table.AddEntry(key, columns[c]);
                    else
                        entry.Value = columns[c];
                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
            EditorUtility.SetDirty(collection);
        }

        public static void ImportUiOnly()
        {
            ImportTable(Path.Combine(k_SourceDir, "UI.tsv"));
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            if (collection != null)
                LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
