// The real title page: frames from the moment it is up.
var every = EVERY; var suffix = "SUFFIX";
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int f = 0; f < 60 * 9; f++) { Keys(); yield return end; if (Keep(f, every)) Grab("menu" + suffix, f); }
    Finish("menu done");
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
