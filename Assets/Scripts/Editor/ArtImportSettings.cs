#nullable enable
using System;
using UnityEditor;
using UnityEngine;
using Sakuya.Unity;
namespace Sakuya.Editor
{
    public sealed class ArtImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        { if (assetPath.StartsWith(UnityConfig.ArtRoot,StringComparison.Ordinal)) Apply((TextureImporter)assetImporter); }
        private static void Apply(TextureImporter importer)
        {
            importer.textureType = importer.assetPath.StartsWith(UnityConfig.ArtRoot+"UI/",StringComparison.Ordinal)
                ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            // プラットフォームごとの既存圧縮指定も既定に戻す。
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
        }
        [MenuItem("Tools/Sakuya/ArtImportSettings")]
        public static void ApplyAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D",new[] { UnityConfig.ArtRoot.TrimEnd('/') }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null) continue;
                Apply(importer); importer.SaveAndReimport();
            }
        }
    }
}
