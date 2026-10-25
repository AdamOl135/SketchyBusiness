using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Gives a music file the right import settings the first time it enters Audio/Music: streamed from disk instead of decoded into
    /// memory (a track is minutes long), kept in stereo and not positional. Changes made by hand afterwards are left alone.
    /// </summary>
    internal sealed class MusicImportSettings : AssetPostprocessor
    {
        private const string MusicFolder = "Assets/_Project/Audio/Music/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicFolder) || !assetImporter.importSettingsMissing)
                return;

            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = true;
        }
    }
}
