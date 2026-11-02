using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// G-5 (the user, 2026-11-02: the meadow's small white flowers sway in the wind and appear as you come near; "trees,
    /// flowers and other things can all go this way"). Moves every plant material onto YBR/OzFoliage (URP Lit with wind, so
    /// each keeps its look and no scene needs rebuilding) and says which plant it is. A builder's Mat() keeps a material's
    /// shader once it exists, so this holds across rebuilds; run it again after adding a plant material.
    /// Not here: OzGrass's grass, wheat and poppies (their own wind already); moss on logs and stumps; the hand-built
    /// trees (their trunk and crown have separate origins). Chapter 1's sunflowers, whose heads are separate objects, and the
    /// birds' tree hold still on the same materials (a property block: SunflowerField, which leans them whole, and PerchedBird).
    /// </summary>
    public static class FoliageWind
    {
        enum Plant { Tree, Bush, Flower }

        /// <summary>Material name (or name start, with *) → which plant, and whether it grows up as the camera nears.</summary>
        static readonly (string name, Plant plant, bool appear)[] k_Plants =
        {
            ("Forest_Tree_*", Plant.Tree, false), ("Forest_TreeFar_*", Plant.Tree, false), ("Forest_TreeBillboard_*", Plant.Tree, false),
            ("Ch1_Tree_*", Plant.Tree, false), ("Ch1_TreeBillboard_*", Plant.Tree, false),
            ("M_NatureBark_NormalTree", Plant.Tree, false), ("M_NatureLeaves_NormalTree*", Plant.Tree, false),
            ("M_TT_*", Plant.Tree, false),
            ("Ch1_Sunflower", Plant.Bush, false),   // Chapter 2's whole plants; Chapter 1's lean as a whole and hold this still (SunflowerField)
            ("Ch2_CornStalk", Plant.Bush, false), ("Ch2_CornLeaf", Plant.Bush, false), ("Ch2_CornEar", Plant.Bush, false),
            // The materials of one model must be the same plant, or its parts come apart: the bush's leaves and twigs.
            ("Ch0_Bush_Warm", Plant.Bush, false),   // the prairie's long views: always there
            ("M_OzBush", Plant.Bush, true), ("M_NatureMaterial", Plant.Bush, true), ("M_NatureLeaves_TwistedTree", Plant.Bush, true),
            ("M_UG_Leaves", Plant.Bush, true), ("M_UG_Leaves_TwistedTree", Plant.Bush, true), ("M_UG_Material", Plant.Bush, true),
            // Kansas's weeds, always there; Oz's flowers, their leaves, ferns and big tufts.
            ("M_NatureGrass", Plant.Flower, false), ("M_NatureLeaves", Plant.Flower, false),
            ("M_OzGrass", Plant.Flower, true), ("M_OzLeaves", Plant.Flower, true), ("M_NatureFlowers*", Plant.Flower, true), ("FernFrond", Plant.Flower, true),
            ("M_UG_GroundLeaves", Plant.Flower, true),
        };

        /// <summary>
        /// The tree pack's leaf pictures are pale (Tree_Leaves.png averages 156, 192, 112; the Tripo trees 94, 125, 34): beside the
        /// forest they read as whitish balls. The same green the birds' tree got (Ch1Builder.k_BirdLeafTint).
        /// </summary>
        static readonly Dictionary<string, Color> k_LeafTints = new()
        {
            { "M_TT_Tree_Leaves", new Color(0.73f, 0.68f, 0.44f) },
            { "M_TT_Birch_Leaves", new Color(0.8f, 0.76f, 0.56f) },
            { "M_TT_Pine_Leaves", new Color(0.8f, 0.76f, 0.56f) },
        };

        [MenuItem("YBR/Setup/Foliage Wind")]
        public static void Apply()
        {
            var shader = Shader.Find("YBR/OzFoliage");
            if (shader == null)
            {
                Debug.LogError("[YBR] YBR/OzFoliage not found");
                return;
            }
            var counts = new Dictionary<Plant, int>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                int at = System.Array.FindIndex(k_Plants, p => p.name.EndsWith("*") ? name.StartsWith(p.name.TrimEnd('*')) : name == p.name);
                if (at < 0)
                    continue;
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material.shader != shader && material.shader.name != "Universal Render Pipeline/Lit")
                    continue;
                var entry = k_Plants[at];
                int queue = material.renderQueue;
                material.shader = shader;
                material.renderQueue = queue;
                foreach (var plant in new[] { Plant.Tree, Plant.Bush, Plant.Flower })
                    SetKeyword(material, "_WIND_" + plant.ToString().ToUpperInvariant(), plant == entry.plant);
                SetKeyword(material, "_WIND_APPEAR", entry.appear);
                material.enableInstancing = true;
                if (k_LeafTints.TryGetValue(name, out var tint))
                    material.SetColor("_BaseColor", tint);
                EditorUtility.SetDirty(material);
                counts[entry.plant] = counts.GetValueOrDefault(entry.plant) + 1;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Foliage wind: " + string.Join(", ", counts.Select(c => $"{c.Value} {c.Key}")));
        }

        static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on)
                material.EnableKeyword(keyword);
            else
                material.DisableKeyword(keyword);
        }
    }
}
