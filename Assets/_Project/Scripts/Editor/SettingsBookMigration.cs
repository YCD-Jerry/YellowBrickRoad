using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YBR.UI;

namespace YBR.EditorTools
{
    /// <summary>Updates settings alone, preserving the rest of each authored scene.</summary>
    public static class SettingsBookMigration
    {
        [MenuItem("YBR/Build/Refresh Settings Books")]
        public static void RefreshAll()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Exit Play mode before saving settings books.");
            var original = SceneManager.GetActiveScene();
            var loaded = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
            if (loaded.Any(s => s.isDirty))
                throw new System.InvalidOperationException("Save existing scene edits before refreshing settings books.");
            var importer = (TextureImporter)AssetImporter.GetAtPath(MenuUi.ArtFolder + "/UI_SettingsBook.png");
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            foreach (var path in new[] { MenuBuilder.ScenePath, "Assets/_Project/Scenes/Ch0_Prologue.unity", "Assets/_Project/Scenes/Ch1_FirstDay.unity" })
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                var panels = roots.SelectMany(r => r.GetComponentsInChildren<SettingsPanel>(true)).ToArray();
                foreach (var old in panels)
                {
                    var replacement = MenuUi.SettingsPage(old.transform.parent);
                    replacement.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
                    Undo.RegisterCreatedObjectUndo(replacement.gameObject, "Create settings book");
                    foreach (var owner in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
                    {
                        if (owner == null || owner == old)
                            continue;
                        var serialized = new SerializedObject(owner);
                        var field = serialized.GetIterator();
                        while (field.NextVisible(true))
                            if (field.propertyType == SerializedPropertyType.ObjectReference && field.objectReferenceValue == old)
                                field.objectReferenceValue = replacement;
                        serialized.ApplyModifiedProperties();
                    }
                    Undo.DestroyObjectImmediate(old.gameObject);
                }
                if (panels.Length > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                Debug.Log($"[YBR] Refreshed {panels.Length} settings book(s): {path}");
                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
            SceneManager.SetActiveScene(original);
            AssetDatabase.SaveAssets();
        }
    }
}
