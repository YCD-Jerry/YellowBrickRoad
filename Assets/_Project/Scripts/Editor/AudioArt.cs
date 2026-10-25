using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// The prologue's sounds (SourceArt/audio/gen_ch0_audio.py, codes from AUD-001) and their import
    /// settings: long music and ambience loops stay compressed in memory, short effects decompress.
    /// </summary>
    public static class AudioArt
    {
        public const string Folder = "Assets/_Project/Audio/Ch0";

        public static AudioClip[] Clips()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", new[] { Folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null).OrderBy(c => c.name).ToArray();
        }

        public static AudioClip Clip(string name) => Clips().FirstOrDefault(c => c.name.StartsWith(name));

        [MenuItem("YBR/Setup/6. Import Audio")]
        public static void Import()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                    continue;
                string name = Path.GetFileNameWithoutExtension(path);
                bool longLoop = name.StartsWith("MUS") || name.StartsWith("AMB");
                var settings = importer.defaultSampleSettings;
                settings.loadType = longLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = longLoop ? 0.55f : 0.7f;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = longLoop;
                importer.forceToMono = !longLoop && !name.StartsWith("SFX-1") && !name.StartsWith("SFX-2");
                importer.SaveAndReimport();
            }
            Debug.Log("[YBR] Audio imported.");
        }
    }
}
