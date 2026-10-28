if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
var opened = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
bool wasOpen = opened.IsValid() && opened.isLoaded;
var scene = wasOpen ? opened : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
var sb = new System.Text.StringBuilder();
try
{
    foreach (var root in scene.GetRootGameObjects())
        foreach (var a in root.GetComponentsInChildren<UnityEngine.Animator>(true))
        {
            var rc = a.runtimeAnimatorController;
            sb.Append(a.transform.parent ? a.transform.parent.name + "/" : "").Append(a.name)
              .Append(" avatar=").Append(a.avatar ? a.avatar.name + (a.avatar.isHuman ? "(human)" : "") : "NONE")
              .Append(" ctrl=").Append(rc ? rc.name : "NONE");
            if (rc != null)
            {
                int missing = 0; var names = new System.Collections.Generic.List<string>();
                foreach (var c in rc.animationClips) { if (c == null) missing++; else names.Add(c.name + "@" + System.IO.Path.GetFileNameWithoutExtension(UnityEditor.AssetDatabase.GetAssetPath(c))); }
                sb.Append(" clips=[").Append(string.Join(", ", names)).Append("] missing=").Append(missing);
            }
            sb.AppendLine();
        }
}
finally { if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
return sb.ToString();
