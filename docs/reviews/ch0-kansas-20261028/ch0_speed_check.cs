// Prologue speeds: Henry's and Em's Locomotion blends (threshold = m/s the director moves them, timeScale =
// playback that keeps the planted foot with the ground), and Toto's follower speeds.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var sb = new System.Text.StringBuilder();
foreach (var name in new[] { "Henry", "Em" })
{
    var anim = UnityEngine.GameObject.Find("Environment/Kansas/" + name).GetComponentInChildren<UnityEngine.Animator>();
    var ctrl = anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
    sb.Append(name + " " + ctrl.name + ":");
    foreach (var s in ctrl.layers[0].stateMachine.states)
        if (s.state.motion is UnityEditor.Animations.BlendTree tree)
            foreach (var c in tree.children) sb.Append($" [{c.motion.name} @{c.threshold:0.00} m/s x{c.timeScale:0.00}]");
    sb.AppendLine();
}
var toto = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.CompanionFollower>();
var so = new UnityEditor.SerializedObject(toto);
sb.AppendLine($"Toto: run {so.FindProperty("m_RunSpeed").floatValue} m/s, walk {so.FindProperty("m_WalkSpeed").floatValue} m/s, agent speed {toto.GetComponent<UnityEngine.AI.NavMeshAgent>().speed}");
var ca = toto.GetComponent<YBR.Gameplay.CompanionAnimator>();
var cso = new UnityEditor.SerializedObject(ca);
float runMatch = cso.FindProperty("m_RunSpeed").floatValue, maxRate = cso.FindProperty("m_MaxPlaybackRate").floatValue;
sb.AppendLine($"  his run cycle matches {runMatch} m/s, up to x{maxRate} = {runMatch * maxRate:0.00} m/s; at 3.5 m/s it plays x{UnityEngine.Mathf.Clamp(3.5f / runMatch, 1f, maxRate):0.00}");
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
