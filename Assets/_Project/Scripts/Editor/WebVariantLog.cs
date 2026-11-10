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
    /// </summary>
    class WebVariantLog : IPreprocessBuildWithReport, IPreprocessShaders
    {
        const string k_Path = "Logs/YBR_WebVariants.txt";
        static readonly string[] k_Watched = { "YBR/OzFoliage", "YBR/Ch4Rock", "YBR/Abyss" };
        static bool s_Web;

        public int callbackOrder => int.MaxValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            s_Web = report.summary.platform == BuildTarget.WebGL;
            if (s_Web)
                File.WriteAllText(k_Path, $"Web build {System.DateTime.Now:yyyy-MM-dd HH:mm}: variants kept after stripping\n");
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (!s_Web || !k_Watched.Contains(shader.name))
                return;
            var lines = data.Select(d =>
            {
                var keys = d.shaderKeywordSet.GetShaderKeywords().Select(k => k.name).OrderBy(k => k);
                return $"{shader.name} | {snippet.passName} | {snippet.shaderType} | {d.shaderCompilerPlatform} | {string.Join(" ", keys)}";
            }).Distinct();
            File.AppendAllLines(k_Path, lines);
        }
    }
}
