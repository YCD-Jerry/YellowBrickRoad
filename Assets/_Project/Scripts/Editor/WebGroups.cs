using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using YBR.Narrative;
using YBR.UI;
using UnityEngine;
using YBR.WorldMap;
using Debug = UnityEngine.Debug;

namespace YBR.EditorTools
{
    /// <summary>
    /// What makes a web build split (docs/WEB_PACKAGING.md): only for the length of a build, only in the clean release clone,
    /// and all of it from this file, so the same commit gives the same result and nothing is ever edited by hand there. It marks the
    /// packed scenes as Addressables and takes them off the build's scene list, tells the web platform to really compress the
    /// pictures whose "High Quality" setting comes out uncompressed, and empties the WorldWarmup list. Restore() puts every file back
    /// from git. Windows and the main project never see any of it.
    /// </summary>
    public static class WebGroups
    {
        /// <summary>
        /// Step 2 of the plan: every scene leaves the data file but Boot. A scene in the build's list and in a pack both would store what they share
        /// twice (measured in step 1: 533 MB in the Chapter 7 pack was in the data file too), so nothing that matters may stay behind.
        /// </summary>
        const string k_SharedPrefix = "Web_Shared_";
        /// <summary>Sets of scenes sharing less than this between them go together in one group: the whole set would be downloaded for a few bytes otherwise.</summary>
        const long k_SmallSet = 2L * 1024 * 1024;
        /// <summary>
        /// Scenes only some players ever open, downloaded only then (the balloon ride, ChapterFlow.RideScene, by WorldStreamer.OpenRide through
        /// ContentGate): a pack of their own like every scene, but left out of the grouping of shared assets (PackScenes).
        /// </summary>
        static readonly HashSet<string> k_OnDemandScenes = new(StringComparer.Ordinal) { YBR.Core.ChapterFlow.RideScene };
        /// <summary>
        /// Scenes downloaded only for the ride that do take part in the grouping (the Emerald City the balloon rises from, ChapterFlow.CityScene): what
        /// it shares with Chapters 6 and 8 is split from what only they use, so the ride downloads the city's looks and not its people. A set with one
        /// of these in it never goes into Web_Shared_Small.
        /// </summary>
        static readonly HashSet<string> k_NeverSmallScenes = new(StringComparer.Ordinal) { YBR.Core.ChapterFlow.CityScene, "Ch0_Prologue", YBR.Core.ContentGate.HomecomingAddress };

        const string k_GroupPrefix = "Web_";
        const string k_Project = "Assets/_Project";
        const string k_MapPrefab = "Assets/_Project/Scenes/WebChapterMap.prefab";
        const string k_SettingsPrefab = "Assets/_Project/Scenes/WebMenuSettings.prefab";
        const string k_AchievementsPrefab = "Assets/_Project/Scenes/WebMenuAchievements.prefab";
        const string k_TitleFonts = "Assets/_Project/Scenes/WebTitleFonts";
        static readonly Dictionary<string, string> k_MenuPrefabs = new()
        {
            [k_MapPrefab] = ChapterMapPage.Address,
            [k_SettingsPrefab] = MenuSettingsPage.Address,
            [k_AchievementsPrefab] = MenuAchievementsPage.Address,
        };
        const string k_MainMenu = "MainMenu";
        const string k_HomecomingFolder = k_Project + "/Scenes/WebHomecoming";
        const string k_Warmup = "Assets/_Project/Resources/WorldWarmup.asset";
        const string k_Addressables = "Assets/AddressableAssetsData";
        const string k_SceneList = "ProjectSettings/EditorBuildSettings.asset";
        /// <summary>Only put back at the start: every build writes it (ApplySettings), and WebBuild sets what it needs again anyway.</summary>
        const string k_PlayerSettings = "ProjectSettings/ProjectSettings.asset";
        const string k_CloneFolder = "YBR_Release";
        const string k_WebPlatform = "WebGL";
        const string k_ManifestPath = "Builds/WebStep1Notes/web_split_manifest.txt";
        const string k_ProbePath = "Builds/WebStep1Notes/web_split_probe.txt";

        /// <summary>Survives a domain reload during the build. Only then does Restore touch anything: a refused Apply changed nothing, and its files aren't ours.</summary>
        const string k_AppliedKey = "YBR.WebGroups.Applied";

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        /// <summary>Makes the changes for a split build. Throws, having changed nothing, anywhere but the clone.</summary>
        public static void Apply()
        {
            RequireCleanClone();
            SessionState.SetBool(k_AppliedKey, true);
            var manifest = new StringBuilder();
            manifest.AppendLine("commit: " + Git("rev-parse HEAD").Trim());
            EmptyWarmup(manifest);
            CompressPictures(manifest);
            CompressTitleLettering(manifest);
            ReduceWebArt(manifest);
            CompressAudio(manifest);
            SplitChapterAudio(manifest);
            ExtractHomecoming();
            ExtractChapterMap();
            MenuBuilder.BuildBoot();
            PackScenes(manifest);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(k_ManifestPath)!);
            File.WriteAllText(k_ManifestPath, manifest.ToString());
            Debug.Log("[YBR] WebGroups applied:\n" + manifest);
        }

        /// <summary>Everything Apply changed goes back to what git has. Safe to call after a failed Apply.</summary>
        public static void Restore()
        {
            if (!SessionState.GetBool(k_AppliedKey, false))
                return;
            RequireClone();
            Git($"checkout -- \"{k_Addressables}\" \"{k_Project}\" \"{k_SceneList}\"");
            var generated = k_MenuPrefabs.Keys.Append(k_HomecomingFolder).Append(k_TitleFonts).Append(MenuBuilder.BootPath).Append(k_Addressables);
            Git("clean -fdq -- " + string.Join(" ", generated.SelectMany(path => new[] { $"\"{path}\"", $"\"{path}.meta\"" })));
            SessionState.EraseBool(k_AppliedKey);
            AssetDatabase.Refresh();
            Debug.Log("[YBR] WebGroups restored from git.");
        }

        /// <summary>
        /// A few minutes, no build: applies the picture rule, reports what each picture really became on the web platform, restores.
        /// Run it with -buildTarget WebGL in the clone (-executeMethod YBR.EditorTools.WebGroups.Probe) before spending a whole build on it.
        /// </summary>
        public static void Probe()
        {
            RequireCleanClone();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("Probe needs -buildTarget WebGL: it reads the imported format of the active platform.");
            SessionState.SetBool(k_AppliedKey, true);
            try
            {
                var report = new StringBuilder();
                CompressPictures(report);
                // Its own folder: Builds/Web and Builds/Windows are what the user tests.
                Directory.CreateDirectory(Path.GetDirectoryName(k_ProbePath)!);
                File.WriteAllText(k_ProbePath, report.ToString());
                Debug.Log("[YBR] WebGroups probe:\n" + report);
            }
            finally
            {
                Restore();
            }
        }

        static void RequireClone()
        {
            if (Path.GetFileName(ProjectRoot) != k_CloneFolder)
                throw new InvalidOperationException($"WebGroups only runs in the release clone ({k_CloneFolder}), not in {ProjectRoot}.");
        }

        /// <summary>
        /// Puts the clone back at its commit, so the same commit gives the same result. Nobody edits the clone by hand, so what a build leaves behind is noise: the
        /// fonts' cleared atlases, the settings' hash, two materials' legacy colour (all seen after the web baseline). Changed code is not noise: that refuses, as
        /// bringing it back would recompile under this very method. Untracked files don't count: Unity writes the meta files of folders git doesn't list.
        /// </summary>
        static void RequireCleanClone()
        {
            RequireClone();
            string dirty = Git($"status --porcelain --untracked-files=no -- \"{k_Addressables}\" \"{k_Project}\" \"{k_SceneList}\" \"{k_PlayerSettings}\"").Trim();
            if (dirty.Length == 0)
                return;
            var code = dirty.Split('\n').Select(line => line.Trim().Trim('"')).Where(line => line.EndsWith(".cs") || line.EndsWith(".asmdef")).ToList();
            if (code.Count > 0)
                throw new InvalidOperationException("The clone has changed code, which nothing here should have done:\n" + string.Join("\n", code));
            Git($"checkout -- \"{k_Addressables}\" \"{k_Project}\" \"{k_SceneList}\" \"{k_PlayerSettings}\"");
            AssetDatabase.Refresh();
            Debug.Log("[YBR] WebGroups put these back to the commit first:\n" + dirty);
        }

        static void EmptyWarmup(StringBuilder manifest)
        {
            var warmup = AssetDatabase.LoadAssetAtPath<WorldWarmup>(k_Warmup);
            if (warmup == null)
            {
                manifest.AppendLine("warmup: none");
                return;
            }
            warmup.Fill(new UnityEngine.Object[0]);
            EditorUtility.SetDirty(warmup);
            manifest.AppendLine("warmup: emptied");
        }

        static void CompressAudio(StringBuilder report)
        {
            const float quality = 0.25f;
            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { k_Project }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                        continue;

                    // Unity encodes Web audio as AAC. Keep the existing load type and channel settings.
                    var settings = importer.GetOverrideSampleSettings(k_WebPlatform);
                    settings.quality = Mathf.Min(settings.quality, quality);
                    if (!importer.SetOverrideSampleSettings(k_WebPlatform, settings))
                    {
                        // Some Web import formats do not accept an override. The clone is restored after building.
                        settings = importer.defaultSampleSettings;
                        settings.quality = Mathf.Min(settings.quality, quality);
                        importer.defaultSampleSettings = settings;
                    }

                    importer.SaveAndReimport();
                    count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            report.AppendLine($"audio clips with Web compression quality capped at {quality:P0}: {count}");
        }

        static void ReduceWebArt(StringBuilder report)
        {
            const string art = k_Project + "/Art/";
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[]
                { art + "Environment", art + "Characters", art + "Props", art + "UI" })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(path => path, StringComparer.Ordinal);
            // Quantize static scenery without removing vertices, triangles, material slots or colliders.
            string[] staticModels =
            {
                "Environment/Ch6/City/SM_EC2_PalaceBody.fbx",
                "Environment/Ch6/City/SM_EC2_HighA.fbx",
                "Environment/Ch6/City/SM_EC2_HighB.fbx",
                "Environment/Ch6/City/SM_EC2_FarCity.fbx",
                "Environment/Ch7/Castle/SM_CastleWalls_v2.fbx",
            };
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in textures)
                {
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                        continue;
                    int limit = WebArtSize(path.Substring(art.Length), importer);
                    if (limit == 0)
                        continue;
                    importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                    var web = importer.GetPlatformTextureSettings(k_WebPlatform);
                    int originalLimit = web.overridden ? web.maxTextureSize : importer.maxTextureSize;
                    if (Math.Min(Math.Max(width, height), originalLimit) <= limit)
                        continue;
                    web.overridden = true;
                    web.maxTextureSize = limit;
                    web.resizeAlgorithm = TextureResizeAlgorithm.Mitchell;
                    web.format = TextureImporterFormat.Automatic;
                    web.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformTextureSettings(web);
                    importer.SaveAndReimport();
                    report.AppendLine($"web texture: {width}x{height}, max {limit}: {path}");
                }
                foreach (string model in staticModels)
                {
                    if (AssetImporter.GetAtPath(art + model) is not ModelImporter importer)
                        throw new InvalidOperationException($"Missing Web scenery model: {model}");
                    importer.meshCompression = ModelImporterMeshCompression.High;
                    importer.SaveAndReimport();
                    report.AppendLine($"web model mesh compression: High: {model}");
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            foreach (string file in new[] { "Ch5_FarForest_Tile.asset", "Ch6_FarForest.asset" })
            {
                string path = art + "Graybox/" + file;
                foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                {
                    MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.High);
                    EditorUtility.SetDirty(mesh);
                }
                report.AppendLine($"web distant forest mesh compression: High: {path}");
            }
            AssetDatabase.SaveAssets();
        }

        static int WebArtSize(string relativePath, TextureImporter importer)
        {
            string name = Path.GetFileNameWithoutExtension(relativePath);
            if (relativePath.StartsWith("UI/", StringComparison.Ordinal))
            {
                if (name.StartsWith("UI_MapStop_", StringComparison.Ordinal))
                    return 256;
                if (name is "UI_MenuBackground" or "UI_MapBackdrop" or "UI_SettingsBook")
                    return 1024;
                if (name.StartsWith("UI_Logo_", StringComparison.Ordinal))
                    return 512;
                return 0;
            }
            if (importer.isReadable || importer.textureShape != TextureImporterShape.Texture2D ||
                importer.textureType is not (TextureImporterType.Default or TextureImporterType.NormalMap))
                return 0;
            if (new[] { "height", "splat", "control", "density", "lookup", "lightmap", "gradient" }
                .Any(term => name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0))
                return 0;
            if (importer.textureType == TextureImporterType.NormalMap ||
                name.EndsWith("_MetallicSmoothness", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("_Occlusion", StringComparison.OrdinalIgnoreCase))
                return 512;
            return 1024;
        }

        static void CompressTitleLettering(StringBuilder report)
        {
            const string ui = k_Project + "/Art/UI/";
            foreach (string name in new[] { "UI_Logo_en.png", "UI_Logo_zh.png", "Lettering/LT_menu_subtitle_en.png", "Lettering/LT_menu_subtitle_zh.png" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(ui + name);
                var web = importer.GetPlatformTextureSettings(k_WebPlatform);
                web.overridden = true;
                web.maxTextureSize = Math.Min(importer.maxTextureSize, 1024);
                web.resizeAlgorithm = TextureResizeAlgorithm.Mitchell;
                importer.SetPlatformTextureSettings(web);
                importer.SaveAndReimport();
                report.AppendLine($"title lettering capped at {web.maxTextureSize}px: {name}");
            }
        }

        // Shared traversal, companion and UI cues can be used anywhere on the road.
        const string k_RoadCues = "SFX-01 SFX-02 SFX-06 SFX-23 SFX-24 SFX-25 SFX-31 SFX-81 SFX-82 SFX-83 SFX-84 SFX-85 SFX-87 SFX-120 SFX-121 SFX-122 SFX-130 SFX-131 SFX-132 SFX-133 SFX-165 SFX-166 SFX-167 UI-";
        const string k_OzBeds = "AMB-01 AMB-10 AMB-12";
        const string k_MusicFallbacks = "MUS-02 MUS-06";
        static readonly string[] k_ChapterCrossCues =
        {
            // The prologue keeps only cues used by its story, player, Toto and UI.
            "AMB-01 AMB-03 AMB-04 AMB-05 MUS-C0_ MUS-03 MUS-04 MUS-05 MUS-06 SFX-01 SFX-02 SFX-03 SFX-04 SFX-05 SFX-06 SFX-08 SFX-09 SFX-10 SFX-12 SFX-13 SFX-14 SFX-15 SFX-16 SFX-17 SFX-18 SFX-19 SFX-20 SFX-21 SFX-22 SFX-23 SFX-24 SFX-25 SFX-81 SFX-82 SFX-84 SFX-85 SFX-87 SFX-130 SFX-131 SFX-132 SFX-133 UI-",
            "SFX-03 SFX-08 SFX-09 SFX-10 SFX-11",
            "SFX-22",
            "SFX-08 SFX-32 SFX-34_vanish_a SFX-35",
            "SFX-56_chop SFX-56_fall",
            "SFX-34_vanish_a",
            "SFX-15 SFX-24",
            "SFX-03_stick SFX-04 SFX-08 SFX-12 SFX-40 SFX-41 SFX-56_chop SFX-56_fall SFX-62_corn_rustle",
            "MUS-72 MUS-74 SFX-11 SFX-14 SFX-18 SFX-24 SFX-40 SFX-70 SFX-95 SFX-98 SFX-99",
        };

        static void SplitChapterAudio(StringBuilder manifest)
        {
            var clips = AudioArt.Clips();
            var road = SelectAudio(clips, k_RoadCues + " " + k_OzBeds + " " + k_MusicFallbacks).ToArray();
            foreach (var entry in EditorBuildSettings.scenes.Where(entry => entry.enabled))
            {
                string name = Path.GetFileNameWithoutExtension(entry.path);
                bool world = name == WorldLayout.WorldScene;
                bool ride = name == YBR.Core.ChapterFlow.RideScene;
                int chapter = name.StartsWith("Ch", StringComparison.Ordinal) && name.Length > 3 && name[3] == '_'
                    ? name[2] - '0' : -1;
                if (!world && !ride && (chapter < 0 || chapter >= k_ChapterCrossCues.Length))
                    continue;

                var scene = EditorSceneManager.OpenScene(entry.path);
                var roots = scene.GetRootGameObjects();
                if (ride)
                {
                    var director = roots.SelectMany(root => root.GetComponentsInChildren<BalloonRideDirector>(true)).Single();
                    SetAudioClips(director, "m_RideAudio", SelectAudio(clips, "MUS-83 AMB-04 AMB-05").ToArray());
                }
                else if (world)
                {
                    var director = roots.SelectMany(root => root.GetComponentsInChildren<YBR.Audio.AudioDirector>(true)).Single();
                    SetAudioClips(director, "m_Clips", road);
                }
                else
                {
                    var cross = SelectAudio(clips, k_ChapterCrossCues[chapter]);
                    var tile = roots.SelectMany(root => root.GetComponentsInChildren<ChunkRoot>(true)).SingleOrDefault();
                    if (chapter == 0)
                    {
                        if (!clips.Any(clip => clip.name.StartsWith("MUS-C0_", StringComparison.Ordinal)))
                            cross = cross.Concat(SelectAudio(clips, "MUS-01_intro MUS-02_fetch"));
                    }
                    else
                    {
                        string folder = $"{k_Project}/Audio/Ch{chapter}/";
                        cross = cross.Concat(clips.Where(clip => AssetDatabase.GetAssetPath(clip).StartsWith(folder, StringComparison.Ordinal)));
                    }

                    var chapterClips = (tile == null && chapter != 0 ? cross.Concat(road) : tile != null ? cross.Except(road) : cross)
                        .Distinct().ToArray();
                    if (tile != null)
                        SetAudioClips(tile, "m_ChapterAudio", chapterClips);
                    else
                    {
                        var director = roots.SelectMany(root => root.GetComponentsInChildren<YBR.Audio.AudioDirector>(true)).Single();
                        SetAudioClips(director, "m_Clips", chapterClips);
                    }
                    manifest.AppendLine($"chapter audio: {name}: {chapterClips.Length} clips");
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save audio references in {entry.path}.");
            }
        }

        static IEnumerable<AudioClip> SelectAudio(IEnumerable<AudioClip> clips, string cueList)
        {
            string[] cues = cueList.Split(' ');
            return clips.Where(clip => cues.Any(cue => YBR.Audio.AudioDirector.MatchesCue(clip.name, cue)));
        }

        static void SetAudioClips(Component component, string propertyName, AudioClip[] clips)
        {
            var serialized = new SerializedObject(component);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The pictures set to "High Quality" come out RGBA32 or RGB24 when they aren't power of two (measured: all 96 in the Windows build, the same in the web
        /// build). Plain "Compressed" gives DXT on non power of two pictures whose sides are multiples of 4 (measured: 64 of 64). So on the web platform only,
        /// the "High Quality" ones become "Compressed". A side that isn't a multiple of 4 can't be block compressed and stays as it is: they are listed.
        /// </summary>
        static void CompressPictures(StringBuilder report)
        {
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { k_Project })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToList();
            var changed = new List<string>();
            var mipsOff = new List<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in paths)
                {
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer
                        || importer.textureCompression != TextureImporterCompression.CompressedHQ)
                        continue;
                    if (TurnMipsOffToCompress(importer))
                        mipsOff.Add(path);
                    var web = importer.GetPlatformTextureSettings(k_WebPlatform);
                    web.overridden = true;
                    web.maxTextureSize = importer.maxTextureSize;
                    web.format = TextureImporterFormat.Automatic;
                    web.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformTextureSettings(web);
                    importer.SaveAndReimport();
                    changed.Add(path);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            report.AppendLine($"pictures set to Compressed for the web: {changed.Count}");
            report.AppendLine($"mips turned off so they can be compressed: {mipsOff.Count}");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                return;
            var formats = new Dictionary<TextureFormat, int>();
            var uncompressed = new List<string>();
            foreach (var path in changed)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null)
                    continue;
                formats.TryGetValue(texture.format, out int count);
                formats[texture.format] = count + 1;
                if (texture.format is TextureFormat.RGBA32 or TextureFormat.RGB24 or TextureFormat.ARGB32)
                    uncompressed.Add($"{path} {texture.width}x{texture.height} {texture.format}");
            }
            foreach (var pair in formats.OrderBy(p => p.Key.ToString(), StringComparer.Ordinal))
                report.AppendLine($"  {pair.Key}: {pair.Value}");
            report.AppendLine($"still uncompressed: {uncompressed.Count}");
            foreach (var line in uncompressed)
                report.AppendLine("  " + line);
        }

        /// <summary>
        /// Off: the pictures stay uncompressed on the web, as before. On: mips go for the ones that only lack them (measured 2026-11-10: a picture that isn't a
        /// power of two and has mips is never compressed, in the web build and the Windows one alike; without mips and with sides a multiple of 4 it is).
        /// The size can't change instead: LetteringLabel, ChoiceLettering, MainMenu and the ending size themselves from the picture's width and height, and
        /// their crops were measured on it when the scenes were built. The cost is rougher edges where a picture is drawn well below its size: look in the browser.
        /// </summary>
        const bool k_MipsOffToCompress = true;

        static bool TurnMipsOffToCompress(TextureImporter importer)
        {
            if (!k_MipsOffToCompress || !importer.mipmapEnabled || importer.textureType == TextureImporterType.Sprite)
                return false;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            bool powerOfTwo = Mathf.IsPowerOfTwo(width) && Mathf.IsPowerOfTwo(height);
            bool fits = Mathf.Max(width, height) <= importer.maxTextureSize;      // a picture scaled down on import has other sides
            if (powerOfTwo || !fits || width % 4 != 0 || height % 4 != 0)
                return false;
            importer.mipmapEnabled = false;
            return true;
        }

        static string PackedSceneName(string path) => path.StartsWith(k_HomecomingFolder + "/", StringComparison.Ordinal)
            ? YBR.Core.ContentGate.HomecomingAddress
            : Path.GetFileNameWithoutExtension(path);

        static void ExtractHomecoming()
        {
            string name = YBR.Core.ChapterFlow.Scenes[0];
            string original = $"{k_Project}/Scenes/{name}.unity";
            // Preserve the scene name because music, progress and the pause menu use it.
            string copy = $"{k_HomecomingFolder}/{name}.unity";
            AssetDatabase.CreateFolder(k_Project + "/Scenes", "WebHomecoming");
            if (!AssetDatabase.CopyAsset(original, copy))
                throw new InvalidOperationException("Could not copy the farm for the Web homecoming.");
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(copy, true)).ToArray();

            var scene = EditorSceneManager.OpenScene(original);
            var switcher = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Ch8HomeAgain>(true)).Single();
            var home = new SerializedObject(switcher).FindProperty("m_Home");
            var roots = Enumerable.Range(0, home.arraySize)
                .Select(i => (GameObject)home.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            var director = new SerializedObject(roots.Select(root => root.GetComponent<Ch8Director>()).Single(d => d != null));
            var body = director.FindProperty("m_HomeBody").objectReferenceValue;
            var pat = director.FindProperty("m_PatToto").objectReferenceValue as Component;
            if (body != null)
                UnityEngine.Object.DestroyImmediate(body);
            if (pat != null)
                UnityEngine.Object.DestroyImmediate(pat.gameObject);
            foreach (var root in roots)
                UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Web prologue without the homecoming.");
        }

        static void ExtractChapterMap()
        {
            var scene = EditorSceneManager.OpenScene(MenuBuilder.ScenePath);
            var menu = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MainMenu>(true)).Single();
            var source = new SerializedObject(menu);
            var mapProperty = source.FindProperty("m_Map");
            var map = (CanvasGroup)mapProperty.objectReferenceValue;
            var page = new SerializedObject(map.gameObject.AddComponent<ChapterMapPage>());
            var property = page.GetIterator();
            for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
            {
                if (property.name == "m_Script")
                    continue;
                var original = source.FindProperty(property.name);
                page.CopyFromSerializedProperty(original);
                if (original.isArray)
                    original.ClearArray();
                else
                    original.objectReferenceValue = null;
            }
            page.ApplyModifiedPropertiesWithoutUndo();
            source.FindProperty("m_MapParent").objectReferenceValue = map.transform.parent;
            source.FindProperty("m_MapSibling").intValue = map.transform.GetSiblingIndex();
            mapProperty.objectReferenceValue = null;
            source.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.SaveAsPrefabAsset(map.gameObject, k_MapPrefab) == null)
                throw new InvalidOperationException("Could not package the chapter map prefab.");
            UnityEngine.Object.DestroyImmediate(map.gameObject);
            ExtractMenuPage<MenuSettingsPage>(source, "m_Settings", k_SettingsPrefab);
            ExtractMenuPage<MenuAchievementsPage>(source, "m_Achievements", k_AchievementsPrefab);
            CreateTitleFonts(((CanvasGroup)source.FindProperty("m_Title").objectReferenceValue).gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the split main menu scene.");
        }

        static void ExtractMenuPage<T>(SerializedObject source, string field, string path) where T : Component
        {
            var screenProperty = source.FindProperty(field);
            var screen = (CanvasGroup)screenProperty.objectReferenceValue;
            var page = new SerializedObject(screen.gameObject.AddComponent<T>());
            var property = page.GetIterator();
            for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
            {
                if (property.name == "m_Script")
                    continue;
                var original = source.FindProperty(property.name);
                page.CopyFromSerializedProperty(original);
                if (original.isArray)
                    original.ClearArray();
                else
                    original.objectReferenceValue = null;
            }
            page.ApplyModifiedPropertiesWithoutUndo();
            screenProperty.objectReferenceValue = null;
            source.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.SaveAsPrefabAsset(screen.gameObject, path) == null)
                throw new InvalidOperationException($"Could not package menu page {field}.");
            UnityEngine.Object.DestroyImmediate(screen.gameObject);
        }

        static void CreateTitleFonts(GameObject title)
        {
            AssetDatabase.CreateFolder("Assets/_Project/Scenes", "WebTitleFonts");
            var keys = new HashSet<string> { "menu_title", "menu_subtitle", "menu_start", "menu_achievements", "menu_settings" };
            var words = File.ReadLines(k_Project + "/Localization/Source/UI.tsv")
                .Select(line => line.Split('\t')).Where(row => row.Length > 1 && keys.Contains(row[0]))
                .SelectMany(row => row.Skip(1));
            string glyphs = string.Concat(string.Concat(words).Concat("English中文").Distinct());
            var fonts = new Dictionary<TMPro.TMP_FontAsset, TMPro.TMP_FontAsset>();
            var materials = new Dictionary<Material, Material>();
            foreach (var label in title.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                var original = label.font;
                if (original == null || original.sourceFontFile == null)
                    continue;
                var font = MakeSubset(original);
                foreach (char glyph in glyphs)
                {
                    if (!font.HasCharacter(glyph, true))
                        throw new InvalidOperationException($"Title font {original.name} and its fallbacks are missing '{glyph}'.");
                }
                var originalMaterial = label.fontSharedMaterial ?? original.material;
                label.font = font;
                if (originalMaterial != original.material && !materials.TryGetValue(originalMaterial, out _))
                {
                    var material = new Material(originalMaterial) { name = originalMaterial.name };
                    material.SetTexture("_MainTex", font.atlasTexture);
                    foreach (string property in new[] { "_TextureWidth", "_TextureHeight", "_GradientScale" })
                        material.SetFloat(property, font.material.GetFloat(property));
                    AssetDatabase.AddObjectToAsset(material, font);
                    materials.Add(originalMaterial, material);
                }
                label.fontSharedMaterial = materials.TryGetValue(originalMaterial, out var preset) ? preset : font.material;
                EditorUtility.SetDirty(label);
            }
            AssetDatabase.SaveAssets();

            TMPro.TMP_FontAsset MakeSubset(TMPro.TMP_FontAsset original)
            {
                if (fonts.TryGetValue(original, out var font))
                    return font;

                font = TMPro.TMP_FontAsset.CreateFontAsset(original.sourceFontFile, 64, 8,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                    TMPro.AtlasPopulationMode.Dynamic, false);
                font.TryAddCharacters(glyphs, out string missing);
                font.atlasPopulationMode = TMPro.AtlasPopulationMode.Static;
                font.name = "Web Title " + original.name;
                AssetDatabase.CreateAsset(font, $"{k_TitleFonts}/Title-{fonts.Count}.asset");
                fonts.Add(original, font);
                font.material.hideFlags = HideFlags.None;
                AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (var texture in font.atlasTextures)
                {
                    texture.hideFlags = HideFlags.None;
                    AssetDatabase.AddObjectToAsset(texture, font);
                }
                if (!string.IsNullOrEmpty(missing) && original.fallbackFontAssetTable != null)
                {
                    font.fallbackFontAssetTable = original.fallbackFontAssetTable
                        .Where(fallback => fallback != null && fallback.sourceFontFile != null)
                        .Select(MakeSubset).ToList();
                    EditorUtility.SetDirty(font);
                }
                return font;
            }
        }

        static void PackScenes(StringBuilder manifest)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                throw new InvalidOperationException("No Addressables settings.");
            var packed = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).OrderBy(p => p, StringComparer.Ordinal).ToList();

            // Each scene a group of its own, found by its name (ContentGate and WorldStreamer ask by name).
            foreach (var path in packed)
            {
                string scene = PackedSceneName(path);
                var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), NewGroup(settings, k_GroupPrefix + scene), false, false);
                entry.address = scene;
                manifest.AppendLine($"packed: {scene}");
            }

            foreach (var prefab in k_MenuPrefabs)
            {
                var pageEntry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(prefab.Key),
                    NewGroup(settings, k_GroupPrefix + prefab.Value), false, false);
                pageEntry.address = prefab.Value;
                manifest.AppendLine($"packed on demand: {prefab.Value}");
            }

            // What two or more scenes use goes in a group by the set of scenes using it, so each pack holds it once and a scene downloads only what
            // it needs. Used by one scene only: left to that scene's pack. Already Addressable (the localization tables): left where it is.
            // A scene only some players ever open (the balloon ride) has no say in the grouping, so it can't split the others' groups or move
            // anything into Web_Shared_Small (which the menu and the big map download): what it uses with them it takes from their packs.
            var axePack = NewGroup(settings, "Web_TinAxe");
            foreach (var asset in new[] { WorldCast.TinAxeMaterial, WorldCast.TinAxeModel })
            {
                var guid = AssetDatabase.AssetPathToGUID(asset);
                if (string.IsNullOrEmpty(guid))
                    throw new InvalidOperationException("Missing Tin Woodman axe asset: " + asset);
                settings.CreateOrMoveEntry(guid, axePack, false, false).address = asset;
            }
            var users = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            var onDemandUses = new List<(string scene, string asset)>();
            foreach (var path in packed.Concat(k_MenuPrefabs.Keys))
            {
                string scene = k_MenuPrefabs.TryGetValue(path, out var pageName) ? pageName : PackedSceneName(path);
                bool onDemand = k_OnDemandScenes.Contains(scene);
                foreach (var dependency in AssetDatabase.GetDependencies(path, true))
                {
                    if (!Shareable(dependency) || settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(dependency)) != null)
                        continue;
                    if (onDemand)
                    {
                        onDemandUses.Add((scene, dependency));
                        continue;
                    }
                    if (!users.TryGetValue(dependency, out var set))
                        users[dependency] = set = new SortedSet<string>(StringComparer.Ordinal);
                    set.Add(scene);
                }
            }
            var sets = users.Where(p => p.Value.Count > 1)
                .GroupBy(p => string.Join("+", p.Value), StringComparer.Ordinal)
                .Select(g => (scenes: g.Key, assets: g.Select(p => p.Key).ToList(), bytes: g.Sum(p => FileBytes(p.Key))))
                .OrderByDescending(s => s.bytes).ThenBy(s => s.scenes, StringComparer.Ordinal)
                .ToList();
            var menuAssets = users.Where(pair => pair.Value.Count == 1 && pair.Value.Contains(k_MainMenu))
                .Select(pair => pair.Key).ToList();
            if (menuAssets.Count > 0)
            {
                var group = NewGroup(settings, "Web_MainMenuAssets");
                foreach (string asset in menuAssets)
                    settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(asset), group, false, false);
                manifest.AppendLine($"{group.Name}: {menuAssets.Count} assets used by {k_MainMenu}");
            }

            int n = 0;
            int menuGroup = 0;
            AddressableAssetGroup small = null;
            foreach (var set in sets)
            {
                AddressableAssetGroup group;
                // A set with the balloon's city in it is a group of its own however small: in Web_Shared_Small the menu and the big map would download it.
                bool ownGroup = set.scenes.Split('+').Any(k_NeverSmallScenes.Contains)
                    || set.assets.Any(asset => asset.StartsWith(k_Project + "/Audio/", StringComparison.Ordinal));
                var sceneNames = set.scenes.Split('+');
                if (sceneNames.Contains(k_MainMenu))
                    group = NewGroup(settings, $"Web_MenuShared_{++menuGroup:00}");
                else if (sceneNames.Any(k_MenuPrefabs.ContainsValue))
                    group = NewGroup(settings, $"{k_SharedPrefix}{++n:00}");
                else if (set.bytes < k_SmallSet && !ownGroup)
                    group = small ??= NewGroup(settings, k_SharedPrefix + "Small");
                else
                    group = NewGroup(settings, $"{k_SharedPrefix}{++n:00}");
                int added = set.assets.Count(asset => settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(asset), group, false, false) != null);
                manifest.AppendLine($"{group.Name}: {added} assets, {set.bytes / 1048576.0:F1} MB on disk, used by {set.scenes}");
            }

            // An on-demand scene's assets: its own alone stay in its own pack. One it shares with a single other scene goes into that scene's
            // group (its assets bundle, beside its scene bundle), so it is stored once and that scene downloads nothing it didn't before.
            // Shared with two or more: already in their shared group above.
            foreach (var group in onDemandUses.GroupBy(u => u.scene))
            {
                int own = 0, lent = 0, shared = 0;
                foreach (var (_, asset) in group)
                {
                    if (!users.TryGetValue(asset, out var others))
                        own++;
                    else if (others.Count > 1)
                        shared++;
                    else if (settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(asset)) == null
                             && settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(asset), settings.FindGroup(k_GroupPrefix + others.Min), false, false) != null)
                        lent++;
                }
                manifest.AppendLine($"on demand: {group.Key}: {own} assets its own, {shared} from shared groups, {lent} put in the one other scene's group that uses them");
            }
            EditorUtility.SetDirty(settings);

            // Only Boot stays in the build's list.
            var list = new List<EditorBuildSettingsScene> { new(MenuBuilder.BootPath, true) };
            list.AddRange(EditorBuildSettings.scenes.Select(s => new EditorBuildSettingsScene(s.path, false)));
            EditorBuildSettings.scenes = list.ToArray();
            foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled))
                manifest.AppendLine("in the data file: " + scene.path);
        }

        /// <summary>
        /// An asset a pack can hold: not code, not a scene, not a folder. Not in a Resources folder either: that is in the data file whatever
        /// happens (Resources.Load), and Addressables would store it a second time.
        /// </summary>
        static bool Shareable(string path) =>
            !path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            && !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".asmdef", StringComparison.OrdinalIgnoreCase)
            && !path.Contains("/Resources/") && !path.StartsWith(k_Addressables, StringComparison.Ordinal)
            && !AssetDatabase.IsValidFolder(path);

        /// <summary>The source file's size (packages' files too: Unity maps Packages/ to where they are): only to tell big sets from small ones.</summary>
        static long FileBytes(string path)
        {
            var file = new FileInfo(Path.GetFullPath(path));
            return file.Exists ? file.Length : 0;
        }

        static AddressableAssetGroup NewGroup(AddressableAssetSettings settings, string name)
        {
            var group = settings.CreateGroup(name, false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            schema.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.AppendHash;
            schema.RetryCount = 3;
            schema.Timeout = 60;
            schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            return group;
        }

        static string Git(string arguments)
        {
            var info = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = ProjectRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = Process.Start(info) ?? throw new InvalidOperationException("git did not start");
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"git {arguments} failed: {error}");
            return output;
        }
    }
}
