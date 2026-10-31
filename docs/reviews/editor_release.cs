// TEAM §6 rule 11 (2026-10-31): after using the editor, save what is open and leave only MainMenu.unity open,
// so the next start does not load the big chapter scenes (or offer to restore scene backups).
if (UnityEditor.EditorApplication.isPlaying) return "playing - left alone";
UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
UnityEditor.AssetDatabase.SaveAssets();
var menu = "Assets/_Project/Scenes/MainMenu.unity";
if (!System.IO.File.Exists(menu)) return "no " + menu;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(menu, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "saved; only MainMenu open";
