// Puts the open scene's main camera at a view (not saved) and lets the Game view draw it, so the next eval can read UnityStats for that view.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = System.IO.File.ReadAllText("D:/GameDev/_eval/perf/stats_view.txt").Trim().Split(' ');
float x = float.Parse(a[0]), z = float.Parse(a[1]), yaw = float.Parse(a[2]);
var cam = UnityEngine.Camera.main; if (cam == null) foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Camera>(UnityEngine.FindObjectsSortMode.None)) { if (cam == null || c.depth > cam.depth) cam = c; }
if (cam == null) return "no camera";
float y = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 300f, z), UnityEngine.Vector3.down, out var hit, 600f, ~(1 << 2)) ? hit.point.y : 0f;
cam.transform.SetPositionAndRotation(new UnityEngine.Vector3(x, y + 1.5f, z), UnityEngine.Quaternion.Euler(-4f, yaw, 0f));
UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll(System.Type.GetType("UnityEditor.GameView,UnityEditor"))) ((UnityEditor.EditorWindow)w).Repaint();
return "camera " + cam.name + " at " + cam.transform.position;
