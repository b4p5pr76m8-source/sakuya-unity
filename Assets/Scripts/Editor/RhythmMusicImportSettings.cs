#nullable enable
using System;
using Sakuya.Unity.Rhythm;
using UnityEditor;
using UnityEngine;
namespace Sakuya.Editor
{
    public sealed class RhythmMusicImportSettings : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (assetPath.StartsWith(RhythmUnityConfig.MusicFolder,StringComparison.Ordinal)) Apply((AudioImporter)assetImporter);
        }
        private static void Apply(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = string.Equals(importer.assetPath,RhythmUnityConfig.TitleMusicPath,StringComparison.Ordinal)
                ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = 1;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;
            foreach (string platform in new[] { "Standalone","Android","iPhone","WebGL" }) importer.ClearSampleSettingOverride(platform);
        }
        [MenuItem("Tools/Sakuya/Apply Rhythm Music Import Settings")]
        public static void ApplyAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip",new[] { RhythmUnityConfig.MusicFolder.TrimEnd('/') }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as AudioImporter;
                if (importer == null) continue;
                Apply(importer); importer.SaveAndReimport();
            }
        }
    }
}
