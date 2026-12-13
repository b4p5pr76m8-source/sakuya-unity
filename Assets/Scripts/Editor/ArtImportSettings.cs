#nullable enable
using System;
using System.Linq;
using UnityEditor.SceneManagement;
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
            importer.textureType = (importer.assetPath.StartsWith(UnityConfig.ArtRoot+"UI/",StringComparison.Ordinal)
                || importer.assetPath.StartsWith(UnityConfig.ArtRoot+"Rhythm/",StringComparison.Ordinal))
                ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            // プラットフォームごとの既存圧縮指定も既定に戻す。
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
        }
        // FindAssets searches subfolders, including Characters/frames and Characters/reactions.
        [MenuItem("Tools/Sakuya/Refresh Art References")]
        public static void RefreshReferences()
        {
            ApplyAll();
            var textures=AssetDatabase.FindAssets("t:Texture2D",new[] { UnityConfig.ArtRoot.TrimEnd('/') })
                .Select(g=>AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).Where(t=>t!=null).ToArray();
            var duplicate=textures.GroupBy(t=>t.name).FirstOrDefault(g=>g.Count()>1);
            if(duplicate!=null) throw new InvalidOperationException("絵の名前が重複しています: "+duplicate.Key);
            foreach(var bootstrap in UnityEngine.Object.FindObjectsByType<Bootstrap>(FindObjectsSortMode.None))
            {
                var serialized=new SerializedObject(bootstrap);
                var target=serialized.FindProperty("textures");target.arraySize=textures.Length;
                for(int i=0;i<textures.Length;i++) target.GetArrayElementAtIndex(i).objectReferenceValue=textures[i];
                serialized.ApplyModifiedProperties();EditorSceneManager.MarkSceneDirty(bootstrap.gameObject.scene);
            }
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
