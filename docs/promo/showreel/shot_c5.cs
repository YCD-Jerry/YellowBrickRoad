// Chapter 5's own scene (its evening light): the poppy field, then the party running the road past it (real keys, real follow camera).
var every = EVERY; var suffix = "SUFFIX";
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int i = 0; i < 30; i++) { Halt(); yield return null; }
    HudVisible(false);
    plr.InputEnabled = true;
    var p = plr.transform;
    YBR.Gameplay.RoadPath road = null;
    foreach (var r in YBR.Gameplay.RoadPath.All) if (r.name == "YellowBrickRoad" && (road == null || r.Length > road.Length)) road = r;
    var log = "road " + road.PointAt(0f) + " len " + road.Length.ToString("F0") + " body:";
    foreach (UnityEngine.Transform t in p) if (t.gameObject.activeSelf) log += " " + t.name;

    if (DOPOPPY) {
    // A: poppies, low, slow push.
    Place(p, new UnityEngine.Vector3(0f, 1f, 30f), 90f);
    for (int i = 0; i < 120; i++) { Keys(); Halt(); yield return null; }
    var cam = TakeCamera(44f);
    var e0 = new UnityEngine.Vector3(29f, 1.7f, 14.5f); var a0 = new UnityEngine.Vector3(10f, 1.1f, 27f);
    var e1 = new UnityEngine.Vector3(26f, 1.45f, 17f); var a1 = new UnityEngine.Vector3(8f, 1.3f, 28f);
    for (int f = 0; f < 420; f++) { Pose(cam, e0, a0, e1, a1, f / 419f); yield return end; if (Keep(f, every)) Grab("c5_poppy" + suffix, f); }

    }
    var cam2 = UnityEngine.Camera.main;
    // B: everyone running: W + D, the camera 45 degrees off the heading.
    cam2.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = true;
    cam2.fieldOfView = 40f;
    float along = 3f;
    var at = road.PointAt(along); var head = road.PointAt(along + 4f) - at; float yaw = Heading(head);
    Place(p, at + UnityEngine.Vector3.up * 0.2f, yaw);
    int n = 1;
    foreach (var name in new[] { "Toto", "Scarecrow", "TinWoodman", "Lion" })
    {
        var go = UnityEngine.GameObject.Find(name); log += " " + name + "=" + (go != null);
        if (go == null) continue;
        var fol = go.GetComponent<YBR.Gameplay.CompanionFollower>();
        if (fol == null) continue;
        Place(go.transform, at - head.normalized * (2f + n * 1.7f) + UnityEngine.Vector3.right * (n % 2 == 0 ? 0.9f : -0.9f), yaw);
        fol.Follow(p);
        n++;
    }
    look.SetRadius(5.5f); Pitch(10f);
    float camYaw = yaw - 135f;
    for (int i = 0; i < 90; i++) { Pitch(10f); look.SetYaw(camYaw); yield return null; }
    for (int f = 0; f < 480; f++)
    {
        Keys(UnityEngine.InputSystem.Key.S, UnityEngine.InputSystem.Key.D, UnityEngine.InputSystem.Key.LeftShift);
        along = road.Locate(p.position, out float across);
        var want = Heading(road.PointAt(along + 7f) - p.position) - 135f;
        camYaw = UnityEngine.Mathf.MoveTowardsAngle(camYaw, want, 60f / 60f);
        look.SetYaw(camYaw); Pitch(10f);
        yield return end; if (Keep(f, every)) Grab("c5_party" + suffix, f);
    }
    Finish(log + " pos " + p.position + " along " + along.ToString("F0"));
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
