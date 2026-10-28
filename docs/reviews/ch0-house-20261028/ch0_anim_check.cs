if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var sb = new System.Text.StringBuilder();
var body = UnityEngine.GameObject.Find("Dorothy/Body");
var anim = body.GetComponent<UnityEngine.Animator>();
var ctrl = anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
sb.AppendLine("controller " + UnityEditor.AssetDatabase.GetAssetPath(ctrl));
foreach (var p in ctrl.parameters) sb.Append(p.name + ":" + p.type + " ");
sb.AppendLine();
foreach (var s in ctrl.layers[0].stateMachine.states)
{
    sb.Append(s.state.name + "=" + (s.state.motion ? s.state.motion.name : "-") + " ");
    if (s.state.motion is UnityEditor.Animations.BlendTree tree)
        foreach (var c in tree.children) sb.Append($"[{(c.motion ? c.motion.name : "-")} @{c.threshold} x{c.timeScale}] ");
}
sb.AppendLine();
foreach (var mb in body.transform.root.GetComponentsInChildren<UnityEngine.MonoBehaviour>())
    if (mb != null && mb.GetType().Name.Contains("Skirt")) sb.AppendLine("has " + mb.GetType().Name + " on " + mb.name);
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
