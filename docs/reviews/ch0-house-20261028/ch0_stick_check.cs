if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
var hand = so.FindProperty("m_Hand").objectReferenceValue as UnityEngine.Transform;
var stick = so.FindProperty("m_Stick").objectReferenceValue as UnityEngine.Rigidbody;
var glow = so.FindProperty("m_StickGlow").objectReferenceValue as UnityEngine.Light;
sb.AppendLine($"hand={hand?.name} parent={hand?.parent?.name} lossy={hand?.lossyScale.ToString("F3")} pos={hand?.position.ToString("F2")}");
sb.AppendLine($"stick={stick?.name} scale={stick?.transform.lossyScale.ToString("F2")} glow={glow?.name} range={glow?.range} intensity={glow?.intensity}");
sb.AppendLine($"pickUpGrab={so.FindProperty("m_PickUpGrab").floatValue} duration={so.FindProperty("m_PickUpDuration").floatValue} animator={so.FindProperty("m_DorothyAnimator").objectReferenceValue}");
var hud = so.FindProperty("m_Hud").objectReferenceValue as YBR.UI.Hud;
sb.AppendLine("markers=" + (hud != null && hud.Markers != null));
// Held, the stick's world size should be its own (0.06 x 0.06 x 0.7 box): parent a copy and measure.
if (hand != null && stick != null)
{
    var copy = UnityEngine.Object.Instantiate(stick.gameObject);
    copy.transform.SetParent(hand, false);
    copy.transform.localPosition = UnityEngine.Vector3.zero;
    copy.transform.localRotation = UnityEngine.Quaternion.Euler(0f, 90f, 0f);
    sb.AppendLine($"held copy lossy={copy.transform.lossyScale.ToString("F3")} long axis world={copy.transform.forward.ToString("F2")}");
    UnityEngine.Object.DestroyImmediate(copy);
}
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
