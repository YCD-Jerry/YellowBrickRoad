// Chapter 4's scene and tile opened as they are: every MeshFilter and MeshCollider whose mesh field points at something that no longer loads (broken), and those that are simply empty. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var result = "";
foreach (var path in new[] { "Assets/_Project/Scenes/Ch4_CowardlyLion.unity", "Assets/_Project/Scenes/World/Ch4_Tile.unity" })
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
    int filters = 0, broken = 0, empty = 0; string first = "";
    foreach (var root in scene.GetRootGameObjects())
        foreach (var part in root.GetComponentsInChildren<UnityEngine.Component>(true))
        {
            if (!(part is UnityEngine.MeshFilter) && !(part is UnityEngine.MeshCollider)) continue;
            filters++;
            var mesh = new UnityEditor.SerializedObject(part).FindProperty("m_Mesh");
            if (mesh.objectReferenceValue != null) continue;
            if (mesh.objectReferenceInstanceIDValue != 0) { broken++; if (first == "") first = " first " + part.name + " " + part.GetType().Name; }
            else empty++;
        }
    result += System.IO.Path.GetFileNameWithoutExtension(path) + ": " + filters + " mesh fields, broken " + broken + ", empty " + empty + first + " | ";
}
return result;
