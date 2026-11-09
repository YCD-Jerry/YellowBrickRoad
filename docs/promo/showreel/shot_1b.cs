// 1b: the same flight in the same place relative to the house, now in Oz: the door opens, Dorothy and Toto come out, the camera lifts to the spiral.
var every = EVERY; var suffix = "SUFFIX";
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int i = 0; i < 20; i++) { Halt(); yield return null; }
    int waited = 0; UnityEngine.Transform house = null;
    while (house == null && waited < 60 * 40)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
            if (t.name == "House" && YBR.WorldMap.ChunkRoot.Of(t)?.Chapter == 1) house = t;
        waited++; Halt(); yield return null;
    }
    var ch1 = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
    var door = new UnityEditor.SerializedObject(ch1).FindProperty("m_Door").objectReferenceValue as UnityEngine.Transform;
    for (int i = 0; i < 240; i++) { Halt(); yield return null; }
    HudVisible(false);
    var hud = UnityEngine.Object.FindAnyObjectByType<YBR.UI.Hud>(); hud.SetFadeInstant(0f);
    grade.SetSaturation(YBR.Narrative.Ch1DoorLight.k_OzSaturation);
    door.localRotation = UnityEngine.Quaternion.identity;
    var toto = UnityEngine.GameObject.Find("Toto").transform;
    var p = plr.transform;
    plr.InputEnabled = false;
    var cc = p.GetComponent<UnityEngine.CharacterController>(); cc.enabled = false;
    var fol = toto.GetComponent<YBR.Gameplay.CompanionFollower>(); if (fol != null) fol.enabled = false;
    var agent = toto.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (agent != null) agent.enabled = false;
    var cam = TakeCamera(38f);
    var look0 = new UnityEngine.Vector3(0f, 1.3f, -3f);
    float y0 = house.position.y;
    float ground(UnityEngine.Vector3 w) { return UnityEngine.Physics.Raycast(w + UnityEngine.Vector3.up * 1.1f, UnityEngine.Vector3.down, out var hit, 4f, ~(1 << 2)) ? hit.point.y : w.y; }
    const int count = 372; // film frames 292..663 of the opening
    int doorAt = 70, dorAt = 112, totoAt = 165, liftAt = 250;
    for (int f = 0; f < count; f++)
    {
        int film = 292 + f;
        float t0 = film / 300f;
        float s = 1f - UnityEngine.Mathf.Pow(1f - UnityEngine.Mathf.Clamp01(UnityEngine.Mathf.Min(t0, 1f) * 0.92f), 3f);
        // carry on from the 1a curve at its speed, decaying to a crawl
        float after = UnityEngine.Mathf.Max(0f, film - 300) / 60f;
        float extra = 6.5f * (1f - UnityEngine.Mathf.Exp(-after / 2.2f));
        var local = new UnityEngine.Vector3(UnityEngine.Mathf.Lerp(-4f, 0.3f, s), UnityEngine.Mathf.Lerp(1.3f, 1.6f, s), UnityEngine.Mathf.Lerp(-55f, -19.5f, s) + extra);
        float lift = Ease((f - liftAt) / 100f);
        local.y += lift * 1.7f;
        var e = house.TransformPoint(local); var a = house.TransformPoint(look0 + new UnityEngine.Vector3(0f, -lift * 0.6f, -lift * 1.5f));
        cam.transform.SetPositionAndRotation(e, UnityEngine.Quaternion.LookRotation(a - e, UnityEngine.Vector3.up));
        // Door: ease-out over 1.2 s.
        float d = UnityEngine.Mathf.Clamp01((f - doorAt) / 72f);
        door.localRotation = UnityEngine.Quaternion.Euler(0f, 100f * (1f - UnityEngine.Mathf.Pow(1f - d, 3f)), 0f);
        // Walk out, door z is -3 in the house's own coordinates.
        var w = house.TransformPoint(0f, 0f, f < dorAt ? 1.5f : -1.0f - (f - dorAt) / 60f * 1.35f); w.y = f < dorAt + 60 ? y0 : ground(w);
        p.SetPositionAndRotation(w + UnityEngine.Vector3.up * 0.33f, house.rotation * UnityEngine.Quaternion.Euler(0f, 180f, 0f));
        var tw = house.TransformPoint(0.55f, 0f, f < totoAt ? 1.5f : -1.0f - (f - totoAt) / 60f * 2.6f); tw.y = f < totoAt + 30 ? y0 : ground(tw);
        toto.SetPositionAndRotation(tw, house.rotation * UnityEngine.Quaternion.Euler(0f, 180f, 0f));
        Halt();
        yield return end;
        if (Keep(f, every)) Grab("s1b" + suffix, film);
    }
    Finish("1b done; house " + house.position + " yaw " + house.eulerAngles.y + " waited " + waited);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
