// Hand the editor back (TEAM §6 rule 11): only the World open, clean. Not its tiles too (2026-10-31 evening):
// every scene open in the editor is backed up and woken again on Play, and each tile's meadow is seconds of
// work, so open tiles made Play wait about 45 s more; the WorldStreamer loads the tiles it needs itself.
// What an eval left unsaved in the World or its tiles is dropped (they are generated and committed); anyone
// else's unsaved scene stops it.
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
{
    var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
    if (s.isDirty && !s.path.StartsWith("Assets/_Project/Scenes/World/"))
        return "not switching: unsaved " + s.path;
}
const string k_Folder = "Assets/_Project/Scenes/World/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(k_Folder + "World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "World only, clean";
