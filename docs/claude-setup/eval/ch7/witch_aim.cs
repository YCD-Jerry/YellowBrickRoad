// N-207: the Witch rooted on her dais (maze down, so open ground), stepped at 30 a second for 60 s against a stand-in Dorothy: standing at 3, 5 and 8 m,
// and walking round her in a circle at 5 m (2.6 m/s, about her run). Counts what catches her. Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
var witch = ((UnityEngine.Component)ser.FindProperty("m_Witch").objectReferenceValue).transform;
var boss = witch.GetComponentInChildren<YBR.Gameplay.WitchBoss>(true) ?? witch.GetComponentInParent<YBR.Gameplay.WitchBoss>(true);
witch.gameObject.SetActive(true);
float Ground(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 20f, z), UnityEngine.Vector3.down, out var h, 40f, ~(1 << 2), UnityEngine.QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
var dais = maze.Dais.position;
witch.position = new UnityEngine.Vector3(dais.x, Ground(dais.x, dais.z), dais.z);
sb.Append($"dais {dais}, witch feet y {witch.position.y:F2}\n");
var target = new UnityEngine.GameObject("StandIn").transform;
void Run(string name, System.Func<float, UnityEngine.Vector3> at)
{
    var counts = new System.Collections.Generic.Dictionary<YBR.Gameplay.WitchBoss.Move, int>();
    int began = 0;
    void OnCaught(YBR.Gameplay.WitchBoss.Move m) { counts.TryGetValue(m, out int n); counts[m] = n + 1; }
    void OnBegan(YBR.Gameplay.WitchBoss.Move m) => began++;
    boss.Caught += OnCaught; boss.Began += OnBegan;
    var p = at(0f); target.position = new UnityEngine.Vector3(p.x, Ground(p.x, p.z), p.z);
    boss.Rooted = true;
    boss.Begin(target);
    for (int f = 0; f < 60 * 30; f++)
    {
        float t = f / 30f;
        p = at(t); target.position = new UnityEngine.Vector3(p.x, Ground(p.x, p.z), p.z);
        boss.Tick(1f / 30f);
    }
    boss.Stop();
    boss.Caught -= OnCaught; boss.Began -= OnBegan;
    sb.Append($"{name}: {began} moves; caught by");
    foreach (var kv in counts) sb.Append($" {kv.Key} {kv.Value}");
    sb.Append("\n");
}
var east = new UnityEngine.Vector3(1f, 0f, 0f);
foreach (float r in new[] { 3f, 5f, 8f })
    Run($"stands at {r} m", t => dais + east * r);
Run("walks round at 5 m, 2.6 m/s", t => dais + new UnityEngine.Vector3(UnityEngine.Mathf.Cos(t * 2.6f / 5f), 0f, UnityEngine.Mathf.Sin(t * 2.6f / 5f)) * 5f);
// Dodgers at 5 m: one steps 2 m out while the eye warns and sweeps; one steps sideways at her run when a bolt is within 2.5 m.
var bolt = (UnityEngine.Transform)new UnityEditor.SerializedObject(boss).FindProperty("m_Bolt").objectReferenceValue;
float radius = 5f;
Run("at 5 m, steps 2 m out at the eye", t =>
{
    bool eye = boss.Current == YBR.Gameplay.WitchBoss.Move.Eye;
    radius = UnityEngine.Mathf.MoveTowards(radius, eye ? 7f : 5f, 2.6f / 30f);
    return dais + east * radius;
});
var side = dais + east * 5f;
Run("at 5 m, sidesteps a bolt within 2.5 m", t =>
{
    if (boss.Current == YBR.Gameplay.WitchBoss.Move.Bolt && bolt != null && bolt.gameObject.activeSelf && boss.Since > 0.7f)
    {
        var to = bolt.position - side; to.y = 0f;
        if (to.magnitude < 2.5f)
            side += UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, to.normalized) * (2.6f / 30f);
    }
    return side;
});
UnityEngine.Object.DestroyImmediate(target.gameObject);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
