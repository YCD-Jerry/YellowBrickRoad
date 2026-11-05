using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// The game's sounds (Ch0: SourceArt/audio/gen_ch0_audio.py, codes from AUD-001; Ch1:
    /// SourceArt/audio/free_assets_ch1/build_ch1_audio.py, codes from AUD-002) and their import settings:
    /// long music and ambience loops stay compressed in memory, short effects decompress.
    /// </summary>
    public static class AudioArt
    {
        public const string Folder = "Assets/_Project/Audio/Ch0";
        public const string Ch1Folder = "Assets/_Project/Audio/Ch1";
        public const string Ch2Folder = "Assets/_Project/Audio/Ch2";
        public const string Ch3Folder = "Assets/_Project/Audio/Ch3";
        public const string Ch4Folder = "Assets/_Project/Audio/Ch4";
        public const string Ch5Folder = "Assets/_Project/Audio/Ch5";
        public const string Ch6Folder = "Assets/_Project/Audio/Ch6";
        public const string Ch7Folder = "Assets/_Project/Audio/Ch7";
        public const string Ch8Folder = "Assets/_Project/Audio/Ch8";
        static readonly string[] k_Folders = { Folder, Ch1Folder, Ch2Folder, Ch3Folder, Ch4Folder, Ch5Folder, Ch6Folder, Ch7Folder, Ch8Folder };

        /// <summary>Every clip of every chapter, by name. Codes never collide (Ch1 starts at SFX-30 / AMB-10, Ch4 at SFX-40).</summary>
        public static AudioClip[] Clips()
        {
            var folders = k_Folders.Where(AssetDatabase.IsValidFolder).ToArray();
            if (folders.Length == 0)
                return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", folders)
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null).OrderBy(c => c.name).ToArray();
        }

        public static AudioClip Clip(string name) => Clips().FirstOrDefault(c => c.name.StartsWith(name));

        [MenuItem("YBR/Setup/6. Import Audio")]
        public static void Import()
        {
            var folders = k_Folders.Where(AssetDatabase.IsValidFolder).ToArray();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", folders))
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
