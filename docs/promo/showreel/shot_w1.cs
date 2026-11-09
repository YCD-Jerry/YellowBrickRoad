// World, Chapter 1, all real: F at the door with its prompt; one story page; M for the big map; Dorothy running with the chapter's lettering over her.
var every = EVERY; var suffix = "SUFFIX";
var hud = UnityEngine.Object.FindAnyObjectByType<YBR.UI.Hud>();
var interactor = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.PlayerInteractor>();
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    var log = new System.Text.StringBuilder();
    var p = plr.transform;
    // Record the chapter's own opening: title card, story pages; Space after each has been read, as a player would.
    YBR.Narrative.Ch1Director dir = null; int waited = 0; int since = 0;
    while (waited < 60 * 70)
    {
        dir = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch1Director>();
        if (dir != null && plr.InputEnabled && !hud.NarrationShowing && hud.FadeAlpha < 0.01f && waited > 240) break;
        since++;
        if (hud.NarrationShowing && since > 60 * 6) { Keys(UnityEngine.InputSystem.Key.Space); since = 0; } else Keys();
        yield return end; if (Keep(waited, every)) Grab("w1_open" + suffix, waited); waited++;
    }
    log.Append("room after " + waited + " ");
    for (int i = 0; i < 180; i++) { Keys(); yield return null; }
    // A: walk to the door, press F when the game offers it.
    var so = new UnityEditor.SerializedObject(dir);
    var door = (so.FindProperty("m_DoorInside").objectReferenceValue as UnityEngine.Component).transform;
    var leaf = so.FindProperty("m_Door").objectReferenceValue as UnityEngine.Transform;
    int g = 0; int openedAt = -1; bool hadFocus = false; float camY = 0f;
    while (g < 60 * 30 && (openedAt < 0 || g < openedAt + 60 * 9))
    {
        var to = door.position - p.position; to.y = 0f;
        if (openedAt < 0)
        {
            look.SetYaw(UnityEngine.Mathf.MoveTowardsAngle(look.transform.eulerAngles.y, Heading(to), 1.5f)); p.rotation = UnityEngine.Quaternion.RotateTowards(p.rotation, UnityEngine.Quaternion.Euler(0f, Heading(to), 0f), 4f);
            if (interactor.Current != null) hadFocus = true;
            if (to.magnitude > 1.0f && !hadFocus) Keys(UnityEngine.InputSystem.Key.W);
            else if (g % 50 == 40) Keys(UnityEngine.InputSystem.Key.F);
            else Keys();
            if (UnityEngine.Quaternion.Angle(leaf.localRotation, UnityEngine.Quaternion.identity) > 1f) { openedAt = g; log.Append("door opened at " + g + "\n"); }
        }
        else { Keys(); look.SetYaw(UnityEngine.Mathf.MoveTowardsAngle(look.transform.eulerAngles.y, Heading(to), 1.5f)); }
        yield return end; if (Keep(g, every)) Grab("w1_door" + suffix, g); g++;
    }
    log.Append("cur " + (interactor.Current ? interactor.Current.name : "-") + " door frames " + g + " focus " + hadFocus + " opened " + openedAt + "\n");
    // C: the big map, M and M.
    Dress();
    for (int m = 0; m < 60 * 8; m++)
    {
        if (m == 30 || m == 60 * 6) Keys(UnityEngine.InputSystem.Key.M); else Keys();
        yield return end; if (Keep(m, every)) Grab("w1_map" + suffix, m);
    }
    // D: run, the chapter's lettering over the live picture.
    YBR.Gameplay.RoadPath road = RoadOf(1, 100f);
    HudVisible(false);
    Halt(); Dress();
    float along = 4f; var at = road.PointAt(along); var head = road.PointAt(along + 5f) - at; float yaw = Heading(head);
    Place(p, at + UnityEngine.Vector3.up * 0.25f, yaw);
    var tf = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.CompanionFollower>();
    if (tf != null) { Place(tf.transform, at - head.normalized * 2f, yaw); tf.enabled = true; tf.Follow(p); }
    look.SetRadius(5.5f); Pitch(11f);
    float camYaw = yaw - 135f;
    for (int i = 0; i < 90; i++) { Pitch(11f); look.SetYaw(camYaw); Keys(); yield return null; }
    for (int f = 0; f < 540; f++)
    {
        Keys(UnityEngine.InputSystem.Key.S, UnityEngine.InputSystem.Key.D, UnityEngine.InputSystem.Key.LeftShift);
        along = road.Locate(p.position, out float across);
        var want = Heading(road.PointAt(along + 7f) - p.position) - 135f;
        camYaw = UnityEngine.Mathf.MoveTowardsAngle(camYaw, want, 1f);
        look.SetYaw(camYaw); Pitch(11f);
        yield return end; if (Keep(f, every)) Grab("w1_run" + suffix, f);
    }
    Finish(log + "run along " + along.ToString("F0"));
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
