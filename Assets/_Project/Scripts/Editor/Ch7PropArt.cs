using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 7's props (SourceArt/blender/build/ch7/ch7_props.py): their materials and how their FBX import. Kept apart from Ch7Builder, which places them.
    /// Every texture follows the mesh's UVs (in metres, from box_uv in ch7_props.py), never the world's tile, which would swim on what moves.
    /// Waste/ is the rock country (ch7_waste.py), Tree/ the one tall tree (ch7_tree.py), Wrecks/ the Scarecrow's empty clothes and the Tin Woodman thrown down (ch7_wrecks.py, on the characters' own materials).
    /// Castle/ is the Witch's yellow castle, its yard and kitchen and the kitchen's things (ch7_castle.py, ch7_kitchen.py): its masonry is the one exception to the UVs,
    /// the sandstone tiling by the world's metres with its normals, since none of it ever moves.
    /// </summary>
    public static class Ch7PropArt
    {
        public const string Dir = "Assets/_Project/Art/Environment/Ch7";
        const string k_MaterialDir = Dir + "/Materials";
        const string k_Wood = "Assets/_Project/Art/Environment/Ch0/Textures/T_WoodGrain.png";
        const string k_Cloth = "Assets/_Project/Art/Environment/Ch6/City/T_EC_Cloth_BaseColor.png";
        const string k_Veins = "Assets/_Project/Art/Environment/Ch6/City/T_EC_Veins_BaseColor.png";
        const string k_WasteDir = Dir + "/Waste";
        const string k_TreeDir = Dir + "/Tree";
        const string k_FigureMaterials = "Assets/_Project/Art/Graybox/Materials";
        const string k_CastleDir = Dir + "/Castle";
        // Poly Haven's Sandstone Cracks (CC0), made grey (mean 0.75 linear) so the slots' colours tint it.
        const string k_Sandstone = k_CastleDir + "/T_C7_Sandstone.png";
        const string k_SandstoneNormal = k_CastleDir + "/T_C7_Sandstone_Normal.png";
        // Their pictures are already graded to the Winkies' pale ochre (ch7_waste.py); this is only for tuning them to the land.
        static readonly Color k_RockTint = Color.white;

        // Slot, colour (the look-dev's, linear; with a texture, what multiplies it), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Slots =
        {
            ("C7_Verdigris", new Color(0.06f, 0.24f, 0.18f), 0.3f, 0.35f, null, 1f),     // the Witch's first dais (N-213); its v2 has no verdigris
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
            ("C7_Straw", new Color(1f, 0.72f, 0.26f), 0f, 0.14f, null, 1f),
            ("C7_StrawDark", new Color(0.56f, 0.4f, 0.14f), 0f, 0.1f, null, 1f),
            ("C7_Leather", new Color(0.15f, 0.08f, 0.04f), 0f, 0.42f, null, 1f),
            ("C7_Silk", new Color(0.3f, 0.02f, 0.04f), 0f, 0.5f, null, 1f),
            ("C7_Rag", new Color(0.74f, 0.58f, 0.12f), 0f, 0.1f, k_Cloth, 0.12f),
            ("C7_Fur", new Color(0.86f, 0.82f, 0.72f), 0f, 0.08f, null, 1f),
            ("C7_Dark", new Color(0.008f, 0.008f, 0.008f), 0f, 0.1f, null, 1f),
            ("C7_Diamond", new Color(0.95f, 0.97f, 1f), 0.7f, 0.96f, null, 1f),
            ("C7_Ruby", new Color(0.62f, 0.015f, 0.05f), 0.35f, 0.94f, null, 1f),
            ("C7_Emerald", new Color(0.02f, 0.45f, 0.17f), 0.35f, 0.94f, null, 1f),
            // The castle and its kitchen. With a picture the colour is the look-dev's over the picture's mean (the wood's is 0.38, 0.23, 0.11; the cloth's 0.8), so the two agree on average.
            ("C7_Shadow", new Color(0.05f, 0.04f, 0.03f), 0f, 0.05f, null, 1f),
            ("C7_Tile", new Color(0.95f, 0.72f, 0.12f), 0f, 0.62f, null, 1f),
            ("C7_TileGold", new Color(1f, 0.76f, 0.3f), 0.8f, 0.7f, null, 1f),
            ("C7_GateWood", new Color(0.95f, 0.96f, 1f), 0f, 0.28f, k_Wood, 0.9f),
            ("C7_GateIron", new Color(0.07f, 0.07f, 0.075f), 0.7f, 0.42f, null, 1f),
            ("C7_Banner", new Color(1.19f, 0.93f, 0.15f), 0f, 0.22f, k_Cloth, 0.12f),
            ("C7_Bark", new Color(0.63f, 0.75f, 0.99f), 0f, 0.1f, k_Wood, 0.6f),
            ("C7_LogEnd", new Color(0.66f, 0.5f, 0.32f), 0f, 0.12f, null, 1f),
            ("C7_Roof", new Color(0.92f, 0.68f, 0.12f), 0.15f, 0.5f, null, 1f),
            ("C7_Beam", new Color(0.58f, 0.61f, 0.72f), 0f, 0.22f, k_Wood, 1.2f),
            ("C7_Board", new Color(0.84f, 0.92f, 1f), 0f, 0.25f, k_Wood, 0.9f),
            ("C7_Soot", new Color(0.09f, 0.08f, 0.07f), 0f, 0.08f, null, 1f),
            ("C7_StoveIron", new Color(0.08f, 0.08f, 0.085f), 0.65f, 0.38f, null, 1f),
            ("C7_Copper", new Color(0.75f, 0.38f, 0.18f), 0.85f, 0.55f, null, 1f),
            ("C7_Grime", new Color(0.1f, 0.085f, 0.07f), 0f, 0.15f, null, 1f),
            ("C7_Ashes", new Color(0.36f, 0.34f, 0.32f), 0f, 0.05f, null, 1f),
            ("C7_OldStraw", new Color(0.72f, 0.58f, 0.3f), 0f, 0.1f, null, 1f),
            ("C7_Linen", new Color(1.02f, 0.95f, 0.78f), 0f, 0.18f, k_Cloth, 0.12f),
            ("C7_Blanket", new Color(0.41f, 0.39f, 0.36f), 0f, 0.12f, k_Cloth, 0.12f),
            ("C7_Clay", new Color(0.6f, 0.36f, 0.2f), 0f, 0.3f, null, 1f),
            ("C7_Bread", new Color(0.68f, 0.44f, 0.2f), 0f, 0.2f, null, 1f),
            ("C7_Water", new Color(0.12f, 0.2f, 0.22f), 0f, 0.92f, null, 1f),
            ("C7_Broom", new Color(0.62f, 0.5f, 0.26f), 0f, 0.12f, null, 1f),
            ("C7_Inside", new Color(0.04f, 0.035f, 0.03f), 0f, 0.05f, null, 1f),
        };

        // The castle's masonry, the yard's flags and the kitchen's floor: the look-dev's colour over the sandstone's mean.
        static readonly (string slot, Color color, float smooth)[] k_Masonry =
        {
            ("C7_Stone_A", new Color(1.04f, 0.8f, 0.35f), 0.16f),
            ("C7_Stone_B", new Color(1.15f, 0.92f, 0.43f), 0.16f),
            ("C7_Stone_C", new Color(0.93f, 0.71f, 0.29f), 0.16f),
            ("C7_Mortar", new Color(0.73f, 0.6f, 0.37f), 0.08f),
            ("C7_Flag_A", new Color(0.73f, 0.6f, 0.4f), 0.2f),
            ("C7_Flag_B", new Color(0.63f, 0.52f, 0.36f), 0.2f),
            ("C7_Flag_C", new Color(0.83f, 0.67f, 0.4f), 0.2f),
            ("C7_Dust", new Color(0.67f, 0.56f, 0.37f), 0.06f),
            ("C7_Floor_A", new Color(0.48f, 0.41f, 0.33f), 0.24f),
            ("C7_Floor_B", new Color(0.4f, 0.35f, 0.28f), 0.24f),
            ("C7_DaisTop", new Color(0.8f, 0.58f, 0.27f), 0.45f),     // the Witch's dais v2 (建模): its middle stone, darker and worn smooth
        };

        [MenuItem("YBR/Setup/Chapter 7 Props")]
        public static void Import()
        {
            if (!AssetDatabase.IsValidFolder(k_MaterialDir))
                AssetDatabase.CreateFolder(Dir, "Materials");
            var materials = new Dictionary<string, Material>();
            foreach (var entry in k_Slots)
                materials[entry.slot] = GetOrCreate(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            foreach (var entry in k_Masonry)
                materials[entry.slot] = Masonry(entry.slot, entry.color, entry.smooth);
            materials["C7_Ember"] = Ember();
            foreach (string tag in new[] { "A", "B", "C", "D", "E", "Stones" })
                materials["M_Waste_" + tag] = Scan("M_Waste_" + tag, $"{k_WasteDir}/T_Waste_{tag}_BaseColor.jpg", $"{k_WasteDir}/T_Waste_{tag}_Normal.png");
            materials["M_Waste_Sharp"] = SharpRock();
            materials["M_TallTree_Bark"] = TreeMaterial("M_TallTree_Bark", $"{k_TreeDir}/T_TallTree_Bark_BaseColor.jpg", $"{k_TreeDir}/T_TallTree_Bark_Normal.jpg", new Color(0.86f, 0.8f, 0.7f), 0.08f);
            materials["M_TallTree_Cut"] = TreeMaterial("M_TallTree_Cut", k_Wood, null, new Color(1f, 0.82f, 0.56f), 0.1f);
            materials["M_TallTree_Leaf"] = TreeLeaves();
            // The wrecks are the characters' own meshes and pictures: the characters' own materials (Ch1Builder.FigureMaterial), by the Tripo slot names they came with.
            materials["tripo_mat_2efba37c"] = AssetDatabase.LoadAssetAtPath<Material>($"{k_FigureMaterials}/M_Scarecrow.mat");
            materials["tripo_mat_3a34a5fd"] = AssetDatabase.LoadAssetAtPath<Material>($"{k_FigureMaterials}/M_TinWoodman.mat");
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

        static Material Lit(string slot, Shader shader)
        {
            string path = $"{k_MaterialDir}/{slot}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.enableInstancing = true;
            return material;
        }

        static Texture2D Normal(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A scanned boulder on its own picture and normals: they are the same scan, so they follow its UVs.</summary>
        static Material Scan(string slot, string map, string normal)
        {
            var material = Lit(slot, Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            material.SetColor("_BaseColor", k_RockTint);
            material.SetTexture("_BumpMap", Normal(normal));
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The blades of rock: they have no scan of their own, and they never move, so the cliff's picture tiles over them by the world's metres, and their baked shade takes the rest.</summary>
        static Material SharpRock()
        {
            var material = Lit("M_Waste_Sharp", Shader.Find("YBR/OzCityStone"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_WasteDir}/T_Waste_Sharp_BaseColor.jpg"));
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetColor("_BaseColor", k_RockTint);
            material.SetFloat("_TileSize", 2.2f);
            material.SetTexture("_BumpMap", Normal($"{k_WasteDir}/T_Waste_Sharp_Normal.jpg"));
            material.SetFloat("_BumpScale", 1.2f);
            material.SetFloat("_Smoothness", 0.14f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Fade", 0.5f);
            material.SetFloat("_Pale", 0f);
            material.SetFloat("_Breakup", 0f);
            material.SetColor("_Emission", Color.black);
            material.SetColor("_Glow", Color.black);
            material.SetFloat("_Ao", 1f);
            material.SetColor("_Lift", new Color(0.05f, 0.05f, 0.05f, 0f));
            material.SetFloat("_FogAmount", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The tree's wood moves with its leaves in the same wind (OzWind.hlsl), or the leaves would come away from it.</summary>
        static Material TreeMaterial(string slot, string map, string normal, Color tint, float smooth)
        {
            var material = Lit(slot, Shader.Find("YBR/OzFoliage"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            material.SetColor("_BaseColor", tint);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", Normal(normal));
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            material.SetFloat("_Smoothness", smooth);
            material.SetFloat("_Metallic", 0f);
            material.EnableKeyword("_WIND_TREE");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material TreeLeaves()
        {
            string map = $"{k_TreeDir}/T_TallTree_Leaf.png";
            // Smaller mips keep as many leaf pixels over the cut-off as the full picture has, or a far crown thins into speckles (ForestPlanting does the same).
            if (AssetImporter.GetAtPath(map) is TextureImporter importer && (!importer.alphaIsTransparency || !importer.mipMapsPreserveCoverage))
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.5f;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var material = TreeMaterial("M_TallTree_Leaf", map, null, Color.white, 0.12f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Masonry(string slot, Color color, float smooth)
        {
            var material = GetOrCreate(slot, color, 0f, smooth, k_Sandstone, 1f);
            material.SetFloat("_TileSize", 1.6f);
            material.SetTexture("_BumpMap", Normal(k_SandstoneNormal));
            material.SetFloat("_BumpScale", 0.6f);
            material.SetFloat("_Breakup", 0.2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The coals in the kitchen's fire: they give their own light (the fire's lamp is Ch7Builder's).</summary>
        static Material Ember()
        {
            var material = GetOrCreate("C7_Ember", new Color(1f, 0.35f, 0.06f), 0f, 0.3f, null, 1f);
            material.SetColor("_Emission", new Color(2.2f, 0.75f, 0.12f));
            EditorUtility.SetDirty(material);
            return material;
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
