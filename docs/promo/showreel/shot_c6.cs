// Chapter 6's own scene: the party runs the road at the Emerald City; then the city in camera moves; the silver shoes on the bricks.
var every = EVERY; var suffix = "SUFFIX";
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int i = 0; i < 30; i++) { Halt(); yield return null; }
    HudVisible(false);
    var p = plr.transform; plr.InputEnabled = true;
    var log = "body:"; foreach (UnityEngine.Transform t in p) if (t.gameObject.activeSelf) log += " " + t.name;
    var cam = UnityEngine.Camera.main;
    // City moves first, while nothing else is going on.
    TakeCamera(50f);
    Place(p, V(0f, 0.5f, 40f), 0f);
    for (int i = 0; i < 120; i++) { Keys(); Halt(); yield return null; }
    System.Collections.IEnumerator Move(string name, UnityEngine.Vector3 e0, UnityEngine.Vector3 a0, UnityEngine.Vector3 e1, UnityEngine.Vector3 a1, float fov, int frames)
    {
        cam.fieldOfView = fov;
        for (int f = 0; f < frames; f++) { Pose(cam, e0, a0, e1, a1, f / (float)(frames - 1)); Halt(); yield return end; if (Keep(f, every)) Grab(name + suffix, f); }
    }
    yield return Move("c6_far", V(-1f, 1.8f, -64f), V(4f, 34f, 60f), V(0.5f, 3.2f, -52f), V(4f, 40f, 60f), 58f, 300);
    yield return Move("c6_street", V(-0.6f, 1.75f, 9f), V(0f, 16f, 60f), V(0.6f, 1.75f, 18f), V(0f, 18f, 60f), 62f, 270);
    yield return Move("c6_fountain", V(-5.5f, 1.7f, 52.5f), V(0f, 2.8f, 62f), V(-3.5f, 1.7f, 55f), V(0f, 3.4f, 62f), 60f, 270);
    // The party runs at the city: W + A, camera off her heading.
    cam.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = true; cam.fieldOfView = 40f;
    YBR.Gameplay.RoadPath road = null;
    foreach (var r in YBR.Gameplay.RoadPath.All) if (r.name == "YellowBrickRoad" && (road == null || r.Length > road.Length)) road = r;
    float al0 = road.Locate(V(0f, 0f, -75f), out float ac0);
    var at = road.PointAt(al0) + V(0f, 0.3f, 0f); var hd = road.PointAt(al0 + 4f) - road.PointAt(al0);
    if (hd.z < 0f) { hd = -hd; }
    float yaw = Heading(hd);
    Place(p, at, yaw);
    int n = 1; foreach (var name in new[] { "Toto", "Scarecrow", "TinWoodman", "Lion" })
    {
        var go = UnityEngine.GameObject.Find(name); log += " " + name + "=" + (go != null);
        if (go == null) continue;
        go.SetActive(true);
        var fol = go.GetComponent<YBR.Gameplay.CompanionFollower>(); if (fol == null) continue;
        Place(go.transform, at - hd.normalized * (1.8f + n * 1.5f) + UnityEngine.Quaternion.Euler(0f, yaw, 0f) * V((n % 2 == 0 ? 1f : -1f) * 0.8f, 0f, 0f), yaw); fol.enabled = true; fol.Follow(p); n++;
    }
    log += " runEnd " + p.position;
    // Shoes: a low camera trailing beside her feet, she walks (W only).
    TakeCamera(30f);
    var sAt = road.PointAt(road.Locate(V(0f, 0f, -55f), out float sac)) + V(0f, 0.3f, 0f); Place(p, sAt, yaw);
    look.SetYaw(yaw); for (int i = 0; i < 30; i++) { look.SetYaw(yaw); yield return null; }
    for (int i = 0; i < 60; i++) { Keys(); yield return null; }
    for (int f = 0; f < 240; f++)
    {
        Keys(UnityEngine.InputSystem.Key.W);
        var e = p.position + V(1.15f, 0.12f - p.position.y + p.position.y, -0.75f);
        cam.transform.position = new UnityEngine.Vector3(e.x, p.position.y + 0.14f, e.z);
        cam.transform.rotation = UnityEngine.Quaternion.LookRotation(p.position + V(0f, 0.12f, 0.05f) - cam.transform.position, UnityEngine.Vector3.up);
        yield return end; if (Keep(f, every)) Grab("c6_shoes" + suffix, f);
    }
    Finish(log);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
