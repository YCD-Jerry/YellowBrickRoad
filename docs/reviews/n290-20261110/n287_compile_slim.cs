// N-287, the slim check (TEAM §6 rule 15): YBR/Ch4Rock and YBR/Abyss for WebGL2 (GLES3x) and WebGPU, only the keyword sets the game uses:
// the web's tier 0 (Forward, per-pixel extra lights, hard shadows) and the PC tier (Forward+ = _CLUSTER_LIGHT_LOOP, soft shadows), with and
// without shadows, each fog mode. Every pass of the two (UsePass too), both stages; then every other YBR shader's passes with no keywords.
// Stops by itself after 150 s and writes what it has.
var log = new System.Text.StringBuilder();
var started = System.DateTime.Now;
bool Late() => (System.DateTime.Now - started).TotalSeconds > 150;
var platforms = new System.Collections.Generic.List<UnityEditor.Rendering.ShaderCompilerPlatform> { UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x };
foreach (UnityEditor.Rendering.ShaderCompilerPlatform p in System.Enum.GetValues(typeof(UnityEditor.Rendering.ShaderCompilerPlatform)))
    if (p.ToString().Contains("WebGPU") && !platforms.Contains(p)) platforms.Add(p);
log.AppendLine("platforms: " + string.Join(", ", platforms));
int errors = 0, warnings = 0, compiled = 0, failed = 0;
var seen = new System.Collections.Generic.HashSet<string>();
void Run(UnityEngine.Shader shader, int passIndex, System.Collections.Generic.List<string[]> sets)
{
    var pass = UnityEditor.ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(passIndex);
    foreach (var platform in platforms)
    {
        int ok = 0, bad = 0;
        foreach (var keys in sets)
            foreach (var stage in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment })
            {
                if (Late()) { log.AppendLine("  stopped at 150 s"); return; }
                var result = pass.CompileVariant(stage, keys, platform, UnityEditor.BuildTarget.WebGL);
                if (result.Success) { ok++; compiled++; } else { bad++; failed++; }
                foreach (var m in result.Messages)
                {
                    bool error = m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error;
                    if (error) errors++; else warnings++;
                    string line = $"  {shader.name} '{pass.Name}' {platform} {stage} {m.severity}: {m.message} (line {m.line})";
                    if (seen.Add(line)) log.AppendLine(line + " [" + string.Join(",", keys) + "]");
                }
            }
        log.AppendLine($"{shader.name} pass {passIndex} '{pass.Name}' {platform}: {ok} compiled, {bad} failed, {sets.Count} keyword sets");
    }
}
var used = new System.Collections.Generic.List<string[]>();
foreach (var lights in new[] { "_ADDITIONAL_LIGHTS", "_CLUSTER_LIGHT_LOOP" })
    foreach (var shadows in new[] { "", "_MAIN_LIGHT_SHADOWS_CASCADE" })
        foreach (var fog in new[] { "", "FOG_LINEAR", "FOG_EXP2" })
        {
            var set = new System.Collections.Generic.List<string> { lights };
            if (shadows != "") { set.Add(shadows); if (lights == "_CLUSTER_LIGHT_LOOP") set.Add("_SHADOWS_SOFT"); }
            if (fog != "") set.Add(fog);
            used.Add(set.ToArray());
        }
foreach (var name in new[] { "YBR/Ch4Rock", "YBR/Abyss" })
{
    var shader = UnityEngine.Shader.Find(name);
    if (shader == null) { log.AppendLine(name + " NOT FOUND"); continue; }
    var sub = UnityEditor.ShaderUtil.GetShaderData(shader).GetSubshader(0);
    log.AppendLine(name + ": editor errors " + UnityEditor.ShaderUtil.ShaderHasError(shader) + ", passes " + string.Join(", ", Enumerable.Range(0, sub.PassCount).Select(i => sub.GetPass(i).Name + " (" + sub.GetPass(i).FindTagValue(new UnityEngine.Rendering.ShaderTagId("LightMode")).name + ")")));
    for (int i = 0; i < sub.PassCount; i++)
        Run(shader, i, i == 0 && name == "YBR/Ch4Rock" ? used : new System.Collections.Generic.List<string[]> { new string[0] });
}
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Shader", new[] { "Assets/_Project" }))
{
    if (Late()) break;
    var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
    if (shader == null || !shader.name.StartsWith("YBR/") || shader.name == "YBR/Ch4Rock" || shader.name == "YBR/Abyss") continue;
    var sub = UnityEditor.ShaderUtil.GetShaderData(shader).GetSubshader(0);
    for (int i = 0; i < sub.PassCount && !Late(); i++) Run(shader, i, new System.Collections.Generic.List<string[]> { new string[0] });
}
log.AppendLine($"compiled {compiled}, failed {failed}, errors {errors}, warnings {warnings}, seconds {(System.DateTime.Now - started).TotalSeconds:F0}");
System.IO.Directory.CreateDirectory("D:/GameDev/_wip/n287");
System.IO.File.WriteAllText("D:/GameDev/_wip/n287/compile_slim.txt", log.ToString());
return $"compiled {compiled}, failed {failed}, errors {errors}";
