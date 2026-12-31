using UnityEditor;
using UnityEngine;

namespace SandTilt.EditorTools
{
    /// <summary>Import settings for the Audio folder: short sounds must start at once, music must stay small in memory.</summary>
    class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Audio/")) return; var importer = (AudioImporter)assetImporter; bool music = System.IO.Path.GetFileName(assetPath).StartsWith("music");
            importer.forceToMono = true; var s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM; s.quality = .6f; importer.defaultSampleSettings = s;
        }
    }
}
