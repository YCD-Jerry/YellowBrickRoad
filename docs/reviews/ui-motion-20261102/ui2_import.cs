// G-10/11/12: import settings for the drawn UI textures. Cursors: Cursor type (readable, no mips, uncompressed). Rest: sprites with mips.
var dir = "Assets/_Project/Resources/UiMotion";
int n = 0;
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
{
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
    bool cursor = System.IO.Path.GetFileName(path).StartsWith("Cursor_");
    if (cursor)
    {
        ti.textureType = UnityEditor.TextureImporterType.Cursor;
        ti.isReadable = true;
        ti.mipmapEnabled = false;
        ti.npotScale = UnityEditor.TextureImporterNPOTScale.None;
        ti.filterMode = UnityEngine.FilterMode.Bilinear;
    }
    else
    {
        ti.textureType = UnityEditor.TextureImporterType.Sprite;
        ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
        var s = new UnityEditor.TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = UnityEngine.SpriteMeshType.FullRect;
        s.spriteAlignment = (int)UnityEngine.SpriteAlignment.Center;
        s.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(s);
        ti.mipmapEnabled = true;
        ti.alphaIsTransparency = true;
        ti.filterMode = UnityEngine.FilterMode.Trilinear;
        ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
    ti.alphaIsTransparency = true;
    ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    ti.maxTextureSize = 512;
    ti.SaveAndReimport();
    n++;
}
return "imported " + n + " loaded=" + (UnityEngine.Resources.Load<UnityEngine.Sprite>("UiMotion/Hold_Sweep") != null) + " cursor=" + (UnityEngine.Resources.Load<UnityEngine.Texture2D>("UiMotion/Cursor_32_normal") != null);
