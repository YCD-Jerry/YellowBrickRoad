// Balloon phase 0 (docs/design/balloon_ride.md 4.1): open the World and all five tiles, World active. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
{
    var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
    if (s.isDirty && !s.path.StartsWith("Assets/_Project/Scenes/World/"))
        return "not opening: unsaved " + s.path;
}
var t0 = System.DateTime.Now;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
for (int n = 1; n <= 5; n++)
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch" + n + "_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.Physics.SyncTransforms();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/BalloonRide.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.Physics.SyncTransforms();
return "open " + UnityEngine.SceneManagement.SceneManager.sceneCount + " scenes, active " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " in " + (System.DateTime.Now - t0).TotalSeconds.ToString("F1") + " s";
