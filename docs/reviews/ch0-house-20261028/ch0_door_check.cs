if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
bool reopen = active != "Assets/_Project/Scenes/Ch0_Prologue.unity";
if (reopen) { UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single); }
var sb = new System.Text.StringBuilder();
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.BoxCollider>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    if (c.name != "DoorLeafCollider") continue;
    var o = c.GetComponent<UnityEngine.AI.NavMeshObstacle>();
    sb.AppendLine($"{c.transform.parent.parent?.parent?.name}/{c.transform.parent.name}: box {c.size.ToString("F2")} layer {c.gameObject.layer} door yaw {c.transform.parent.localEulerAngles.y:0}; obstacle {(o ? $"carve={o.carving} stationaryOnly={o.carveOnlyStationary} size {o.size.ToString("F2")} centre {o.center.ToString("F2")}" : "NONE")}");
}
if (reopen && !string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
