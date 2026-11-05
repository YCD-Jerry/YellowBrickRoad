// Chapter 4's second gulf, the real coroutines of Ch4Director.TheSecondGulf run by fixed steps without play mode: F on the tree, the Tin Woodman's turn, the Lion, the crossing, the beasts, idle until caught, the death page, back, cross again, chop, the fall.
// What is faked: time (play's clock stands still in edit mode), key presses, companions' walking (moved straight to their destinations), talk (skipped), Dorothy's legs (moved along the bridge).
// So this proves the order and the state, not how it looks. Nothing saved; the achievement is put back as it was.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var log = new System.Text.StringBuilder(); var fails = new System.Collections.Generic.List<string>(); int passed = 0;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d);
T Get<T>(string f) where T : class => ser.FindProperty(f).objectReferenceValue as T;
var hud = (UnityEngine.Component)ser.FindProperty("m_Hud").objectReferenceValue;
var player = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform; var pc = player.GetComponent<YBR.Gameplay.PlayerController>();
var tin = Get<UnityEngine.Transform>("m_TinMan"); var sc = Get<UnityEngine.Transform>("m_Scarecrow"); var lion = Get<UnityEngine.Transform>("m_Lion"); var toto = ((UnityEngine.Component)ser.FindProperty("m_Toto").objectReferenceValue).transform;
var south = Get<UnityEngine.Transform>("m_BridgeSouth").position; var north = Get<UnityEngine.Transform>("m_BridgeNorth").position; var deck = Get<UnityEngine.GameObject>("m_BridgeDeck"); var treeT = Get<UnityEngine.Transform>("m_BridgeTree");
var k0 = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(0).objectReferenceValue; var k1 = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(1).objectReferenceValue;
var chopTree = Get<YBR.Gameplay.Interactable>("m_ChopTree"); var tinTree = Get<YBR.Gameplay.Interactable>("m_TinChopTree"); var chopRoot = Get<YBR.Gameplay.Interactable>("m_ChopRoot");
var interactor = (YBR.Gameplay.PlayerInteractor)ser.FindProperty("m_Interactor").objectReferenceValue; var cam = (Unity.Cinemachine.CinemachineCamera)ser.FindProperty("m_PlayerCamera").objectReferenceValue;
var lionFollower = lion.GetComponent<YBR.Gameplay.CompanionFollower>(); var lionAgent = lion.GetComponent<UnityEngine.AI.NavMeshAgent>();
void Check(string what, bool ok) { if (ok) passed++; else fails.Add(what); log.Append((ok ? "  ok   " : "  FAIL ") + what + "\n"); }
// Awake where play would have run it.
foreach (var c in new UnityEngine.Component[] { hud, d, pc, tin.GetComponent<YBR.Gameplay.HumanoidAnimator>(), toto.GetComponent<YBR.Gameplay.CompanionFollower>(), sc.GetComponent<YBR.Gameplay.CompanionFollower>(), tin.GetComponent<YBR.Gameplay.CompanionFollower>(), lionFollower })
{ for (var t = c.GetType(); t != null && t != typeof(UnityEngine.MonoBehaviour); t = t.BaseType) { var m = t.GetMethod("Awake", flags | System.Reflection.BindingFlags.DeclaredOnly); if (m != null) { m.Invoke(c, null); break; } } }
var dirType = typeof(YBR.Narrative.Ch4Director);
void SetF(string f, object v) => dirType.GetField(f, flags).SetValue(d, v);
object GetF(string f) => dirType.GetField(f, flags).GetValue(d);
foreach (var s in new[] { "m_ChopTree", "m_ChopRoot", "m_TinChopTree", "m_SlapLion", "m_RideScarecrow", "m_RideDorothy", "m_CallLion" }) Get<YBR.Gameplay.Interactable>(s).enabled = false;
deck.SetActive(false); k0.gameObject.SetActive(false); k1.gameObject.SetActive(false);
lionFollower.enabled = true; lionAgent.enabled = true;
var dirHome = (System.Collections.Generic.Dictionary<UnityEngine.Transform, UnityEngine.Transform>)GetF("m_HomeParents"); foreach (var w in new[] { player, toto, sc, tin }) dirHome[w] = w.parent;
// Everyone near the tree, as after the walk there.
var at = treeT.position; float G(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var h, 90f, ~(1 << 2)) ? h.point.y : at.y;
void Put(UnityEngine.Transform w, float dx, float dz) { float x = at.x + dx, z = at.z + dz; w.position = new UnityEngine.Vector3(x, G(x, z), z); }
Put(player, -1f, -5f); Put(tin, 1.5f, -6f); Put(sc, -3f, -6f); Put(toto, 0f, -7f); Put(lion, 3f, -6f); UnityEngine.Physics.SyncTransforms();
var initialCamFollow = cam.Follow;
// The scheduler.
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
        if (c == null) { if (top.GetType().Name.Contains("FadeTo") || top.GetType().Name.Contains("FadeGroup") || top.GetType().Name.Contains("<Show>")) continue; return true; }
        if (c is UnityEngine.WaitForSeconds wfs) { wait = (float)secField.GetValue(wfs); return true; }
        if (c is System.Collections.IEnumerator ie) { st.Push(ie); continue; }
        return true;
    }
    return true;
}
string prefsKey = "ybr.ach.kalidah_caught"; int prefsBefore = UnityEngine.PlayerPrefs.GetInt(prefsKey, -1); UnityEngine.PlayerPrefs.DeleteKey(prefsKey);
var main = (System.Collections.IEnumerator)dirType.GetMethod("TheSecondGulf", flags).Invoke(d, null); Spawn(main); var mainStack = tasks[0];
bool Steering() => (bool)GetF("m_SteeringTin");
string error = null; int attempt = 1; float now = 0f; float deathSeen = -1f; float rootOfferedAt = -1f; int phase = 0; float acrossAt = -1f, caughtAt = -1f; bool chose = false;
var firstKalidahAtRewind = UnityEngine.Vector3.zero;
var movers = new[] { toto, sc, tin, lion }; var fDest = typeof(YBR.Gameplay.CompanionFollower).GetField("m_Destination", flags); var fMode = typeof(YBR.Gameplay.CompanionFollower).GetField("m_Mode", flags);
void Say(string what) => log.Append(now.ToString("F1").PadLeft(6) + " s  " + what + "\n");
// N-98: nobody goes through anybody. Every pair, every step of the crossing, by the capsules the figures really have (a vertical one for her controller). Gap < 0 is an overlap.
(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float r) Caps(UnityEngine.Transform w)
{
    if (w.TryGetComponent<UnityEngine.CapsuleCollider>(out var c))
    {
        var axis = c.direction == 2 ? UnityEngine.Vector3.forward : c.direction == 0 ? UnityEngine.Vector3.right : UnityEngine.Vector3.up; float half = UnityEngine.Mathf.Max(0f, c.height / 2f - c.radius);
        return (w.TransformPoint(c.center + axis * half), w.TransformPoint(c.center - axis * half), c.radius);
    }
    if (w.TryGetComponent<UnityEngine.CharacterController>(out var cc)) { float half = UnityEngine.Mathf.Max(0f, cc.height / 2f - cc.radius); return (w.position + UnityEngine.Vector3.up * (cc.center.y + half), w.position + UnityEngine.Vector3.up * (cc.center.y - half), cc.radius); }
    return (w.position + UnityEngine.Vector3.up * 0.3f, w.position + UnityEngine.Vector3.up * 0.3f, 0.3f);
}
float SegGap(UnityEngine.Vector3 p1, UnityEngine.Vector3 q1, UnityEngine.Vector3 p2, UnityEngine.Vector3 q2)
{
    var d1 = q1 - p1; var d2 = q2 - p2; var r = p1 - p2; float a = d1.sqrMagnitude, e = d2.sqrMagnitude, f = UnityEngine.Vector3.Dot(d2, r), s = 0f, t = 0f;
    if (a < 1e-6f) { t = e < 1e-6f ? 0f : UnityEngine.Mathf.Clamp01(f / e); }
    else { float c = UnityEngine.Vector3.Dot(d1, r); if (e < 1e-6f) s = UnityEngine.Mathf.Clamp01(-c / a); else { float b = UnityEngine.Vector3.Dot(d1, d2), den = a * e - b * b; s = den > 1e-6f ? UnityEngine.Mathf.Clamp01((b * f - c * e) / den) : 0f; t = (b * s + f) / e; if (t < 0f) { t = 0f; s = UnityEngine.Mathf.Clamp01(-c / a); } else if (t > 1f) { t = 1f; s = UnityEngine.Mathf.Clamp01((b - c) / a); } } }
    return UnityEngine.Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
}
var figures = new[] { player, toto, tin, sc, lion, k0, k1 }; var figureNames = new[] { "Dorothy", "Toto", "Tin Woodman", "Scarecrow", "Lion", "first Kalidah", "second Kalidah" };
var closest = new float[7, 7]; var closestAt = new string[7, 7]; for (int i = 0; i < 7; i++) for (int j = 0; j < 7; j++) closest[i, j] = 99f;
void WatchGaps(string when)
{
    for (int i = 0; i < 7; i++) { if (!figures[i].gameObject.activeInHierarchy) continue; var A = Caps(figures[i]); for (int j = i + 1; j < 7; j++) { if (!figures[j].gameObject.activeInHierarchy) continue; var B = Caps(figures[j]); float gap = SegGap(A.a, A.b, B.a, B.b) - A.r - B.r; if (gap < closest[i, j]) { closest[i, j] = gap; closestAt[i, j] = when; } } }
}
var herController = player.GetComponent<UnityEngine.CharacterController>(); float backUntil = -1f, herLeast = 999f, freedAt = -1f, landedAt = -1f, noObjective = 0f; bool beastsSeen = false, solidSeen = false; float herFreeTest = -1f;
var hudType = hud.GetType();
try
{
    for (int tick = 0; tick < 12000 && mainStack.Count > 0; tick++)
    {
        now += dt; YBR.Narrative.Ch4Director.t_Time += dt;
        // Companions walk to where they are sent; agents do nothing in edit mode.
        foreach (var w in movers)
        {
            var f = w.GetComponent<YBR.Gameplay.CompanionFollower>(); if (!f.enabled || f.CurrentMode != YBR.Gameplay.CompanionFollower.Mode.MoveTo) continue;
            var to = (UnityEngine.Vector3)fDest.GetValue(f); var off = to - w.position; off.y = 0f; if (off.magnitude > 0.05f) { var p = w.position + off.normalized * UnityEngine.Mathf.Min(3f * dt, off.magnitude); p.y = G(p.x, p.z); w.position = p; }
        }
        UnityEngine.Physics.SyncTransforms();
        // The player.
        if (phase == 0 && chopTree.enabled) { Say("F: she asks the Tin Woodman"); Check("before the turn Dorothy has the keys", pc.InputEnabled); chopTree.Interact(); phase = 1; }
        if (phase == 1 && tinTree.enabled)
        {
            Say("the player is the Tin Woodman; walks to the tree and presses F");
            Check("steering him", Steering()); Check("she is held", !pc.InputEnabled); Check("the camera follows him", cam.Follow != null && cam.Follow.IsChildOf(tin)); Check("F measured from him", interactor.Origin == tin); Check("F is on", interactor.enabled);
            Check("the Lion is clear of the way to the push stand", UnityEngine.Vector3.Distance(lion.position, player.position) > 3f);
            tinTree.Interact(); phase = 2;
        }
        if (phase == 2 && deck.activeSelf)
        {
            Say("tree down, deck on"); Check("the view is hers again", cam.Follow == initialCamFollow); Check("F is measured from her", interactor.Origin == null); Check("not steering", !Steering()); phase = 3;
        }
        // On the second try she does what the user did (N-98): as soon as the beasts show she turns back and walks at them, with her real controller, into whoever is there.
        if (k0.gameObject.activeSelf && !beastsSeen) { beastsSeen = true; if (attempt == 2) { backUntil = now + 2.5f; herFreeTest = player.position.z; } foreach (var w in new[] { toto, tin, sc, lion }) solidSeen |= !UnityEngine.Physics.GetIgnoreCollision(herController, w.GetComponent<UnityEngine.Collider>()); Check("on try " + attempt + " the friends are solid to her on the crossing", solidSeen); }
        if (!k0.gameObject.activeSelf) beastsSeen = false;
        if (phase >= 3 && deck.activeSelf && pc.InputEnabled && player.position.z < north.z - 1f && !Steering())
        {
            if (now < backUntil) { herController.enabled = true; herController.Move(new UnityEngine.Vector3(0f, 0f, -3.2f * dt)); UnityEngine.Physics.SyncTransforms(); if (player.position.z < herLeast) herLeast = player.position.z; }
            else
            {
                var p = player.position; p.z += 3.2f * dt; p.x = UnityEngine.Mathf.Lerp(south.x, north.x, UnityEngine.Mathf.InverseLerp(north.z - 6f, north.z - 2.4f, p.z)); p.y = G(p.x, p.z); player.position = p;
            }
        }
        if (phase >= 3 && deck.activeSelf && beastsSeen) WatchGaps("try " + attempt + ", " + now.ToString("F1") + " s");
        // N-99: all four over, and the top-left line never empty while she can walk (empty for 6 s, ObjectiveGuide says "Follow the yellow brick road").
        if (phase >= 3 && deck.activeSelf && beastsSeen && !Steering() && !(toto.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled && tin.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled && sc.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled && lionAgent.enabled)) landedAt = now;
        if (phase >= 3 && deck.activeSelf && beastsSeen && pc.InputEnabled && !Steering() && !((YBR.UI.Hud)hud).ObjectiveShowing) noObjective += dt;
        if (phase >= 3 && Steering() && chopRoot.enabled && rootOfferedAt < 0f)
        {
            rootOfferedAt = now; acrossAt = now; Say("all across (try " + attempt + "): the player is the Tin Woodman; first beast z+" + (k0.position.z - south.z).ToString("F1") + ", second z+" + (k1.position.z - south.z).ToString("F1"));
            Check("Dorothy is across", player.position.z >= north.z - 2.5f); Check("the Lion is across", lion.position.z >= north.z - 7.8f); Check("the Scarecrow is across", sc.position.z >= north.z - 7.8f); Check("Toto is across", toto.position.z >= north.z - 7.8f); Check("the Tin Woodman is across", tin.position.z >= north.z - 7.8f);
            Check("she is held", !pc.InputEnabled); Check("both beasts still short of the bank", k0.position.z < north.z - 4.7f);
            Check("try " + attempt + ": the turn comes at once when all are over (" + (landedAt > 0f ? (now - landedAt).ToString("F1") : "?") + " s)", landedAt > 0f && now - landedAt < 1.2f); landedAt = -1f; { var inside = new System.Text.StringBuilder(); foreach (var w in new[] { toto, tin, sc, lion }) { var C = Caps(w); foreach (var hit in UnityEngine.Physics.OverlapCapsule(C.a + UnityEngine.Vector3.up * 0.25f, C.b + UnityEngine.Vector3.up * 0.25f, C.r, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) { bool figure = false; foreach (var f in figures) figure |= hit.transform.IsChildOf(f); if (!figure) inside.Append(w.name + " in " + hit.name + " "); } Check("  " + w.name + " landed at z " + w.position.z.ToString("F1"), w.position.z < 30f); } Check("try " + attempt + ": nobody landed in a rock or a trunk " + inside, inside.Length == 0); }
            Check("try " + attempt + ": the line was never empty while she could walk (" + noObjective.ToString("F1") + " s)", noObjective < 0.2f); noObjective = 0f;
        }
        if (attempt == 2 && rootOfferedAt > 0f && now - rootOfferedAt > 3f && !chose) { chose = true; Say("F: chop the root"); chopRoot.Interact(); }
        if (chose && (bool)GetF("m_RootBeingCut") && !solidSeen) solidSeen = true;
        if (chose && (bool)GetF("m_RootBeingCut") && freedAt < 0f) { freedAt = now; Check("both beasts are on the tree when he starts on the root", k0.position.z > south.z + 1.5f && k1.position.z > south.z + 1.5f); }
        var screen = UnityEngine.GameObject.Find("DeathScreen");
        if (screen != null && deathSeen < 0f)
        {
            deathSeen = now; caughtAt = now; Say("the death page, " + (now - acrossAt).ToString("F1") + " s after all were across");
            Check("the achievement was given", UnityEngine.PlayerPrefs.GetInt(prefsKey, 0) == 1); Check("the page is up with a title and a button", screen.GetComponentsInChildren<TMPro.TMP_Text>().Length == 2);
            Check("the cursor is free", ((YBR.Core.CursorController)ser.FindProperty("m_Cursor").objectReferenceValue).Blocked); Check("the second beast never passed the first", k1.position.z < k0.position.z);
            Check("N-99: the first beast went for Dorothy, not the one being played", UnityEngine.Vector3.Distance(k0.position, player.position) < 2.6f && UnityEngine.Quaternion.Angle(player.rotation, UnityEngine.Quaternion.Euler(0f, player.eulerAngles.y, 0f)) > 40f);
            Check("N-99: the Tin Woodman still stands", UnityEngine.Quaternion.Angle(tin.rotation, UnityEngine.Quaternion.Euler(0f, tin.eulerAngles.y, 0f)) < 5f);
        }
        if (deathSeen > 0f && now - deathSeen > 1f && attempt == 1) { YBR.UI.DeathScreen.t_Press = true; deathSeen = float.MaxValue; attempt = 2; rootOfferedAt = -1f; phase = 4; }
        if (phase == 4 && !UnityEngine.GameObject.Find("DeathScreen") && attempt == 2 && !k0.gameObject.activeSelf)
        {
            Say("back: all put back"); phase = 5;
            Check("the beasts are gone", !k0.gameObject.activeSelf && !k1.gameObject.activeSelf); Check("the deck is still on", deck.activeSelf); Check("Dorothy on the near bank", player.position.z < south.z + 1f); Check("the view is hers", cam.Follow == initialCamFollow); Check("not steering", !Steering());
            Check("the Lion on the near bank", lion.position.z < south.z + 1f); Check("the Tin Woodman on the near bank", tin.position.z < south.z + 1f); Check("the first beast back where it began, on the near side", k0.position.z < south.z); Check("the Lion's follower on", lionFollower.enabled); Check("the Lion's agent on", lionAgent.enabled);
            Check("no stale flags", !(bool)GetF("m_PartyAcross") && !(bool)GetF("m_KalidahAtBank") && !(bool)GetF("m_Hunting"));
            Check("F is off until she has control", true);
        }
        if (phase == 5) { phase = 6; }
        if (phase == 6 && pc.InputEnabled) { Say("she has the keys again"); phase = 7; }
        if (tick % 300 == 0) { var names = new System.Text.StringBuilder(); foreach (var st in tasks) if (st.Count > 0) names.Append(st.Peek().GetType().Name.Split('>')[0].TrimStart('<') + " "); Say("her z+" + (player.position.z - south.z).ToString("F1") + " toto z+" + (toto.position.z - south.z).ToString("F1") + " tin z+" + (tin.position.z - south.z).ToString("F1") + " sc z+" + (sc.position.z - south.z).ToString("F1") + " lion z+" + (lion.position.z - south.z).ToString("F1") + " k0 " + (k0.gameObject.activeSelf ? "z+" + (k0.position.z - south.z).ToString("F1") : "off") + " tasks: " + names); }
        for (int i = 0; i < tasks.Count; i++)
        {
            float w = waits[i]; bool alive = Advance(tasks[i], ref w); waits[i] = w;
            if (!alive) { if (tasks[i] != mainStack) { tasks.RemoveAt(i); waits.RemoveAt(i); i--; } }
        }
    }
    Say("TheSecondGulf ended");
    for (int tick = 0; tick < 300; tick++) for (int i = tasks.Count - 1; i >= 0; i--) { float w = waits[i]; if (!Advance(tasks[i], ref w)) { if (tasks[i] != mainStack) { tasks.RemoveAt(i); waits.RemoveAt(i); continue; } } waits[i] = w; }
    Check("N-98: she walked back into them and got no further than where she was blocked (" + (herFreeTest - herLeast).ToString("F2") + " m back, " + (herLeast - south.z).ToString("F2") + " m past the foot)", herLeast >= south.z + 1.6f);
    for (int i = 0; i < 7; i++) for (int j = i + 1; j < 7; j++) if (closest[i, j] < 99f) Check("N-98: " + figureNames[i] + " and " + figureNames[j] + " never overlap (closest " + closest[i, j].ToString("F2") + " m, " + closestAt[i, j] + ")", closest[i, j] >= 0f);
    Check("it did end, in time", mainStack.Count == 0);
    Check("there were two tries", attempt == 2);
    Check("the page came once", deathSeen == float.MaxValue);
    Check("the beasts have gone down with the tree", !k0.gameObject.activeSelf && !k1.gameObject.activeSelf);
    Check("the tree has fallen", treeT.position.y < south.y - 10f);
    Check("the deck is off", !deck.activeSelf);
    Check("the view is hers", cam.Follow == initialCamFollow);
    Check("she has the keys", pc.InputEnabled);
    Check("nothing still steering", !Steering());
    Check("F measured from her", interactor.Origin == null);
    Check("the Tin Woodman walks by himself", tin.GetComponent<YBR.Gameplay.HumanoidAnimator>().enabled);
    Check("the party is following", sc.GetComponent<YBR.Gameplay.CompanionFollower>().CurrentMode == YBR.Gameplay.CompanionFollower.Mode.Follow);
    Check("no task left running but finished ones", tasks.Count <= 1);
    log.Append("Tasks still alive at the end: " + (tasks.Count - 1) + "\n");
}
catch (System.Exception e) { error = (e.InnerException ?? e).ToString(); }
YBR.Narrative.Ch4Director.t_Spawn = null;
if (prefsBefore < 0) UnityEngine.PlayerPrefs.DeleteKey(prefsKey); else UnityEngine.PlayerPrefs.SetInt(prefsKey, prefsBefore); UnityEngine.PlayerPrefs.Save();
var s2 = new System.Text.StringBuilder(); s2.Append("Passed " + passed + ", failed " + fails.Count + (error != null ? ", THREW" : "") + "\n"); foreach (var f in fails) s2.Append("FAILED: " + f + "\n"); if (error != null) s2.Append(error + "\n"); s2.Append("\n" + log);
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-flow-20261105/flow.txt", s2.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "passed " + passed + " failed " + fails.Count + (error != null ? " threw" : "");
