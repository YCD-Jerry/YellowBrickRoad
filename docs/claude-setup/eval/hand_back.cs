// Hand the editor back (TEAM §6 rule 11, 2026-10-31): the World and tiles 1-4 open, all clean, so the user
// can press Play without waiting. What an eval left unsaved in the World or its tiles is dropped (they are
// generated and committed); anyone else's unsaved scene stops it.
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
{
    var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
    if (s.isDirty && !s.path.StartsWith("Assets/_Project/Scenes/World/"))
        return "not switching: unsaved " + s.path;
}
const string k_Folder = "Assets/_Project/Scenes/World/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(k_Folder + "World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
for (int n = 1; n <= 4; n++)
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(k_Folder + "Ch" + n + "_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(UnityEngine.SceneManagement.SceneManager.GetSceneByPath(k_Folder + "World.unity"));
return "World + tiles 1-4 open, clean";
