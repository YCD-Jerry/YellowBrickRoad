// New opening (user, 2026-11-10): Dorothy inside the Chapter 1 house opens the door and runs straight out; the cut to the FPV take
// comes in the door light's white. All real: Chapter 1's director runs as in the game (no Halt), keys go through the Input System.
// HUD canvases are hidden (the door light is post-processing, not a canvas). Frames are kept only from the moment she stands at the door.
var every = EVERY; var suffix = "SUFFIX";
var hud = UnityEngine.Object.FindAnyObjectByType<YBR.UI.Hud>();
var interactor = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.PlayerInteractor>();
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    var log = new System.Text.StringBuilder();
    var p = plr.transform;
    // The chapter's own opening (title, story pages), Space after each page as a player would; nothing saved.
    YBR.Narrative.Ch1Director dir = null; int waited = 0, since = 0;
    while (waited < 60 * 70)
    {
        dir = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch1Director>();
        if (dir != null && plr.InputEnabled && !hud.NarrationShowing && hud.FadeAlpha < 0.01f && waited > 240) break;
        since++;
        if (hud.NarrationShowing && since > 60 * 3) { Keys(UnityEngine.InputSystem.Key.Space); since = 0; } else Keys();
        yield return null; waited++;
    }
    log.Append("room after " + waited + "; ");
    var so = new UnityEditor.SerializedObject(dir);
    var doorSpot = (so.FindProperty("m_DoorInside").objectReferenceValue as UnityEngine.Component).transform;
    var leaf = so.FindProperty("m_Door").objectReferenceValue as UnityEngine.Transform;
    var house = so.FindProperty("m_House").objectReferenceValue as UnityEngine.Transform;
    // Walk to the door as a player would, out of shot, until the game offers F.
    for (int g = 0; g < 60 * 20 && interactor.Current == null; g++)
    {
        var to = doorSpot.position - p.position; to.y = 0f;
        look.SetYaw(UnityEngine.Mathf.MoveTowardsAngle(look.transform.eulerAngles.y, Heading(to), 3f));
        Keys(to.magnitude > 0.9f ? new[] { UnityEngine.InputSystem.Key.W } : new UnityEngine.InputSystem.Key[0]);
        yield return null;
    }
    HudVisible(false);
    // Settle: stand, the camera behind her, looking at the door (yaw = the way out), a little lower than play height.
    var outWay = house.TransformDirection(UnityEngine.Vector3.back); outWay.y = 0f;
    float yaw = Heading(outWay);
    // On the door's centre line, a step inside (the door is at the house's local z -3), facing out.
    var spot = house.TransformPoint(0f, 0f, -3f + INSIDE); spot.y = p.position.y;
    Place(p, spot, yaw);
    for (int i = 0; i < 90; i++) { Keys(); look.SetYaw(yaw); look.SetRadius(RADIUS); Pitch(PITCH); yield return null; }
    log.Append("at door, focus " + (interactor.Current ? interactor.Current.name : "-") + "; ");
    // The spiral plaza's centre: the user wants the cut when she reaches it (2026-11-10).
    UnityEngine.Vector3 centre = UnityEngine.Vector3.zero;
    foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
        if (t.name == "SpiralBrickPlaza" && YBR.WorldMap.ChunkRoot.Of(t)?.Chapter == 1) { var r = t.GetComponent<UnityEngine.Renderer>(); centre = r != null ? r.bounds.center : t.position; }
    log.Append("spiral centre " + centre + "; ");
    int openAt = -1, doorwayAt = -1, centreAt = -1; float best = 1e9f;
    for (int f = 0; f < 60 * 6; f++)
    {
        bool open = UnityEngine.Quaternion.Angle(leaf.localRotation, UnityEngine.Quaternion.identity) > 1f;
        if (open && openAt < 0) openAt = f;
        if (f == PRESS) Keys(UnityEngine.InputSystem.Key.F);
        else if (openAt >= 0 && f >= openAt + RUNAFTER) Keys(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift);
        else Keys();
        look.SetYaw(yaw); Pitch(PITCH);
        var local = house.InverseTransformPoint(p.position);
        if (doorwayAt < 0 && openAt >= 0 && local.z < -2.9f) doorwayAt = f;
        var flat = p.position - centre; flat.y = 0f;
        if (doorwayAt >= 0 && flat.magnitude < best) { best = flat.magnitude; centreAt = f; }
        yield return end; if (Keep(f, every)) Grab("w1_house" + suffix, f);
        if (centreAt >= 0 && f > centreAt + 40 && flat.magnitude > best + 0.5f) break;
    }
    Finish(log + "open " + openAt + " doorway " + doorwayAt + " centre " + centreAt + " (" + best.ToString("F2") + " m)" + " (white peaks k_Rise=" + YBR.Narrative.Ch1DoorLight.k_Rise + " s after the doorway)");
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
