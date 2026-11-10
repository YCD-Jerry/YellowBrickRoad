using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.EditorTools
{
    /// <summary>
    /// N-290: in a web build, the variants of the shaders that go missing on the web (OzFoliage, Ch4Rock, Abyss) that are still there after every
    /// stripper has run, written to Logs/YBR_WebVariants.txt: whether OzFoliage's tree variant (_WIND_TREE without _WIND_APPEAR) is kept for
    /// WebGPU and WebGL 2. Runs last (after URP's own stripping) and changes nothing; other build targets are left alone.
    /// The web build makes its Addressables bundles (the chapter scenes, so the trees) inside BuildPlayer, before the player's own pre-build
    /// steps of a late order: the first version waited for one of those and wrote nothing but its title (the development build of
    /// 2026-11-10). So the file is started by the earliest step there is, and each shader is judged by the active build target. Variants the
    /// Addressables build cache already holds are not passed here again: clean that cache for a build meant to fill this file.
    /// </summary>
    class WebVariantLog : IPreprocessShaders
    {
        const string k_Path = "Logs/YBR_WebVariants.txt";
        static readonly string[] k_Watched = { "YBR/OzFoliage", "YBR/Ch4Rock", "YBR/Abyss" };

        public int callbackOrder => int.MaxValue;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL || !k_Watched.Contains(shader.name))
                return;
            var lines = data.Select(d =>
            {
                var keys = d.shaderKeywordSet.GetShaderKeywords().Select(k => k.name).OrderBy(k => k);
                return $"{shader.name} | {snippet.passName} | {snippet.shaderType} | {d.shaderCompilerPlatform} | {string.Join(" ", keys)}";
            }).Distinct();
            File.AppendAllLines(k_Path, lines);
        }

        /// <summary>Starts the file before anything else in the build runs, Addressables included.</summary>
        class Start : IPreprocessBuildWithReport
        {
            public int callbackOrder => int.MinValue;

            public void OnPreprocessBuild(BuildReport report)
            {
                if (report.summary.platform == BuildTarget.WebGL)
                    File.WriteAllText(k_Path, $"Web build {System.DateTime.Now:yyyy-MM-dd HH:mm}: variants kept after stripping\n");
            }
        }
    }
}
