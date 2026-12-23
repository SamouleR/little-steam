using UnityEditor;
using UnityEngine;

namespace PetiteVapeur
{
    /// La musique est compressée et lue au fil de l'eau : elle ne ralentit pas le chargement.
    public class MusicImport : AssetPostprocessor
    {
        void OnPreprocessAudio() { if (!assetPath.Contains("/Resources/Musique/")) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f; a.defaultSampleSettings = s; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.AAC; a.SetOverrideSampleSettings("WebGL", s); a.loadInBackground = true; }
    }
}
