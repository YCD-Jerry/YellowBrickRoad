// Chapter 8's own scene: the throne room, the balloon square, and home to the Kansas farm at dusk with Uncle Henry and Aunt Em.
var every = EVERY; var suffix = "SUFFIX";
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
UnityEngine.Vector3 K(float x, float y, float z) => YBR.Narrative.Ch8Layout.Kansas + V(x, y, z);
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int i = 0; i < 30; i++) { Halt(); yield return null; }
    HudVisible(false);
    var p = plr.transform;
    var cam = TakeCamera(58f);
    Place(p, V(1.2f, 0.5f, 101.5f), 20f);
    for (int i = 0; i < 120; i++) { Keys(); Halt(); yield return null; }
    System.Collections.IEnumerator Move(string name, UnityEngine.Vector3 e0, UnityEngine.Vector3 a0, UnityEngine.Vector3 e1, UnityEngine.Vector3 a1, float fov, int frames)
    {
        cam.fieldOfView = fov;
        for (int f = 0; f < frames; f++) { Pose(cam, e0, a0, e1, a1, f / (float)(frames - 1)); Halt(); yield return end; if (Keep(f, every)) Grab(name + suffix, f); }
    }
    yield return Move("c8_throne", V(-1f, 1.7f, 94f), V(3f, 2.4f, 110.6f), V(0.4f, 1.7f, 97.2f), V(4.7f, 2.2f, 110.6f), 58f, 270);
    Finish("c8 done; kansas " + YBR.Narrative.Ch8Layout.Kansas);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
