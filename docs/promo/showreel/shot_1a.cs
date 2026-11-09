// 1a: Kansas. Fly low over the golden prairie to the house, the storm rolling in over the last two seconds. Runs 8 frames past the cut.
var every = EVERY; var suffix = "SUFFIX";
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int i = 0; i < 30; i++) { Halt(); yield return null; }
    HudVisible(false);
    UnityEngine.Transform house = null;
    foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None)) if (t.name == "House" && t.parent != null && t.parent.name == "Kansas") house = t;
    var wind = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.WindController>();
    if (wind != null) wind.SetImmediate(0.05f);
    foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) r.enabled = false; // nobody in the yard: only the house flies
    var cam = TakeCamera(38f);

    var look0 = new UnityEngine.Vector3(0f, 1.3f, -3f);
    for (int i = 0; i < 60; i++) { Halt(); yield return null; }
    const int last = 308, cut = 300, turn = 180;
    float startZ = -55f, endZ = -19.5f;
    for (int f = 0; f <= last; f++)
    {
        float t = f / (float)cut;
        // Fast to slow: ease-out-quint, and still moving at the cut.
        float s = 1f - UnityEngine.Mathf.Pow(1f - UnityEngine.Mathf.Clamp01(t * 0.92f), 3f);
        var local = new UnityEngine.Vector3(UnityEngine.Mathf.Lerp(-4f, 0.3f, s), UnityEngine.Mathf.Lerp(1.3f, 1.6f, s), UnityEngine.Mathf.Lerp(startZ, endZ, s));
        var e = house.TransformPoint(local); var a = house.TransformPoint(look0);
        cam.transform.SetPositionAndRotation(e, UnityEngine.Quaternion.LookRotation(a - e, UnityEngine.Vector3.up));
        if (wind != null && f == turn) { wind.TurnWeather((cut - turn) / 60f); wind.RampTo(0.45f, (cut - turn) / 60f); }
        Halt();
        yield return end;
        if (Keep(f, every)) Grab("s1a" + suffix, f);
    }
    Finish("1a done; house " + house.position + " yaw " + house.eulerAngles.y);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
