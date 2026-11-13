using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.EditorTools
{
    /// <summary>
    /// Builds the web player with the project's web settings and writes a size report next to the build.
    /// WebGPU first with WebGL 2 as fallback; Brotli with decompression fallback so the build also runs
    /// on hosts that cannot set Content-Encoding (local test server, GitHub Pages).
    /// </summary>
    public static class WebBuild
    {
        const string k_OutputDir = "Builds/Web";
        const string k_ReportPath = "Builds/web_build_report.txt";

        /// <summary>A split build keeps out of the folder the user tests from.</summary>
        const string k_SplitOutputDir = "Builds/WebStep1";
        const string k_SplitReportPath = "Builds/web_step1_report.txt";

        [MenuItem("YBR/Build/Web Player")]
        public static void Build()
        {
            ApplySettings();
            Run();
        }

        /// <summary>The same player without compression, for testing in a browser: Brotli alone takes about 90 minutes on the whole game. Never ship this one.</summary>
        [MenuItem("YBR/Build/Web Player (Fast Test, Uncompressed)")]
        public static void BuildFast()
        {
            ApplySettings();
            Uncompressed();
            Run();
        }

        [MenuItem("YBR/Build/Mobile Preview (release clone only)")]
        public static void BuildMobilePreview()
        {
            const string output = "Builds/MobilePreview";
            const string report = "Builds/mobile_preview_report.txt";
            ApplySettings();
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            var scenes = new[] { "MainMenu", "Ch0_Prologue", "Ch1_FirstDay" }
                .Select(scene => $"Assets/_Project/Scenes/{scene}.unity").ToArray();
            if (Run(output, report, scenes: scenes, defines: new[] { "YBR_MOBILE_PREVIEW" }))
            {
                string index = Path.Combine(output, "index.html");
                string html = File.ReadAllText(index);
                const string marker = "var mobilePreview = false;";
                if (!html.Contains(marker))
                    throw new System.InvalidOperationException("Mobile preview marker missing from the Web template.");
                File.WriteAllText(index, html.Replace(marker, "var mobilePreview = true;"));
            }
            else if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }

        /// <summary>Chapter by chapter (WebGroups): only in the release clone, and every change it makes to the groups, pictures and scene list is undone from git afterwards. Build is the way back.</summary>
        [MenuItem("YBR/Build/Web Player (Split, release clone only)")]
        public static void BuildSplit() => Split(false);

        /// <summary>The split player without compression, for testing in a browser. Never ship this one.</summary>
        [MenuItem("YBR/Build/Web Player (Split, Fast Test, release clone only)")]
        public static void BuildSplitFast() => Split(true);

        /// <summary>The fast split player as a development build, for tracking web-only bugs with F9 (WebDiagnostics, N-287/N-290). Never ship this one.</summary>
        [MenuItem("YBR/Build/Web Player (Split, Fast Test, Development, release clone only)")]
        public static void BuildSplitFastDev() => Split(true, BuildOptions.Development);

        static void Split(bool fast, BuildOptions options = BuildOptions.None)
        {
            bool ok = false;
            try
            {
                WebGroups.Apply();
                ApplySettings();
                if (fast)
                    Uncompressed();
                if (Run(k_SplitOutputDir, k_SplitReportPath, options))
                {
                    WritePrologueIntro();
                    ok = true;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[YBR] Split web build threw: " + e);
            }
            finally
            {
                WebGroups.Restore();
            }
            if (!ok && Application.isBatchMode)
                EditorApplication.Exit(1);
        }

        static void WritePrologueIntro()
        {
            string folder = Path.Combine(k_SplitOutputDir, "StreamingAssets", "PrologueIntro");
            Directory.CreateDirectory(folder);
            for (int page = 1; page <= 3; page++)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
                try
                {
                    string source = $"Assets/_Project/Art/Narration/N_Intro{page}.png";
                    if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(source)))
                        throw new System.InvalidOperationException($"Could not read {source}.");
                    File.WriteAllBytes(Path.Combine(folder, $"{page}.jpg"), texture.EncodeToJPG(84));
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }
            string[] keys = { "ch0_title", "ch0_intro_1", "ch0_intro_2", "ch0_intro_3" };
            var lines = File.ReadLines("Assets/_Project/Localization/Source/Ch0.tsv")
                .Select(line => line.Split('\t')).Where(row => row.Length >= 3 && keys.Contains(row[0]))
                .ToDictionary(row => row[0]);
            var story = new PrologueStory
            {
                zh = keys.Select(key => lines[key][1]).ToArray(),
                en = keys.Select(key => lines[key][2]).ToArray()
            };
            File.WriteAllText(Path.Combine(folder, "story.json"), JsonUtility.ToJson(story));
        }

        [System.Serializable]
        sealed class PrologueStory
        {
            public string[] zh;
            public string[] en;
        }

        static void Uncompressed()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            AssetDatabase.SaveAssets();
        }

        static bool Run(string outputDir = k_OutputDir, string reportPath = k_ReportPath, BuildOptions options = BuildOptions.None,
            string[] scenes = null, string[] defines = null)
        {
            if (System.Environment.GetCommandLineArgs().Contains("-ybrBundleReport"))
                ProjectConfigData.GenerateBuildLayout = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes ?? EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = options,
                extraScriptingDefines = defines,
            });
            WriteReport(report, outputDir, reportPath);
            return report.summary.result == BuildResult.Succeeded;
        }

        static void ApplySettings()
        {
            PlayerSettings.companyName = "ycdjry";     // what players can see (window, save folder); ProjectSettings itself is not committed with it
            var target = BuildTarget.WebGL;
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.WebGPU, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.template = "PROJECT:YellowBrick";     // Assets/WebGLTemplates; ProjectSettings itself is not committed with it
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.stripEngineCode = true;

            // Localization tables are Addressables; they must be built into the player.
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null)
            {
                settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                EditorUtility.SetDirty(settings);
            }
            AssetDatabase.SaveAssets();
        }

        static void WriteReport(BuildReport report, string outputDir, string reportPath)
        {
            var summary = report.summary;
            var text = new StringBuilder();
            text.AppendLine($"result: {summary.result}");
            text.AppendLine($"time: {summary.totalTime.TotalSeconds:F0}s");
            text.AppendLine($"errors: {summary.totalErrors}, warnings: {summary.totalWarnings}");

            if (Directory.Exists(outputDir))
            {
                long total = 0;
                foreach (var file in Directory.GetFiles(outputDir, "*", SearchOption.AllDirectories).OrderByDescending(f => new FileInfo(f).Length))
                {
                    long length = new FileInfo(file).Length;
                    total += length;
                    text.AppendLine($"  {length / 1048576.0,8:F2} MB  {file.Replace('\\', '/').Substring(outputDir.Length + 1)}");
                }
                text.AppendLine($"total on disk: {total / 1048576.0:F2} MB");
            }

            foreach (var step in report.steps)
            foreach (var message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception)
                    text.AppendLine("ERROR " + message.content);

            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            File.WriteAllText(reportPath, text.ToString());
            Debug.Log("[YBR] Web build finished: " + summary.result);
        }
    }
}
