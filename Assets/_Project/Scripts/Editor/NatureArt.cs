using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Prairie plants and stones from Quaternius' Stylized Nature MegaKit (CC0, the free Standard
    /// version, Art/ThirdParty/Quaternius_StylizedNature). The models keep their own UVs; their
    /// materials are remapped onto ours, whose textures are the pack's recoloured by Claude to the
    /// book's sun-burnt prairie (T_GrassKansas, T_LeavesKansas, T_BushKansas, T_Tumbleweed).
    /// </summary>
    public static class NatureArt
    {
        public const string Folder = "Assets/_Project/Art/ThirdParty/Quaternius_StylizedNature";
        const string k_MaterialDir = Folder + "/Materials";
        const string k_OurTextures = EnvironmentArt.Folder + "/Textures";
        const string k_PackTextures = Folder + "/Textures";

        public static readonly string[] Grasses = { "Grass_Common_Short", "Grass_Common_Tall", "Grass_Wispy_Short", "Grass_Wispy_Tall" };
        public static readonly string[] Weeds = { "Plant_1", "Plant_7", "Plant_7_Big", "Clover_1" };
        public static readonly string[] Stones = { "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3", "Pebble_Square_1", "Pebble_Square_2", "Pebble_Square_3" };
        public static readonly string[] Rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
        public const string Bush = "Bush_Common";

        /// <summary>Source material name in the pack → (texture path, alpha clipped).</summary>
        static readonly Dictionary<string, (string texture, bool cutout)> k_Materials = new()
        {
            { "Grass", (k_OurTextures + "/T_GrassKansas.png", false) },
            { "Leaves", (k_OurTextures + "/T_LeavesKansas.png", true) },
            { "Leaves_TwistedTree", (k_OurTextures + "/T_BushKansas.png", true) },
            { "Rocks", (k_PackTextures + "/Rocks_Desert_Diffuse.png", false) },
            { "PathRocks", (k_PackTextures + "/PathRocks_Diffuse.png", false) },
            { "Material", (null, false) },        // the bush's twigs
            // Only in Oz, so in the pack's own colours.
            { "Bark_NormalTree", (k_PackTextures + "/Bark_NormalTree.png", false) },
            { "Leaves_NormalTree", (k_PackTextures + "/Leaves_NormalTree_C.png", true) },     // the _C file is the coloured one; the plain one is a white mask
            { "Flowers", (k_PackTextures + "/Flowers.png", true) },
        };

        /// <summary>Oz's trees and flowers (Chapter 1 onwards; Kansas has none, per the book).</summary>
        public static readonly string[] Trees = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" };

        // ---- Quaternius Textured LowPoly Trees (CC0): many more trees for Oz ----

        public const string TreesFolder = "Assets/_Project/Art/ThirdParty/Quaternius_TexturedTrees";
        const string k_TreeTextures = TreesFolder + "/Textures";

        public static readonly string[] LeafyTrees =
            Enumerable.Range(1, 10).Select(i => "Tree_" + i).Concat(Enumerable.Range(1, 10).Select(i => "Birch_" + i)).ToArray();
        public static readonly string[] Pines = Enumerable.Range(1, 5).Select(i => "Pine_" + i).ToArray();

        /// <summary>The textured-trees pack's material names → (texture, alpha clipped).</summary>
        static readonly Dictionary<string, (string texture, bool cutout)> k_TreeMaterials = new()
        {
            { "Bark", (k_TreeTextures + "/Tree_Bark.jpg", false) },
            { "Tree_Leaves", (k_TreeTextures + "/Tree_Leaves.png", true) },
            { "Birch_Bark", (k_TreeTextures + "/Birch_Bark.png", false) },
            { "Birch_Leaves", (k_TreeTextures + "/Birch_Leaves_Green.png", true) },
            { "Pine_Leaves", (k_TreeTextures + "/Pine_Leaves.png", true) },
        };

        /// <summary>The pack's other leaf colours, for a cheerful mix of trees.</summary>
        public static readonly string[] LeafColours = { "Leaves_Orange", "Leaves_Pink", "Leaves_Light", "Birch_Leaves_Yellow" };

        public static GameObject TreeModel(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{TreesFolder}/Models/{name}.fbx");

        /// <summary>A leaf material in one of <see cref="LeafColours"/>.</summary>
        public static Material LeafColour(string texture) => GetOrCreate("M_TT_" + texture, $"{k_TreeTextures}/{texture}.png", true);
        public static readonly string[] Flowers = { "Flower_3_Group", "Flower_4_Group", "Flower_3_Single", "Flower_4_Single" };

        /// <summary>The Kansas recolours and the pack's own green versions they stand for in Oz.</summary>
        static readonly Dictionary<string, (string oz, string texture, bool cutout)> k_OzVersions = new()
        {
            { "M_NatureGrass", ("M_OzGrass", k_PackTextures + "/Grass.png", false) },
            { "M_NatureLeaves", ("M_OzLeaves", k_PackTextures + "/Leaves.png", true) },
            { "M_NatureLeaves_TwistedTree", ("M_OzBush", k_PackTextures + "/Leaves_TwistedTree.png", true) },
        };

        /// <summary>Tints for Oz versions whose pack texture is a white mask (the pack colours it in its own shader).</summary>
        static readonly Dictionary<string, Color> k_OzTints = new()
        {
            { "M_OzBush", new Color(0.36f, 0.58f, 0.27f) },
        };

        public static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Models/{name}.fbx");

        /// <summary>Repaints a placed model in Oz's green: the models import with Kansas's sun-burnt
        /// materials, so the grass, weeds and bushes swap them for the pack's own.</summary>
        public static void PaintForOz(GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = System.Array.ConvertAll(renderer.sharedMaterials, OzMaterial);
        }

        static Material OzMaterial(Material kansas)
        {
            if (kansas == null || !k_OzVersions.TryGetValue(kansas.name, out var oz))
                return kansas;
            var material = GetOrCreate(oz.oz, oz.texture, oz.cutout);
            if (k_OzTints.TryGetValue(oz.oz, out var tint))
                material.SetColor("_BaseColor", tint);
            return material;
        }

        /// <summary>The dry tumbleweed look, put on a bush model until a real tumbleweed model arrives.</summary>
        public static Material TumbleweedMaterial() => GetOrCreate("M_Tumbleweed", k_OurTextures + "/T_Tumbleweed.png", true);

        [MenuItem("YBR/Setup/7. Import Prairie Nature")]
        public static void Import()
        {
            ProjectSetup.EnsureFolder(k_MaterialDir);
            foreach (var texture in new[] { "T_GrassKansas", "T_LeavesKansas", "T_BushKansas", "T_Tumbleweed" })
                ConfigureTexture($"{k_OurTextures}/{texture}.png", clamp: texture == "T_GrassKansas");
            foreach (var texture in new[] { "Rocks_Desert_Diffuse", "PathRocks_Diffuse", "Bark_NormalTree", "Leaves_NormalTree_C", "Flowers", "Leaves", "Leaves_TwistedTree" })
                ConfigureTexture($"{k_PackTextures}/{texture}.png", clamp: false);
            ConfigureTexture($"{k_PackTextures}/Grass.png", clamp: true);

            var materials = new Dictionary<string, Material>();
            foreach (var pair in k_Materials)
                materials[pair.Key] = GetOrCreate("M_Nature" + pair.Key, pair.Value.texture, pair.Value.cutout);
            TumbleweedMaterial();
            AssetDatabase.SaveAssets();

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder + "/Models" }))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var pair in materials)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                importer.SaveAndReimport();
            }
            // The textured-trees pack, with its own materials.
            foreach (var texture in new[] { "Tree_Leaves", "Birch_Bark", "Birch_Leaves_Green", "Birch_Leaves_Yellow", "Pine_Leaves", "Leaves_Orange", "Leaves_Pink", "Leaves_Light" })
                ConfigureTexture($"{k_TreeTextures}/{texture}.png", clamp: false);
            ConfigureTexture($"{k_TreeTextures}/Tree_Bark.jpg", clamp: false);
            var treeMaterials = new Dictionary<string, Material>();
            foreach (var pair in k_TreeMaterials)
                treeMaterials[pair.Key] = GetOrCreate("M_TT_" + pair.Key, pair.Value.texture, pair.Value.cutout);
            foreach (var colour in LeafColours)
                LeafColour(colour);
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { TreesFolder + "/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                // Rocks carry MeshColliders and the NavMesh is baked at runtime (NavMeshRuntimeBaker), which in a
                // player only sees readable meshes; unreadable rocks were silently left out of the web build's NavMesh.
                importer.isReadable = System.Array.IndexOf(Rocks, System.IO.Path.GetFileNameWithoutExtension(path)) >= 0;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var pair in treeMaterials)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                importer.SaveAndReimport();
            }
            Debug.Log("[YBR] Prairie nature imported.");
        }

        static Material GetOrCreate(string name, string texturePath, bool cutout)
        {
            string path = $"{k_MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            if (cutout && texturePath != null)
                KeepCoverage(texturePath);
            var texture = texturePath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) : null;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", texture != null ? Color.white : new Color(0.36f, 0.29f, 0.22f));
            material.SetFloat("_Smoothness", 0.05f);
            // Blades and leaves are single cards: draw both sides.
            material.SetFloat("_Cull", cutout || name.EndsWith("Grass") ? 0f : 2f);
            material.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            material.SetFloat("_Cutoff", 0.5f);
            if (cutout)
                material.EnableKeyword("_ALPHATEST_ON");
            else
                material.DisableKeyword("_ALPHATEST_ON");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// An alpha-cut leaf texture keeps as many pixels over the 0.5 cut-off in its small mips as at full size, so
        /// far crowns do not break into speckles that shimmer as the player moves (the user, 2026-10-30: "the far
        /// trees' leaves keep flickering"). Used by every leaf and billboard texture, ours and the forest's.
        /// </summary>
        public static void KeepCoverage(string texturePath)
        {
            if (AssetImporter.GetAtPath(texturePath) is not TextureImporter importer || importer.mipMapsPreserveCoverage)
                return;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.5f;
            importer.SaveAndReimport();
        }

        static void ConfigureTexture(string path, bool clamp)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                Debug.LogWarning("[YBR] Missing texture " + path);
                return;
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}
