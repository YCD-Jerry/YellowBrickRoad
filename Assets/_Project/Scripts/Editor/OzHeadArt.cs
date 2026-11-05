using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// The Tripo Head of Oz, cut by SourceArt/blender/build/ec_city/ec_ozhead_tripo.py: its materials and how its FBX imports. OzProps6 places it.
    /// Four objects: Shell, Jaw (origin on the hinge; open it with a positive local x), EyeL and EyeR (origin at the middle; each looks along its own +z).
    /// </summary>
    public static class OzHeadArt
    {
        public const string Model = "Assets/_Project/Art/Environment/Ch6/SM_OZ_GreatHead2.fbx";
        const string k_Dir = "Assets/_Project/Art/Environment/Ch6";
        const string k_MaterialDir = "Assets/_Project/Art/Graybox/Materials";

        [MenuItem("YBR/Setup/Great Head")]
        public static void Apply()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var skin = Lit("M_OzHead", shader, $"{k_Dir}/T_OzHead_BaseColor.jpg", Color.white, 0.35f);
            // A faint glow of its own colours (the commander, on the Head before this): emission from its base map.
            skin.EnableKeyword("_EMISSION");
            skin.SetTexture("_EmissionMap", skin.GetTexture("_BaseMap"));
            skin.SetColor("_EmissionColor", new Color(0.35f, 0.5f, 0.4f));
            skin.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(skin);
            // What shows when the jaw opens: dark, with a very little warmth, so that it isn't a hole in the picture.
            var inside = Lit("M_OzInside", shader, null, new Color(0.012f, 0.016f, 0.012f), 0.1f);
            inside.EnableKeyword("_EMISSION");
            inside.SetColor("_EmissionColor", new Color(0.025f, 0.016f, 0.006f));
            inside.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(inside);
            // Wet, so that the room's light catches them as they turn. A little of their own light, or they go dead under the brow.
            var eye = Lit("M_OzEye", shader, $"{k_Dir}/T_OzHead_Eye.png", Color.white, 0.72f);
            eye.EnableKeyword("_EMISSION");
            eye.SetTexture("_EmissionMap", eye.GetTexture("_BaseMap"));
            eye.SetColor("_EmissionColor", new Color(0.3f, 0.3f, 0.3f));
            eye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(eye);
            AssetDatabase.SaveAssets();

            if (AssetImporter.GetAtPath(Model) is ModelImporter importer)
            {
                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_OzHead"), skin);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_OzInside"), inside);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_OzEye"), eye);
                importer.SaveAndReimport();
            }
            Debug.Log("[YBR] The Great Head imported.");
        }

        static Material Lit(string name, Shader shader, string map, Color color, float smooth)
        {
            string path = $"{k_MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", map == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smooth);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
