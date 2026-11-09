using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Builds the Windows player (64-bit) into Builds/Windows with the project's own settings, the scenes of the build list, and the
    /// Addressables (localization tables) built along with it, and writes a size report next to it. Meant for a clean clone in batchmode
    /// (-executeMethod YBR.EditorTools.WindowsBuild.Build): a failed build exits with code 1, never only a log line.
    /// </summary>
    public static class WindowsBuild
    {
        const string k_OutputDir = "Builds/Windows";
        const string k_Exe = "YellowBrickRoad.exe";
        const string k_ReportPath = "Builds/windows_build_report.txt";

        [MenuItem("YBR/Build/Windows Player")]
        public static void Build()
        {
            BuildReport report = null;
            string failure = null;
            try
            {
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
                Directory.CreateDirectory(k_OutputDir);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = k_OutputDir + "/" + k_Exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
            }
            catch (Exception e)
            {
                failure = e.ToString();
                Debug.LogError("[YBR] Windows build threw: " + failure);
            }

            bool ok = report != null && report.summary.result == BuildResult.Succeeded;
            WriteReport(report, failure);
            Debug.Log("[YBR] Windows build finished: " + (report != null ? report.summary.result.ToString() : "threw"));
            if (!ok && Application.isBatchMode)
                EditorApplication.Exit(1);
        }

        static void WriteReport(BuildReport report, string failure)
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

            if (Directory.Exists(k_OutputDir))
            {
                long total = 0;
                foreach (var file in Directory.GetFiles(k_OutputDir, "*", SearchOption.AllDirectories).OrderByDescending(f => new FileInfo(f).Length))
                {
                    long length = new FileInfo(file).Length;
                    total += length;
                    if (length >= 1048576)
                        text.AppendLine($"  {length / 1048576.0,9:F2} MB  {file.Replace(Path.DirectorySeparatorChar, '/').Substring(k_OutputDir.Length + 1)}");
                }
                text.AppendLine($"total on disk: {total / 1048576.0:F2} MB");
            }

            if (report != null)
                foreach (var step in report.steps)
                foreach (var message in step.messages)
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        text.AppendLine("ERROR " + message.content);

            Directory.CreateDirectory(Path.GetDirectoryName(k_ReportPath)!);
            File.WriteAllText(k_ReportPath, text.ToString());
        }
    }
}
