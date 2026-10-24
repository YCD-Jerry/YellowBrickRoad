using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Project materials for the Blender environment models, and FBX import settings that remap
    /// the Blender material names onto them. Textures from SourceArt (Codex's tileables) get
    /// assigned to these materials later; the models never carry their own materials.
    /// </summary>
    public static class EnvironmentArt
    {
        public const string Folder = "Assets/_Project/Art/Environment/Ch0";
        public const string HousePath = Folder + "/SM_House.fbx";
        public const string FurniturePath = Folder + "/SM_Ch0_Furniture.fbx";
        const string k_MaterialDir = Folder + "/Materials";

        /// <summary>Same base colors as the Blender build scripts; real color, the gray look comes from post.</summary>
        static readonly Dictionary<string, Color> k_Colors = new()
        {
            { "M_WallPlanks", new Color(0.56f, 0.51f, 0.44f) },
            { "M_Trim", new Color(0.42f, 0.32f, 0.23f) },
            { "M_Roof", new Color(0.46f, 0.39f, 0.33f) },
            { "M_Floor", new Color(0.50f, 0.38f, 0.27f) },
            { "M_Door", new Color(0.47f, 0.35f, 0.24f) },
            { "M_Glass", new Color(0.62f, 0.68f, 0.72f) },
            { "M_Iron", new Color(0.30f, 0.22f, 0.18f) },
            { "M_Brass", new Color(0.62f, 0.48f, 0.24f) },
            { "M_WoodLight", new Color(0.62f, 0.45f, 0.29f) },
            { "M_WoodDark", new Color(0.42f, 0.31f, 0.22f) },
            { "M_PaintBlue", new Color(0.47f, 0.54f, 0.56f) },
            { "M_Tin", new Color(0.62f, 0.62f, 0.60f) },
            { "M_Enamel", new Color(0.86f, 0.85f, 0.80f) },
            { "M_Quilt", new Color(0.70f, 0.52f, 0.45f) },
            { "M_QuiltGray", new Color(0.48f, 0.48f, 0.50f) },
            { "M_Linen", new Color(0.86f, 0.82f, 0.74f) },
        };

        [MenuItem("YBR/Setup/4. Import Environment Models")]
        public static void Import()
        {
            ProjectSetup.EnsureFolder(k_MaterialDir);
            var materials = new Dictionary<string, Material>();
            foreach (var pair in k_Colors)
                materials[pair.Key] = GetOrCreateMaterial(pair.Key, pair.Value);
            AssetDatabase.SaveAssets();

            foreach (var path in new[] { HousePath, FurniturePath })
                Configure(path, materials);
            Debug.Log("[YBR] Environment models imported.");
        }

        static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{k_MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", name == "M_Glass" || name == "M_Enamel" || name == "M_Tin" ? 0.55f : 0.12f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Configure(string path, Dictionary<string, Material> materials)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            {
                Debug.LogWarning("[YBR] Missing model " + path);
                return;
            }
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var pair in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.SaveAndReimport();
        }
    }
}
