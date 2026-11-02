// What the Game view's last frame drew (stats_set.cs placed the camera). Appends to perf/stats.txt with the label in stats_label.txt.
var label = System.IO.File.ReadAllText("D:/GameDev/_eval/perf/stats_label.txt").Trim();
var line = $"{label,-14} {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,-18} batches {UnityEditor.UnityStats.batches} draws {UnityEditor.UnityStats.drawCalls} setpass {UnityEditor.UnityStats.setPassCalls} tris {UnityEditor.UnityStats.triangles} verts {UnityEditor.UnityStats.vertices} shadowCasters {UnityEditor.UnityStats.shadowCasters} frameMs {UnityEditor.UnityStats.frameTime * 1000f:0.0} renderMs {UnityEditor.UnityStats.renderTime * 1000f:0.0}";
System.IO.File.AppendAllText("D:/GameDev/_eval/perf/stats.txt", line + "\n");
return line;
