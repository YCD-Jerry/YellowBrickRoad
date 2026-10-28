// Prologue Dorothy after the X Bot T-pose fix: her Animator, its controller's clips, each clip file's avatar source and heightOffset.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
sb.AppendLine("scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
foreach (var anim in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None))
{
    var ctrl = anim.runtimeAnimatorController;
    if (ctrl == null || !(ctrl.name.Contains("Dorothy") || ctrl.name.Contains("Toto"))) continue;
    sb.AppendLine($"{anim.transform.root.name}/{anim.name}: controller {ctrl.name}, avatar {(anim.avatar ? anim.avatar.name : "none")} valid={anim.avatar && anim.avatar.isValid} human={anim.avatar && anim.avatar.isHuman}, rootMotion={anim.applyRootMotion}");
    var seen = new System.Collections.Generic.HashSet<string>();
    foreach (var clip in ctrl.animationClips)
    {
        if (clip == null) { sb.AppendLine("  MISSING clip"); continue; }
        var path = UnityEditor.AssetDatabase.GetAssetPath(clip);
        if (!seen.Add(clip.name + path)) continue;
        string extra = "";
        if (UnityEditor.AssetImporter.GetAtPath(path) is UnityEditor.ModelImporter mi)
        {
            float h = 0; foreach (var c in mi.clipAnimations) h = c.heightOffset;
            extra = $" avatarSetup={mi.avatarSetup} source={(mi.sourceAvatar ? mi.sourceAvatar.name : "-")} heightOffset={h}";
        }
        sb.AppendLine($"  {clip.name,-10} {clip.length:0.00}s loop={clip.isLooping} {path.Replace("Assets/_Project/Art/Characters/", "")}{extra}");
    }
    foreach (var mb in anim.GetComponentsInParent<UnityEngine.MonoBehaviour>())
        if (mb != null && (mb.GetType().Name.Contains("Foot") || mb.GetType().Name.Contains("Humanoid"))) sb.AppendLine("  has " + mb.GetType().Name);
    foreach (var mb in anim.GetComponentsInChildren<UnityEngine.MonoBehaviour>())
        if (mb != null && (mb.GetType().Name.Contains("Foot") || mb.GetType().Name.Contains("Humanoid"))) sb.AppendLine("  child has " + mb.GetType().Name + " on " + mb.name);
}
return sb.ToString();
