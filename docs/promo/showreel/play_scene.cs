// Enter Play in SCENE, held on its first frame. No asset is touched.
if (UnityEditor.EditorApplication.isPlaying) return "already playing";
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
    if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) return "dirty " + UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).path;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("SCENEPATH");
UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Showreel 1080p");
UnityEngine.Application.runInBackground = true;
void Hold(UnityEditor.PlayModeStateChange st) { if (st == UnityEditor.PlayModeStateChange.EnteredPlayMode) { UnityEditor.EditorApplication.isPaused = true; UnityEditor.EditorApplication.playModeStateChanged -= Hold; } }
UnityEditor.EditorApplication.playModeStateChanged += Hold;
UnityEditor.EditorApplication.EnterPlaymode();
return "entering play";
