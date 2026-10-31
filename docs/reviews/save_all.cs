// Save every open scene and asset before handing the editor back (TEAM §6 rule 11).
if (UnityEditor.EditorApplication.isPlaying) return "playing - left alone";
UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
UnityEditor.AssetDatabase.SaveAssets();
return "saved";
