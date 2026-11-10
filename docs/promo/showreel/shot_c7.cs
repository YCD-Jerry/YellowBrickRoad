// Chapter 7's own scene: the Witch's maze, from the air. The walls rise out of the west yard's stones at the game's own speed
// (Ch7Maze.RiseSeconds, 5 s; Pose(k) is a pure function of k), while the camera drifts round and down a little.
var every = EVERY; var suffix = "SUFFIX";
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
float SS(float a, float b, float x) { float t = UnityEngine.Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    var asyncWas = UnityEditor.EditorSettings.asyncShaderCompilation; UnityEditor.EditorSettings.asyncShaderCompilation = false;
    for (int i = 0; i < 240; i++) { Halt(); yield return null; }
    HudVisible(false);
    var hud = UnityEngine.Object.FindAnyObjectByType<YBR.UI.Hud>(); if (hud != null) hud.SetFadeInstant(0f);
    var maze = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch7Maze>(UnityEngine.FindObjectsInactive.Include);
    maze.Pose(1f);
    var pieces = new UnityEditor.SerializedObject(maze).FindProperty("m_Pieces");
    var b = new UnityEngine.Bounds(maze.Dais.position, UnityEngine.Vector3.zero);
    for (int i = 0; i < pieces.arraySize; i++) { var t = pieces.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.Transform; foreach (var r in t.GetComponentsInChildren<UnityEngine.Renderer>()) b.Encapsulate(r.bounds); }
    maze.Pose(0f);
    var c = b.center; c.y = b.min.y;
    var dir = maze.Entrance.position - c; dir.y = 0f; dir.Normalize();
    float r0 = UnityEngine.Mathf.Max(b.size.x, b.size.z) * 0.62f + 6f;
    var p = plr.transform; Place(p, maze.Entrance.position + V(0f, 0.3f, 0f), Heading(-dir)); plr.InputEnabled = false;
    var cam = TakeCamera(50f);
    const int N = 340;
    UnityEngine.Vector3 Eye(float u)
    {
        float ang = UnityEngine.Mathf.Lerp(20f, 44f, u);
        var d = UnityEngine.Quaternion.Euler(0f, ang, 0f) * dir;
        float r = r0 * UnityEngine.Mathf.Lerp(1.12f, 0.98f, u);
        return c + d * r + V(0f, r * UnityEngine.Mathf.Lerp(0.78f, 0.62f, u), 0f);
    }
    for (int i = 0; i < 60; i++) { cam.transform.position = Eye(0f); cam.transform.LookAt(c + V(0f, 1f, 0f)); Halt(); yield return null; }
    for (int f = 0; f < N; f++)
    {
        float u = f / (float)(N - 1);
        cam.transform.position = Eye(u);
        cam.transform.rotation = UnityEngine.Quaternion.LookRotation(c + V(0f, 1f, 0f) - cam.transform.position, UnityEngine.Vector3.up);
        maze.Pose(UnityEngine.Mathf.Clamp01((f - 20) / (60f * YBR.Narrative.Ch7Maze.RiseSeconds)));
        Halt();
        yield return end; if (Keep(f, every)) Grab("c7_maze" + suffix, f);
    }
    UnityEditor.EditorSettings.asyncShaderCompilation = asyncWas;
    Finish("maze " + b.center.ToString("F1") + " size " + b.size.ToString("F1") + " pieces " + pieces.arraySize + " r0 " + r0.ToString("F1"));
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
