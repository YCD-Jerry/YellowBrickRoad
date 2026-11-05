using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 7's props (SourceArt/blender/build/ch7/ch7_props.py): their materials and how their FBX import. Kept apart from Ch7Builder, which places them.
    /// Every texture follows the mesh's UVs (in metres, from box_uv in ch7_props.py), never the world's tile, which would swim on what moves.
    /// </summary>
    public static class Ch7PropArt
    {
        public const string Dir = "Assets/_Project/Art/Environment/Ch7";
        const string k_MaterialDir = Dir + "/Materials";
        const string k_Wood = "Assets/_Project/Art/Environment/Ch0/Textures/T_WoodGrain.png";
        const string k_Cloth = "Assets/_Project/Art/Environment/Ch6/City/T_EC_Cloth_BaseColor.png";
        const string k_Veins = "Assets/_Project/Art/Environment/Ch6/City/T_EC_Veins_BaseColor.png";

        // Slot, colour (the look-dev's, linear; with a texture, what multiplies it), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Slots =
        {
            ("C7_Gold", new Color(1f, 0.68f, 0.26f), 0.75f, 0.7f, null, 1f),
            ("C7_GoldAged", new Color(0.62f, 0.38f, 0.1f), 0.7f, 0.55f, null, 1f),
            ("C7_Silver", new Color(0.93f, 0.93f, 0.95f), 0.8f, 0.8f, null, 1f),
            ("C7_Iron", new Color(0.075f, 0.072f, 0.075f), 0.75f, 0.48f, null, 1f),
            ("C7_Steel", new Color(0.6f, 0.6f, 0.62f), 0.8f, 0.68f, null, 1f),
            ("C7_Brass", new Color(0.78f, 0.55f, 0.2f), 0.75f, 0.62f, null, 1f),
            ("C7_Oak", new Color(0.7f, 0.68f, 0.68f), 0f, 0.3f, k_Wood, 0.9f),
            ("C7_Ash", Color.white, 0f, 0.34f, k_Wood, 0.7f),
            ("C7_Ebony", new Color(0.025f, 0.02f, 0.018f), 0f, 0.78f, null, 1f),
            ("C7_Cloth", new Color(0.035f, 0.035f, 0.04f), 0f, 0.2f, k_Cloth, 0.12f),
            ("C7_Stone", new Color(0.3f, 0.28f, 0.24f), 0f, 0.12f, k_Veins, 1.4f),
            ("C7_Slate", new Color(0.08f, 0.09f, 0.1f), 0f, 0.3f, k_Veins, 0.8f),
            ("C7_Rope", new Color(0.44f, 0.34f, 0.19f), 0f, 0.08f, null, 1f),
            ("C7_Straw", new Color(0.72f, 0.57f, 0.24f), 0f, 0.14f, null, 1f),
            ("C7_Leather", new Color(0.15f, 0.08f, 0.04f), 0f, 0.42f, null, 1f),
            ("C7_Silk", new Color(0.3f, 0.02f, 0.04f), 0f, 0.5f, null, 1f),
            ("C7_Rag", new Color(0.74f, 0.58f, 0.12f), 0f, 0.1f, k_Cloth, 0.12f),
            ("C7_Fur", new Color(0.86f, 0.82f, 0.72f), 0f, 0.08f, null, 1f),
            ("C7_Dark", new Color(0.008f, 0.008f, 0.008f), 0f, 0.1f, null, 1f),
            ("C7_Diamond", new Color(0.95f, 0.97f, 1f), 0.7f, 0.96f, null, 1f),
            ("C7_Ruby", new Color(0.62f, 0.015f, 0.05f), 0.35f, 0.94f, null, 1f),
            ("C7_Emerald", new Color(0.02f, 0.45f, 0.17f), 0.35f, 0.94f, null, 1f),
        };

        [MenuItem("YBR/Setup/Chapter 7 Props")]
        public static void Import()
        {
            if (!AssetDatabase.IsValidFolder(k_MaterialDir))
                AssetDatabase.CreateFolder(Dir, "Materials");
            var materials = new Dictionary<string, Material>();
            foreach (var entry in k_Slots)
                materials[entry.slot] = GetOrCreate(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            AssetDatabase.SaveAssets();

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                    continue;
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
            Debug.Log("[YBR] Chapter 7 props imported.");
        }

        static Material GetOrCreate(string slot, Color color, float metal, float smooth, string map, float metres)
        {
            string path = $"{k_MaterialDir}/{slot}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("YBR/OzCityStone");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", map == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            material.SetTextureScale("_BaseMap", Vector2.one / metres);
            material.SetColor("_BaseColor", color.gamma);
            material.SetFloat("_TileSize", 0f);
            material.SetFloat("_Smoothness", smooth);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Fade", 0f);
            material.SetFloat("_Pale", 0f);
            material.SetFloat("_Breakup", 0f);
            material.SetColor("_Emission", Color.black);
            material.SetColor("_Glow", Color.black);
            material.SetFloat("_Ao", 1f);
            // Not the Emerald City's green light: only a little of its own, so nothing falls to black.
            material.SetColor("_Lift", new Color(0.05f, 0.05f, 0.05f, 0f));
            material.SetFloat("_FogAmount", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
