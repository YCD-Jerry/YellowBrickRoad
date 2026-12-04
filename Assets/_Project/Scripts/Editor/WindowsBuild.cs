using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Builds desktop players using the enabled scenes and local Addressables, and writes a size report.
    /// </summary>
    public static class WindowsBuild
    {
        [MenuItem("YBR/Build/Windows Player")]
        public static void Build()
        {
            BuildDesktop(BuildTarget.StandaloneWindows64, "Windows", "Wizard of Oz.exe");
        }

        [MenuItem("YBR/Build/macOS Player")]
        public static void BuildMac()
        {
            BuildDesktop(BuildTarget.StandaloneOSX, "macOS", "Wizard of Oz.app");
        }

        static void BuildDesktop(BuildTarget target, string platform, string playerName)
        {
            string outputDir = $"Builds/{platform}";
            string reportPath = $"Builds/{platform.ToLowerInvariant()}_build_report.txt";
            bool isMac = target == BuildTarget.StandaloneOSX;
            var standalone = NamedBuildTarget.Standalone;
            int previousArchitecture = isMac ? PlayerSettings.GetArchitecture(standalone) : 0;
            BuildReport report = null;
            string failure = null;
            try
            {
                // Addressables builds for the active Editor target, not BuildPlayerOptions.target.
                // Never produce a player with a catalog from another platform.
                if (EditorUserBuildSettings.activeBuildTarget != target)
                    throw new InvalidOperationException($"Switch the active build target to {target} before building {platform}.");

                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                    throw new InvalidOperationException($"Unity Build Support for {platform} is not installed.");

                PlayerSettings.companyName = "ycdjry";     // what players can see (window, save folder); ProjectSettings itself is not committed with it
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                if (settings != null)
                {
                    // Localization tables are Addressables; they must be built into the player.
                    settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                }

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0)
                    throw new InvalidOperationException("The build list has no enabled scenes.");
                if (isMac)
                    PlayerSettings.SetArchitecture(standalone, 2); // Universal: Intel and Apple silicon

                Directory.CreateDirectory(outputDir);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = $"{outputDir}/{playerName}",
                    target = target,
                    options = BuildOptions.None,
                });
            }
            catch (Exception e)
            {
                failure = e.ToString();
                Debug.LogError($"[YBR] {platform} build threw: {failure}");
            }
            finally
            {
                if (isMac)
                    PlayerSettings.SetArchitecture(standalone, previousArchitecture);
            }

            bool ok = report != null && report.summary.result == BuildResult.Succeeded;
            WriteReport(outputDir, reportPath, report, failure);
            Debug.Log($"[YBR] {platform} build finished: {report?.summary.result.ToString() ?? "threw"}");
            if (!ok && Application.isBatchMode)
                EditorApplication.Exit(1);
        }

        static void WriteReport(string outputDir, string reportPath, BuildReport report, string failure)
        {
            var text = new StringBuilder();
            if (report != null)
            {
                var summary = report.summary;
                text.AppendLine($"result: {summary.result}");
                text.AppendLine($"time: {summary.totalTime.TotalSeconds:F0}s");
                text.AppendLine($"errors: {summary.totalErrors}, warnings: {summary.totalWarnings}");
                text.AppendLine($"output size (reported): {summary.totalSize / 1048576.0:F2} MB");
            }
            if (failure != null)
                text.AppendLine("EXCEPTION " + failure);

            if (Directory.Exists(outputDir))
            {
                long total = 0;
                foreach (var file in Directory.GetFiles(outputDir, "*", SearchOption.AllDirectories).OrderByDescending(f => new FileInfo(f).Length))
                {
                    long length = new FileInfo(file).Length;
                    total += length;
                    if (length >= 1048576)
                        text.AppendLine($"  {length / 1048576.0,9:F2} MB  {file.Replace(Path.DirectorySeparatorChar, '/').Substring(outputDir.Length + 1)}");
                }
                text.AppendLine($"total on disk: {total / 1048576.0:F2} MB");
            }

            if (report != null)
                foreach (var step in report.steps)
                foreach (var message in step.messages)
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        text.AppendLine("ERROR " + message.content);

            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            File.WriteAllText(reportPath, text.ToString());
        }
    }
}
