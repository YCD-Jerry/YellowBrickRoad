using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace YBR.EditorTools
{
    /// <summary>
    /// UI art from SourceArt (ART-060..063): the TMP sprite asset that draws the interact key as a
    /// keycap inline in prompt text, e.g. "&lt;sprite name="KeyF"&gt; Pick up the stick".
    /// </summary>
    public static class UiArt
    {
        const string k_Folder = "Assets/_Project/Art/UI";
        const string k_KeySpritesPath = k_Folder + "/KeySprites.asset";

        /// <summary>Builds (or rebuilds) the key sprite asset from UI_KeyF.png and returns it.</summary>
        public static TMP_SpriteAsset KeySprites()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(k_Folder + "/UI_KeyF.png");
            if (texture == null)
                return null;

            AssetDatabase.DeleteAsset(k_KeySpritesPath);
            var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            asset.name = "KeySprites";
            // A new asset has no version, which TMP reads as a legacy asset to upgrade; mark it current.
            typeof(TMP_SpriteAsset).GetField("m_Version", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(asset, "1.1.0");
            asset.spriteSheet = texture;

            int size = texture.width;
            // Sits on the baseline and rises a little above cap height, with a small gap after it.
            var glyph = new TMP_SpriteGlyph
            {
                index = 0,
                metrics = new GlyphMetrics(size, size, 0f, size * 0.82f, size * 1.08f),
                glyphRect = new GlyphRect(0, 0, size, size),
                scale = 1.35f,
                atlasIndex = 0,
            };
            asset.spriteGlyphTable.Add(glyph);
            asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xE000, glyph) { name = "KeyF", scale = 1f });

            var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "KeySprites Material" };
            material.SetTexture(ShaderUtilities.ID_MainTex, texture);
            asset.material = material;

            AssetDatabase.CreateAsset(asset, k_KeySpritesPath);
            AssetDatabase.AddObjectToAsset(material, asset);
            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>
        /// Soft gradients (UI_Scrim, UI_SubtitleBand) band badly when compressed: keep them lossless,
        /// clamped and without mips. The illustrations keep their full 1536 width.
        /// </summary>
        public static void ConfigureTextures()
        {
            foreach (var name in new[] { "UI_Scrim", "UI_SubtitleBand" })
            {
                if (AssetImporter.GetAtPath($"{k_Folder}/{name}.png") is not TextureImporter importer)
                    continue;
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Narration" }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, 2048);     // never smaller: N8_Shoes_Tall (1536x4280) is set to 8192
                importer.SaveAndReimport();
            }
        }
    }
}
