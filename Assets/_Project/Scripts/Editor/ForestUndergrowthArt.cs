using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// The forest floor's own pieces (CC0 Quaternius; SourceArt/free_assets_forest_undergrowth, built by
    /// SourceArt/blender/build/forest_undergrowth.py): ferns, ground leaves, a broad plant, a shrub, fallen logs,
    /// a mossy stump, mushrooms and a mossy rock, in Art/Environment/Forest/Undergrowth as SM_UG_*.fbx. Their
    /// materials are all named UG_*; this makes one URP Lit material for each and remaps it.
    /// Colliders (decided by whoever places them): logs, stump, shrub and rock solid; ferns, plants, mushrooms not.
    /// </summary>
    public static class ForestUndergrowthArt
    {
        public const string Folder = "Assets/_Project/Art/Environment/Forest/Undergrowth";
        const string k_MaterialDir = Folder + "/Materials";
        const string k_Textures = Folder + "/Textures";

        public static readonly string[] Ferns = { "SM_UG_Fern", "SM_UG_GroundLeaves", "SM_UG_BroadPlant" };
        public static readonly string[] Logs = { "SM_UG_Log_Moss", "SM_UG_Log" };
        public const string Stump = "SM_UG_Stump_Moss";
        public const string Shrub = "SM_UG_Shrub";
        public static readonly string[] Mushrooms = { "SM_UG_Mushroom", "SM_UG_Mushroom_Shelf" };
        public const string Rock = "SM_UG_Rock_Moss";

        /// <summary>Material → (texture, alpha clipped, colour as seen, sRGB). The flat colours started from the pack's
        /// glTF values; the wood is browner than the pack's (it read pink under our light).</summary>
        static readonly Dictionary<string, (string texture, bool cutout, Color colour)> k_Materials = new()
        {
            { "UG_Leaves", (k_Textures + "/Leaves.png", true, Color.white) },
            { "UG_GroundLeaves", (k_Textures + "/Leaves_Green.png", true, Color.white) },      // the atlas's purple made green
            // The pack's white leaf mask, tinted as NatureArt's Oz bushes (its _C version is autumn red).
            { "UG_Leaves_TwistedTree", (k_Textures + "/Leaves_TwistedTree.png", true, new Color(0.36f, 0.58f, 0.27f)) },
            { "UG_Mushrooms", (k_Textures + "/Mushrooms.png", false, Color.white) },
            { "UG_Material", (null, false, new Color(0.30f, 0.21f, 0.13f)) },          // the shrub's twigs
            { "UG_Wood", (null, false, new Color(0.33f, 0.22f, 0.14f)) },
            { "UG_LightWood", (null, false, new Color(0.45f, 0.33f, 0.21f)) },
            { "UG_Green", (null, false, new Color(0.30f, 0.38f, 0.25f)) },             // moss
            { "UG_DarkGreen", (null, false, new Color(0.22f, 0.29f, 0.19f)) },
            { "UG_Mushroom_Top", (null, false, new Color(0.38f, 0.33f, 0.31f)) },
            { "UG_Mushroom_Bottom", (null, false, new Color(0.58f, 0.49f, 0.47f)) },
            { "UG_Rock", (null, false, new Color(0.48f, 0.49f, 0.53f)) },
        };

        public static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.fbx");

        [MenuItem("YBR/Setup/8. Import Forest Undergrowth")]
        public static void Import()
        {
            ProjectSetup.EnsureFolder(k_MaterialDir);
            foreach (var pair in k_Materials)
                if (pair.Value.texture != null && AssetImporter.GetAtPath(pair.Value.texture) is TextureImporter texture)
                {
                    texture.sRGBTexture = true;
                    texture.alphaIsTransparency = pair.Value.cutout;
                    texture.maxTextureSize = 1024;
                    texture.SaveAndReimport();
                }
            var materials = new Dictionary<string, Material>();
            foreach (var pair in k_Materials)
                materials[pair.Key] = GetOrCreate(pair.Key, pair.Value.texture, pair.Value.cutout, pair.Value.colour);
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder }))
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
            Debug.Log("[YBR] Forest undergrowth imported.");
        }

        static Material GetOrCreate(string name, string texturePath, bool cutout, Color colour)
        {
            string path = $"{k_MaterialDir}/M_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            var texture = texturePath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) : null;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.05f);
            // Leaves are single cards: draw both sides.
            material.SetFloat("_Cull", cutout ? 0f : 2f);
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
    }
}
