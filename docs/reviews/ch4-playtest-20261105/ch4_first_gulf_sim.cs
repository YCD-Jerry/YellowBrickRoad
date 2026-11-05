// N-96: Chapter 4's first gulf, the real coroutine Ch4Director.TheFirstGulf by fixed steps without play mode. The flow check never ran this part, and it skips talk, so it could not see a talker turned by the talk.
// Here every conversation is checked as TalkFacing would take it: a body free to turn (TalkFacing.BodyIsFree) with another speaker carried on it would turn to face its own rider, and the rider turns with it, for ever.
// What is faked: time, key presses, companions' walking. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var log = new System.Text.StringBuilder(); int passed = 0, failed = 0; var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d); var dirType = typeof(YBR.Narrative.Ch4Director);
T Get<T>(string f) where T : class => ser.FindProperty(f).objectReferenceValue as T;
void Check(string what, bool ok) { if (ok) passed++; else failed++; log.Append((ok ? "  ok   " : "  FAIL ") + what + "\n"); }
var player = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform; var pc = player.GetComponent<YBR.Gameplay.PlayerController>(); var hud = (UnityEngine.Component)ser.FindProperty("m_Hud").objectReferenceValue;
var tin = Get<UnityEngine.Transform>("m_TinMan"); var sc = Get<UnityEngine.Transform>("m_Scarecrow"); var lion = Get<UnityEngine.Transform>("m_Lion"); var toto = ((UnityEngine.Component)ser.FindProperty("m_Toto").objectReferenceValue).transform;
var lionFollower = lion.GetComponent<YBR.Gameplay.CompanionFollower>(); var lionAgent = lion.GetComponent<UnityEngine.AI.NavMeshAgent>(); var land = Get<UnityEngine.Transform>("m_LionLand1");
foreach (var c in new UnityEngine.Component[] { hud, d, pc, tin.GetComponent<YBR.Gameplay.HumanoidAnimator>(), toto.GetComponent<YBR.Gameplay.CompanionFollower>(), sc.GetComponent<YBR.Gameplay.CompanionFollower>(), tin.GetComponent<YBR.Gameplay.CompanionFollower>(), lionFollower })
{ for (var t = c.GetType(); t != null && t != typeof(UnityEngine.MonoBehaviour); t = t.BaseType) { var m = t.GetMethod("Awake", flags | System.Reflection.BindingFlags.DeclaredOnly); if (m != null) { m.Invoke(c, null); break; } } }
foreach (var s in new[] { "m_ChopTree", "m_ChopRoot", "m_TinChopTree", "m_SlapLion", "m_RideScarecrow", "m_RideDorothy", "m_CallLion" }) Get<YBR.Gameplay.Interactable>(s).enabled = false;
lionFollower.enabled = true; lionAgent.enabled = true;
var home = (System.Collections.Generic.Dictionary<UnityEngine.Transform, UnityEngine.Transform>)dirType.GetField("m_HomeParents", flags).GetValue(d); foreach (var w in new[] { player, toto, sc, tin }) home[w] = w.parent;
float G(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var h, 90f, ~(1 << 2)) ? h.point.y : land.position.y;
var stand = Get<UnityEngine.Transform>("m_LionStand1").position; void Put(UnityEngine.Transform w, float dx, float dz) { float x = stand.x + dx, z = stand.z + dz; w.position = new UnityEngine.Vector3(x, G(x, z), z); }
Put(player, -1f, -3f); Put(tin, 1.5f, -4f); Put(sc, -3f, -4f); Put(toto, 0f, -5f); Put(lion, 3f, -4f); UnityEngine.Physics.SyncTransforms();
var tFace = typeof(YBR.Gameplay.TalkFacing);
bool Free(UnityEngine.Transform who) { var f = YBR.Gameplay.TalkFacing.Of(who); tFace.GetMethod("Find", flags).Invoke(f, null); return (bool)tFace.GetProperty("BodyIsFree", flags).GetValue(f); }
int talks = 0, ridden = 0;
YBR.Narrative.Ch4Director.t_Talk = lines =>
{
    talks++; var bodies = new System.Collections.Generic.List<UnityEngine.Transform>();
    foreach (var line in lines) { string key = line.speaker?.TableEntryReference.Key; int at = key == null ? -1 : key.IndexOf("spk_"); var b = at < 0 ? null : d.TalkBodyOf(key.Substring(at + 4)); if (b != null && !bodies.Contains(b)) bodies.Add(b); }
    foreach (var a in bodies) foreach (var b in bodies) if (a != b && b.IsChildOf(a)) { ridden++; Check("talk " + talks + ": " + a.name + " carries " + b.name + " and must not turn to face him", !Free(a)); }
};
var tasks = new System.Collections.Generic.List<System.Collections.Generic.Stack<System.Collections.IEnumerator>>(); var waits = new System.Collections.Generic.List<float>();
void Spawn(System.Collections.IEnumerator e) { var st = new System.Collections.Generic.Stack<System.Collections.IEnumerator>(); st.Push(e); tasks.Add(st); waits.Add(0f); }
YBR.Narrative.Ch4Director.t_Spawn = Spawn; float dt = 1f / 30f; YBR.Narrative.Ch4Director.t_Dt = dt; YBR.Narrative.Ch4Director.t_Time = 100f;
var secField = typeof(UnityEngine.WaitForSeconds).GetField("m_Seconds", flags);
bool Advance(System.Collections.Generic.Stack<System.Collections.IEnumerator> st, ref float wait)
{
    if (wait > 0f) { wait -= dt; return true; }
    for (int guard = 0; guard < 20000; guard++)
    {
        if (st.Count == 0) return false;
        var top = st.Peek();
        if (!top.MoveNext()) { st.Pop(); continue; }
        var c = top.Current;
        if (c == null) return true;
        if (c is UnityEngine.WaitForSeconds wfs) { wait = (float)secField.GetValue(wfs); return true; }
        if (c is System.Collections.IEnumerator ie) { st.Push(ie); continue; }
        return true;
    }
    return true;
}
Spawn((System.Collections.IEnumerator)dirType.GetMethod("TheFirstGulf", flags).Invoke(d, null)); var mainStack = tasks[0];
var fDest = typeof(YBR.Gameplay.CompanionFollower).GetField("m_Destination", flags); string error = null; int pressed = 0;
try
{
    for (int tick = 0; tick < 9000 && mainStack.Count > 0; tick++)
    {
        YBR.Narrative.Ch4Director.t_Time += dt;
        foreach (var w in new[] { toto, sc, tin, lion })
        {
            var f = w.GetComponent<YBR.Gameplay.CompanionFollower>(); if (!f.enabled || f.CurrentMode != YBR.Gameplay.CompanionFollower.Mode.MoveTo) continue;
            var to = (UnityEngine.Vector3)fDest.GetValue(f); var off = to - w.position; off.y = 0f; if (off.magnitude > 0.05f) { var p = w.position + off.normalized * UnityEngine.Mathf.Min(3f * dt, off.magnitude); p.y = G(p.x, p.z); w.position = p; }
        }
        UnityEngine.Physics.SyncTransforms();
        foreach (var s in new[] { "m_RideScarecrow", "m_RideDorothy", "m_CallLion" }) { var spot = Get<YBR.Gameplay.Interactable>(s); if (spot.enabled) { pressed++; spot.Interact(); log.Append("F: " + s + "\n"); } }
        for (int i = 0; i < tasks.Count; i++) { float w = waits[i]; bool alive = Advance(tasks[i], ref w); waits[i] = w; if (!alive && tasks[i] != mainStack) { tasks.RemoveAt(i); waits.RemoveAt(i); i--; } }
    }
}
catch (System.Exception e) { error = (e.InnerException ?? e).ToString(); }
YBR.Narrative.Ch4Director.t_Spawn = null; YBR.Narrative.Ch4Director.t_Talk = null;
Check("it ended", mainStack.Count == 0); Check("three rides were pressed", pressed == 3); Check("a rider did speak, so the check above did run", ridden > 0); Check("the Scarecrow is off his back", !sc.IsChildOf(lion)); Check("no error", error == null);
var text = "Passed " + passed + ", failed " + failed + "; " + talks + " talks\n" + log + (error ?? "");
string label = System.IO.File.Exists("D:/GameDev/_wip/n55/foot_label.txt") ? System.IO.File.ReadAllText("D:/GameDev/_wip/n55/foot_label.txt").Trim() : "x";
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/first_gulf_" + label + ".txt", text);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "passed " + passed + " failed " + failed + (error != null ? " threw" : "");
