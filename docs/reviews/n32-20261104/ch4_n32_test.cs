// N-32: what a tile's director does in its first step when it wakes after the companion has already joined.
// Runs each director's Start up to its first yield, on a copy that stands for "the one walking with her", then reopens the scene without saving.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var flag = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
string Step(object director)
{
    var start = director.GetType().GetMethod("Start", flag);
    try { var run = (System.Collections.IEnumerator)start.Invoke(director, null); run.MoveNext(); return "ran to first yield"; }
    catch (System.Exception e) { var x = e.InnerException ?? e; var line = (x.StackTrace ?? "").Split('\n'); return x.GetType().Name + " at " + (line.Length > 0 ? line[0].Trim() : "") ; }
}
// Chapter 2's tile, the Scarecrow already walking with her.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch2_Tile.unity");
var ch2 = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch2Director>(UnityEngine.FindObjectsInactive.Include);
var s2 = new UnityEditor.SerializedObject(ch2);
var scarecrow = (UnityEngine.Transform)s2.FindProperty("m_Scarecrow").objectReferenceValue;
var follower = (YBR.Gameplay.CompanionFollower)s2.FindProperty("m_ScarecrowFollower").objectReferenceValue;
var agent = (UnityEngine.AI.NavMeshAgent)s2.FindProperty("m_ScarecrowAgent").objectReferenceValue;
follower.enabled = true; agent.enabled = true;
YBR.WorldMap.WorldCast.Register(YBR.WorldMap.CastRole.Scarecrow, scarecrow);
sb.Append("Ch2, he has joined: " + Step(ch2) + "; follower " + follower.enabled + ", agent " + agent.enabled + "\n");
YBR.WorldMap.WorldCast.Clear();
follower.enabled = true; agent.enabled = true;
sb.Append("Ch2, still on his pole: " + Step(ch2) + "; follower " + follower.enabled + ", agent " + agent.enabled + "\n");
// Chapter 3's tile, its Tin Woodman copy dropped because he already walks with her.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch3_Tile.unity");
var ch3 = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch3Director>(UnityEngine.FindObjectsInactive.Include);
var s3 = new UnityEditor.SerializedObject(ch3);
var tin3 = (UnityEngine.Transform)s3.FindProperty("m_TinMan").objectReferenceValue;
UnityEngine.Object.DestroyImmediate(tin3.gameObject);
sb.Append("Ch3, Tin copy dropped: " + Step(ch3) + "\n");
// Chapter 4's tile, its Lion copy dropped.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity");
var ch4 = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(UnityEngine.FindObjectsInactive.Include);
var s4 = new UnityEditor.SerializedObject(ch4);
var lion4 = (UnityEngine.Transform)s4.FindProperty("m_Lion").objectReferenceValue;
UnityEngine.Object.DestroyImmediate(lion4.gameObject);
sb.Append("Ch4, Lion copy dropped: " + Step(ch4) + "\n");
// The tile's data: who has an agent, and who is held off until the bake.
foreach (var tile in new[] { "Ch3", "Ch4" })
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/" + tile + "_Tile.unity");
    var root = UnityEngine.Object.FindFirstObjectByType<YBR.WorldMap.ChunkRoot>(UnityEngine.FindObjectsInactive.Include);
    var held = new UnityEditor.SerializedObject(root).FindProperty("m_HeldAgents");
    var names = new System.Collections.Generic.List<string>();
    for (int i = 0; i < held.arraySize; i++) { var a = held.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.AI.NavMeshAgent; names.Add(a != null ? a.name : "null"); }
    sb.Append(tile + " held agents: " + string.Join(", ", names) + "; surfaces " + UnityEngine.Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Length);
    foreach (var f in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.CompanionFollower>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    {
        var cols = f.GetComponentsInChildren<UnityEngine.Collider>(true);
        int solid = 0; foreach (var c in cols) if (!c.isTrigger && c.enabled) solid++;
        sb.Append(" | " + f.name + " follower " + f.enabled + " agent " + f.Agent + " solid colliders " + solid + " layer " + f.gameObject.layer);
    }
    sb.Append("\n");
}
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
return sb.ToString();
