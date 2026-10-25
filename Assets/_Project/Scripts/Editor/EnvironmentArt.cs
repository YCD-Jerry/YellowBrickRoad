using System.Collections.Generic;
using System.Linq;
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
        public const string YardPath = Folder + "/SM_Ch0_Yard.fbx";
        const string k_MaterialDir = Folder + "/Materials";
        const string k_TextureDir = Folder + "/Textures";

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
            { "M_BarnRed", new Color(0.55f, 0.27f, 0.22f) },
            { "M_WoodWeathered", new Color(0.50f, 0.43f, 0.34f) },
            { "M_Hay", new Color(0.72f, 0.60f, 0.38f) },
            { "M_PumpGreen", new Color(0.36f, 0.45f, 0.36f) },
        };

        /// <summary>
        /// Tileable textures and how many metres one tile covers (the models' UVs are 1 unit per metre).
        /// `whiten` pulls the material's base color toward white: 1 shows the texture's own colors, lower
        /// keeps more of the base color (dark wood is the light wood texture tinted darker).
        /// T_WallPlanks and T_Floor are Codex's ART-070/071 with seams fixed by Claude; the furniture
        /// textures come from SourceArt/textures/gen_furniture_textures.py.
        /// </summary>
        static readonly Dictionary<string, (string texture, float metres, float whiten)> k_Textures = new()
        {
            { "M_WallPlanks", ("T_WallPlanks", 2f, 0.75f) },
            { "M_Floor", ("T_Floor", 1.6f, 0.75f) },
            { "M_Roof", ("T_RoofShingles", 1.5f, 0.8f) },
            { "M_WoodLight", ("T_WoodGrain", 0.7f, 1f) },
            { "M_WoodDark", ("T_WoodGrain", 0.7f, 0.35f) },
            { "M_WoodWeathered", ("T_WoodGrain", 0.9f, 0.55f) },
            { "M_Door", ("T_WoodGrain", 0.9f, 0.6f) },
            { "M_Trim", ("T_WoodGrain", 0.9f, 0.5f) },
            { "M_PaintBlue", ("T_PaintedWood", 0.7f, 1f) },
            { "M_Quilt", ("T_Quilt", 0.8f, 1f) },
            { "M_QuiltGray", ("T_QuiltGray", 0.6f, 1f) },
            { "M_Iron", ("T_Rust", 0.5f, 1f) },
        };

        [MenuItem("YBR/Setup/4. Import Environment Models")]
        public static void Import()
        {
            ProjectSetup.EnsureFolder(k_MaterialDir);
            foreach (var texture in new HashSet<string>(k_Textures.Values.Select(v => v.texture)))
                ConfigureTexture($"{k_TextureDir}/{texture}.png");
            var materials = new Dictionary<string, Material>();
            foreach (var pair in k_Colors)
                materials[pair.Key] = GetOrCreateMaterial(pair.Key, pair.Value);
            AssetDatabase.SaveAssets();

            foreach (var path in new[] { HousePath, FurniturePath, YardPath })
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
            Texture2D texture = null;
            float metres = 1f, whiten = 0f;
            if (k_Textures.TryGetValue(name, out var entry))
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_TextureDir}/{entry.texture}.png");
                metres = entry.metres;
                whiten = entry.whiten;
                if (texture == null)
                    Debug.LogWarning($"[YBR] Missing texture {entry.texture} for {name}; using flat color.");
            }
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one / metres);
            material.SetColor("_BaseColor", texture != null ? Color.Lerp(color, Color.white, whiten) : color);
            material.SetFloat("_Smoothness", name == "M_Glass" || name == "M_Enamel" || name == "M_Tin" ? 0.55f : 0.12f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void ConfigureTexture(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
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
