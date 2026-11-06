using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 8's models (SourceArt/blender/build/ch8): their materials and how their FBX import. Kept apart from Ch8Builder, which places them.
    /// The balloon's Bag keeps its blend shapes (BalloonFill moves them). Kansas (ch8_kansas.py) is painted and weathered wood on OzCityStone,
    /// which takes the occlusion baked into the vertices; K8_GlassLit is the windows at night, for WindowGlass to swap to. Glinda's castle
    /// (ch8_glinda.py) is red and cream stone on Chapter 7's sandstone picture, red marble floors, rubies and gold, also on OzCityStone.
    /// Oz's tricks (ch8_tricks.py: the ball of fire, the lady, the Head's cart, the beast) are T8_ colours on OzCityStone, the wood weathered;
    /// his gifts (ch8_gifts.py: the pins, the square of tin, the green bottle, the gold dish) GF8_ ones. The sewing table (ch8_sewing.py) is
    /// Chapter 6's wood and brass (the City_EC_ materials, as on Oz's chair), its silk the balloon's, its little things S8_ colours. The farm
    /// and the fire (ch8_farm.py: the cabbages, the watering can, the milking stool and pail, the woodpile, the bonfire) are F8_ colours with
    /// Kansas's tin and fence wood; the split wood and its bark weathered, the flames and embers glowing.
    /// </summary>
    public static class Ch8PropArt
    {
        public const string Dir = "Assets/_Project/Art/Environment/Ch8";
        public const string GlassLit = k_MaterialDir + "/K8_GlassLit.mat";
        const string k_MaterialDir = Dir + "/Materials";
        const string k_Paint = Dir + "/T_K8_PaintGrain.png";
        const string k_Weathered = Dir + "/T_K8_Weathered.png";
        const string k_Damask = Dir + "/T_K8_Damask.png";
        const string k_Marble = Dir + "/T_G8_Marble.png";
        // Chapter 7's sandstone (Poly Haven, CC0; grey, mean 0.75), under Glinda's red and cream stone too.
        const string k_Sandstone = "Assets/_Project/Art/Environment/Ch7/Castle/T_C7_Sandstone.png";
        const string k_SandstoneNormal = "Assets/_Project/Art/Environment/Ch7/Castle/T_C7_Sandstone_Normal.png";

        // The balloon (ART-295): slot, colour (linear; with a texture, what multiplies it), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Slots =
        {
            ("M_Silk_Light", new Color(0.3f, 0.5f, 0.07f), 0f, 0.55f, k_Damask, 1.3f),
            ("M_Silk_Dark", new Color(0.016f, 0.1f, 0.024f), 0f, 0.55f, k_Damask, 1.3f),
            ("M_Silk_Emerald", new Color(0.012f, 0.24f, 0.07f), 0f, 0.55f, k_Damask, 1.3f),
            ("M_Rope", new Color(0.56f, 0.36f, 0.12f), 0f, 0.15f, null, 1f),
            ("M_BalloonGold", new Color(0.75f, 0.45f, 0.1f), 1f, 0.7f, null, 1f),
            ("M_Wicker", new Color(0.5f, 0.29f, 0.09f), 0f, 0.2f, null, 1f),
            ("M_BasketBand", new Color(0.014f, 0.12f, 0.035f), 0f, 0.35f, null, 1f),
            ("M_Emerald", new Color(0.02f, 0.5f, 0.16f), 0.3f, 0.92f, null, 1f),
            ("M_BrazierIron", new Color(0.05f, 0.048f, 0.045f), 0.6f, 0.35f, null, 1f),
            ("M_Coal", new Color(0.03f, 0.025f, 0.02f), 0f, 0.1f, null, 1f),
        };

        // Kansas: slot, colour (linear; the grey maps average 0.93 and 0.82, so the colour is the look-dev's over that), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Kansas =
        {
            ("K8_Clapboard", new Color(0.84f, 0.75f, 0.57f), 0f, 0.2f, k_Paint, 1f),
            ("K8_Trim", new Color(0.323f, 0.124f, 0.034f), 0f, 0.22f, k_Paint, 1f),
            ("K8_Shingle", new Color(0.244f, 0.171f, 0.116f), 0f, 0.1f, k_Weathered, 0.8f),
            ("K8_Stone", new Color(0.3f, 0.26f, 0.2f), 0f, 0.1f, null, 1f),
            ("K8_Door", new Color(0.28f, 0.065f, 0.03f), 0f, 0.3f, k_Paint, 1f),
            ("K8_Glass", new Color(0.05f, 0.06f, 0.07f), 0f, 0.92f, null, 1f),
            ("K8_Inside", new Color(0.05f, 0.045f, 0.04f), 0f, 0.05f, null, 1f),
            ("K8_Deck", new Color(0.44f, 0.27f, 0.134f), 0f, 0.12f, k_Weathered, 0.8f),
            ("K8_Iron", new Color(0.06f, 0.06f, 0.06f), 0.5f, 0.35f, null, 1f),
            ("K8_Tin", new Color(0.36f, 0.37f, 0.37f), 0.7f, 0.5f, null, 1f),
            ("K8_BarnRed", new Color(0.301f, 0.054f, 0.027f), 0f, 0.18f, k_Paint, 1f),
            ("K8_BarnTrim", new Color(0.323f, 0.124f, 0.034f), 0f, 0.2f, k_Paint, 1f),
            ("K8_Fence", new Color(0.293f, 0.171f, 0.085f), 0f, 0.08f, k_Weathered, 0.8f),
            ("K8_Dark", new Color(0.02f, 0.018f, 0.016f), 0f, 0f, null, 1f),
        };

        // Glinda's castle (ART-293): slot, colour (linear; the marble picture averages 0.89, so the colour is the look-dev's over that), metallic,
        // smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Glinda =
        {
            ("G8_Recess", new Color(0.22f, 0.035f, 0.028f), 0f, 0.1f, null, 1f),
            ("G8_Marble_A", new Color(0.47f, 0.067f, 0.056f), 0f, 0.82f, k_Marble, 2.2f),
            ("G8_Marble_B", new Color(0.405f, 0.056f, 0.047f), 0f, 0.82f, k_Marble, 2.2f),
            ("G8_Inlay", new Color(0.78f, 0.63f, 0.45f), 0f, 0.65f, null, 1f),
            ("G8_Ruby", new Color(0.32f, 0.004f, 0.02f), 0.25f, 0.95f, null, 1f),
            ("G8_Gold", new Color(0.95f, 0.66f, 0.25f), 1f, 0.75f, null, 1f),
            ("G8_Carpet", new Color(0.34f, 0.018f, 0.022f), 0f, 0.08f, null, 1f),
            ("G8_Banner", new Color(0.42f, 0.03f, 0.03f), 0f, 0.15f, null, 1f),
            ("G8_Velvet", new Color(0.26f, 0.012f, 0.018f), 0f, 0.25f, null, 1f),
            ("G8_Door", new Color(0.36f, 0.045f, 0.032f), 0f, 0.35f, null, 1f),
            ("G8_Roof", new Color(0.24f, 0.06f, 0.04f), 0f, 0.1f, null, 1f),
            ("G8_Coffer", new Color(0.3f, 0.05f, 0.04f), 0f, 0.12f, null, 1f),
            ("G8_Dark", new Color(0.03f, 0.01f, 0.01f), 0f, 0.05f, null, 1f),
            ("G8_Iron", new Color(0.06f, 0.06f, 0.06f), 0.5f, 0.35f, null, 1f),
        };

        // Glinda's red stone in three tones, its mortar and the cream stone: the look-dev's colour over the sandstone's mean, tiled by world metres.
        static readonly (string slot, Color color, float smooth)[] k_GlindaStone =
        {
            ("G8_Stone_A", new Color(0.64f, 0.087f, 0.06f), 0.18f),
            ("G8_Stone_B", new Color(0.73f, 0.113f, 0.073f), 0.18f),
            ("G8_Stone_C", new Color(0.56f, 0.073f, 0.053f), 0.18f),
            ("G8_Mortar", new Color(0.56f, 0.25f, 0.17f), 0.08f),
            ("G8_Trim", new Color(1.07f, 0.88f, 0.64f), 0.3f),
        };

        // Oz's tricks (ART-296): slot, colour (linear; on the weathered picture, mean 0.82, the look-dev's colour over that), metallic, smoothness,
        // texture, metres per tile. The wood's UVs run in metres along each slat and board.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Tricks =
        {
            ("T8_Wood", new Color(0.44f, 0.23f, 0.085f), 0f, 0.15f, k_Weathered, 0.8f),
            ("T8_WoodMid", new Color(0.366f, 0.19f, 0.067f), 0f, 0.15f, k_Weathered, 0.8f),
            ("T8_WoodDark", new Color(0.207f, 0.104f, 0.037f), 0f, 0.18f, k_Weathered, 0.8f),
            ("T8_Cotton", new Color(0.82f, 0.8f, 0.74f), 0f, 0.03f, null, 1f),
            ("T8_Brass", new Color(0.72f, 0.5f, 0.2f), 1f, 0.65f, null, 1f),
            ("T8_Gold", new Color(0.85f, 0.6f, 0.2f), 1f, 0.7f, null, 1f),
            ("T8_Iron", new Color(0.06f, 0.06f, 0.06f), 0.5f, 0.35f, null, 1f),
            ("T8_Cord", new Color(0.5f, 0.38f, 0.22f), 0f, 0.08f, null, 1f),
            ("T8_Thread", new Color(0.55f, 0.45f, 0.3f), 0f, 0.1f, null, 1f),
            ("T8_DressGreen", new Color(0.17f, 0.42f, 0.14f), 0f, 0.35f, null, 1f),
            ("T8_DressDark", new Color(0.05f, 0.2f, 0.06f), 0f, 0.35f, null, 1f),
            ("T8_Cream", new Color(0.78f, 0.72f, 0.52f), 0f, 0.3f, null, 1f),
            ("T8_Ribbon", new Color(0.75f, 0.32f, 0.3f), 0f, 0.45f, null, 1f),
            ("T8_Mask", new Color(0.88f, 0.82f, 0.72f), 0f, 0.55f, null, 1f),
            ("T8_Cheek", new Color(0.85f, 0.42f, 0.4f), 0f, 0.5f, null, 1f),
            ("T8_Lips", new Color(0.62f, 0.06f, 0.06f), 0f, 0.6f, null, 1f),
            ("T8_Ink", new Color(0.03f, 0.025f, 0.02f), 0f, 0.5f, null, 1f),
            ("T8_White", new Color(0.9f, 0.9f, 0.86f), 0f, 0.85f, null, 1f),
            ("T8_Hair", new Color(0.78f, 0.48f, 0.12f), 0f, 0.3f, null, 1f),
            ("T8_Petal", new Color(0.92f, 0.85f, 0.72f), 0f, 0.2f, null, 1f),
            ("T8_PetalPink", new Color(0.85f, 0.45f, 0.45f), 0f, 0.2f, null, 1f),
            ("T8_FlowerHeart", new Color(0.9f, 0.62f, 0.12f), 0f, 0.25f, null, 1f),
            ("T8_Leaf", new Color(0.12f, 0.3f, 0.08f), 0f, 0.3f, null, 1f),
            ("T8_Hide", new Color(0.42f, 0.26f, 0.13f), 0f, 0.25f, null, 1f),
            ("T8_HideDark", new Color(0.25f, 0.13f, 0.06f), 0f, 0.25f, null, 1f),
            ("T8_HideRed", new Color(0.3f, 0.12f, 0.055f), 0f, 0.25f, null, 1f),
            ("T8_Fleece", new Color(0.75f, 0.68f, 0.52f), 0f, 0.02f, null, 1f),
            ("T8_Horn", new Color(0.62f, 0.55f, 0.42f), 0f, 0.5f, null, 1f),
            ("T8_Eye", new Color(0.75f, 0.45f, 0.08f), 0f, 0.85f, null, 1f),
            ("T8_Paper", new Color(0.8f, 0.73f, 0.58f), 0f, 0.3f, null, 1f),
        };

        // Oz's gifts (book XVI): slot, colour (linear), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Gifts =
        {
            ("GF8_Steel", new Color(0.72f, 0.73f, 0.75f), 1f, 0.8f, null, 1f),
            ("GF8_PinRed", new Color(0.55f, 0.03f, 0.03f), 0f, 0.85f, null, 1f),
            ("GF8_PinBlack", new Color(0.02f, 0.02f, 0.02f), 0f, 0.85f, null, 1f),
            ("GF8_PinWhite", new Color(0.85f, 0.84f, 0.8f), 0f, 0.85f, null, 1f),
            ("GF8_PinBlue", new Color(0.05f, 0.12f, 0.45f), 0f, 0.85f, null, 1f),
            ("GF8_Tin", new Color(0.7f, 0.71f, 0.72f), 0.9f, 0.65f, null, 1f),
            ("GF8_Solder", new Color(0.42f, 0.42f, 0.4f), 0.8f, 0.45f, null, 1f),
            ("GF8_Glass", new Color(0.02f, 0.16f, 0.06f), 0f, 0.95f, null, 1f),
            ("GF8_Cork", new Color(0.45f, 0.3f, 0.16f), 0f, 0.1f, null, 1f),
            ("GF8_Gold", new Color(0.85f, 0.62f, 0.22f), 1f, 0.75f, null, 1f),
            ("GF8_Enamel", new Color(0.03f, 0.3f, 0.12f), 0f, 0.85f, null, 1f),
            ("GF8_Courage", new Color(0.36f, 0.4f, 0.06f), 0f, 0.92f, null, 1f),
        };

        // The sewing table's little things: slot, colour (linear), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Sewing =
        {
            ("S8_Cushion", new Color(0.45f, 0.04f, 0.03f), 0f, 0.2f, null, 1f),
            ("S8_Leaf", new Color(0.08f, 0.25f, 0.06f), 0f, 0.3f, null, 1f),
            ("S8_ThreadLight", new Color(0.25f, 0.5f, 0.12f), 0f, 0.25f, null, 1f),
            ("S8_ThreadDark", new Color(0.02f, 0.18f, 0.06f), 0f, 0.25f, null, 1f),
            ("S8_Tape", new Color(0.75f, 0.6f, 0.3f), 0f, 0.2f, null, 1f),
            ("S8_Chalk", new Color(0.7f, 0.75f, 0.85f), 0f, 0.05f, null, 1f),
        };
        // The farm and the fire: slot, colour (linear), metallic, smoothness, texture, metres per tile.
        static readonly (string slot, Color color, float metal, float smooth, string map, float metres)[] k_Farm =
        {
            ("F8_Cabbage", new Color(0.2f, 0.36f, 0.2f), 0f, 0.35f, null, 1f),
            ("F8_CabbageDark", new Color(0.1f, 0.24f, 0.13f), 0f, 0.35f, null, 1f),
            ("F8_CabbagePale", new Color(0.48f, 0.58f, 0.32f), 0f, 0.3f, null, 1f),
            ("F8_Rib", new Color(0.62f, 0.7f, 0.5f), 0f, 0.3f, null, 1f),
            ("F8_TinDark", new Color(0.2f, 0.2f, 0.2f), 0.7f, 0.4f, null, 1f),
            ("F8_Milk", new Color(0.86f, 0.85f, 0.8f), 0f, 0.75f, null, 1f),
            ("F8_Bark", new Color(0.2f, 0.13f, 0.08f), 0f, 0.08f, k_Weathered, 0.5f),
            ("F8_Split", new Color(0.7f, 0.52f, 0.32f), 0f, 0.1f, k_Weathered, 0.6f),
            ("F8_EndGrain", new Color(0.7f, 0.55f, 0.36f), 0f, 0.1f, null, 1f),
            ("F8_Char", new Color(0.03f, 0.025f, 0.02f), 0f, 0.05f, null, 1f),
            ("F8_Ash", new Color(0.35f, 0.33f, 0.3f), 0f, 0f, null, 1f),
            ("F8_Soil", new Color(0.22f, 0.16f, 0.1f), 0f, 0.05f, null, 1f),
            ("F8_Stone", new Color(0.42f, 0.4f, 0.37f), 0f, 0.15f, null, 1f),
        };
        // Chapter 6's own materials, for what goes with its furniture (made by OzProps6City).
        const string k_City2Materials = "Assets/_Project/Art/Graybox/Materials";

        [MenuItem("YBR/Setup/Chapter 8 Models")]
        public static void Import()
        {
            if (!AssetDatabase.IsValidFolder(k_MaterialDir))
                AssetDatabase.CreateFolder(Dir, "Materials");
            var materials = new Dictionary<string, Material>();
            foreach (var entry in k_Slots)
                materials[entry.slot] = GetOrCreate(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            // The brazier's flame: its own light.
            var flame = GetOrCreate("M_Flame", new Color(1f, 0.5f, 0.12f), 0f, 0.2f, null, 1f);
            flame.EnableKeyword("_EMISSION");
            flame.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            flame.SetColor("_EmissionColor", new Color(3f, 1.4f, 0.35f));
            EditorUtility.SetDirty(flame);
            materials["M_Flame"] = flame;
            foreach (var entry in k_Kansas)
                materials[entry.slot] = Painted(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            // The windows at night: the glass's own colour, lit from inside by a lamp.
            var lit = Painted("K8_GlassLit", new Color(0.4f, 0.3f, 0.18f), 0f, 0.6f, null, 1f);
            lit.SetColor("_Emission", new Color(2.4f, 1.55f, 0.75f));
            EditorUtility.SetDirty(lit);
            foreach (var entry in k_Glinda)
                materials[entry.slot] = Painted(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            foreach (var entry in k_GlindaStone)
                materials[entry.slot] = Stone(entry.slot, entry.color, entry.smooth);
            // The rubies glow a little from inside; the torches' fire glows (a lamp to light the hall by it would be Ch8Builder's).
            materials["G8_Ruby"].SetColor("_Emission", new Color(0.07f, 0.0f, 0.006f));
            EditorUtility.SetDirty(materials["G8_Ruby"]);
            var fire = Painted("G8_Flame", new Color(1f, 0.55f, 0.15f), 0f, 0.2f, null, 1f);
            fire.SetColor("_Emission", new Color(3.2f, 1.5f, 0.35f));
            EditorUtility.SetDirty(fire);
            materials["G8_Flame"] = fire;
            foreach (var entry in k_Tricks)
                materials[entry.slot] = Painted(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            foreach (var entry in k_Gifts)
                materials[entry.slot] = Painted(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            foreach (var entry in k_Sewing)
                materials[entry.slot] = Painted(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            foreach (var entry in k_Farm)
                materials[entry.slot] = Painted(entry.slot, entry.color, entry.metal, entry.smooth, entry.map, entry.metres);
            // The bonfire's flames and the embers in its ash.
            var flames = Painted("F8_Flame", new Color(1f, 0.55f, 0.15f), 0f, 0.2f, null, 1f);
            flames.SetColor("_Emission", new Color(3.2f, 1.5f, 0.35f));
            EditorUtility.SetDirty(flames);
            materials["F8_Flame"] = flames;
            var embers = Painted("F8_Ember", new Color(0.9f, 0.25f, 0.05f), 0f, 0.2f, null, 1f);
            embers.SetColor("_Emission", new Color(1.6f, 0.35f, 0.05f));
            EditorUtility.SetDirty(embers);
            materials["F8_Ember"] = embers;
            foreach (string slot in new[] { "EC_Wood", "EC_Gold" })
            {
                var shared = AssetDatabase.LoadAssetAtPath<Material>($"{k_City2Materials}/City_{slot}.mat");
                if (shared != null)
                    materials[slot] = shared;
                else
                    Debug.LogWarning($"[YBR] Chapter 8: City_{slot} is missing; build Chapter 6's city first.");
            }
            // The little lamp's flame on the ball of cotton.
            var lamp = Painted("T8_Flame", new Color(1f, 0.6f, 0.2f), 0f, 0.2f, null, 1f);
            lamp.SetColor("_Emission", new Color(3.2f, 1.6f, 0.4f));
            EditorUtility.SetDirty(lamp);
            materials["T8_Flame"] = lamp;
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
                importer.importBlendShapes = true;
                importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var pair in materials)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                importer.SaveAndReimport();
            }
            Debug.Log("[YBR] Chapter 8 models imported.");
        }

        static Material GetOrCreate(string slot, Color color, float metal, float smooth, string map, float metres)
        {
            string path = $"{k_MaterialDir}/{slot}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", map == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            material.SetTextureScale("_BaseMap", Vector2.one / metres);
            material.SetColor("_BaseColor", color.gamma);
            material.SetFloat("_Smoothness", smooth);
            material.SetFloat("_Metallic", metal);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Glinda's dressed stone: the sandstone picture and its normals by world metres, like Chapter 7's castle.</summary>
        static Material Stone(string slot, Color color, float smooth)
        {
            var material = Painted(slot, color, 0f, smooth, k_Sandstone, 1f);
            material.SetFloat("_TileSize", 1.6f);
            material.SetTexture("_BumpMap", Normal(k_SandstoneNormal));
            material.SetFloat("_BumpScale", 0.6f);
            material.SetFloat("_Breakup", 0.2f);
            EditorUtility.SetDirty(material);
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

        /// <summary>Kansas's boards, stone and tin: the picture follows the boards' UVs (in metres, grain along each board), the baked shade darkens the joints.</summary>
        static Material Painted(string slot, Color color, float metal, float smooth, string map, float metres)
        {
            string path = $"{k_MaterialDir}/{slot}.mat";
            var shader = Shader.Find("YBR/OzCityStone");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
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
            // Kansas has no Emerald City light: only a little of its own, so nothing falls to black.
            material.SetColor("_Lift", new Color(0.05f, 0.05f, 0.05f, 0f));
            material.SetFloat("_FogAmount", 1f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
