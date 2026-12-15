#nullable enable
using System;
using Sakuya.Unity;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
namespace Sakuya.Editor
{
    public static class BuildFontsMenu
    {
        private static Action<TMP_FontAsset,TMP_FontAsset>? pending;
        [MenuItem("Tools/Sakuya/Build Fonts")]
        public static void Build() => EnsureFonts((heading,body) => {
            EnsureRhythmMenuFont(); EnsureRhythmMenuLargeHeadingFont(); AssetDatabase.SaveAssets();
            Selection.activeObject=heading;
            Debug.Log("日本語 Dynamic TMP フォントを確認しました: "+UnityConfig.HeadingAsset+", "+UnityConfig.BodyAsset);
        });
        public static void EnsureFonts(Action<TMP_FontAsset,TMP_FontAsset> ready)
        {
            if(AssetDatabase.LoadAssetAtPath<TMP_Settings>(UnityConfig.TmpSettingsPath)!=null)
            { Complete(ready); return; }
            pending+=ready;
            if(pending.GetInvocationList().Length>1) return;
            AssetDatabase.importPackageCompleted+=Imported;
            AssetDatabase.importPackageFailed+=Failed;
            AssetDatabase.importPackageCancelled+=Cancelled;
            try
            {
                // uGUI 2.7 Runtime/TMP/TMP_PackageResourceImporter.cs の公開 API。
                TMP_PackageResourceImporter.ImportResources(true,false,false);
                // 同期インポートの場合にも対応。二重実行は pending==null で防ぐ。
                EditorApplication.delayCall+=TryCompleteImport;
            }
            catch { ClearPending(); throw; }
        }
        private static void Imported(string packageName) => EditorApplication.delayCall+=TryCompleteImport;
        private static void Failed(string packageName,string error) { ClearPending(); Debug.LogError("TMP Essential Resources の取り込みに失敗: "+error); }
        private static void Cancelled(string packageName) { ClearPending(); Debug.LogWarning("TMP Essential Resources の取り込みを中止しました。"); }
        private static void TryCompleteImport()
        {
            if(pending==null || AssetDatabase.LoadAssetAtPath<TMP_Settings>(UnityConfig.TmpSettingsPath)==null) return;
            var ready=pending; ClearPending(); Complete(ready);
        }
        private static void ClearPending()
        {
            pending=null;
            AssetDatabase.importPackageCompleted-=Imported; AssetDatabase.importPackageFailed-=Failed; AssetDatabase.importPackageCancelled-=Cancelled;
            EditorApplication.delayCall-=TryCompleteImport;
        }
        private static void Complete(Action<TMP_FontAsset,TMP_FontAsset> ready)
        {
            var heading=EnsureFont(UnityConfig.HeadingSource,UnityConfig.HeadingAsset);
            var body=EnsureFont(UnityConfig.BodySource,UnityConfig.BodyAsset);
            AssetDatabase.SaveAssets(); ready(heading,body);
        }
        public static TMP_FontAsset EnsureRhythmMenuFont() => EnsureFont(
            Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuFontSource,Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuFontPath,
            Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuFontPointSize,Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuFontPadding,
            Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuFontAtlasSize);
        public static TMP_FontAsset EnsureRhythmMenuLargeHeadingFont() => EnsureFont(
            Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuFontSource,Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuLargeHeadingFontPath,
            Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuLargeHeadingFontPointSize,Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuLargeHeadingFontPadding,
            Sakuya.Unity.Rhythm.RhythmUnityConfig.MenuLargeHeadingFontAtlasSize);
        private static TMP_FontAsset EnsureFont(string source,string path,
            int pointSize = UnityConfig.FontPointSize,int padding = UnityConfig.FontPadding,int atlasSize = UnityConfig.FontAtlasSize)
        {
            var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if(existing!=null) return existing;
            var font=AssetDatabase.LoadAssetAtPath<Font>(source);
            if(font==null) throw new InvalidOperationException("フォントが見つかりません: "+source);
            var asset=TMP_FontAsset.CreateFontAsset(font,pointSize,padding,GlyphRenderMode.SDFAA,
                atlasSize,atlasSize,AtlasPopulationMode.Dynamic,true);
            if(asset==null) throw new InvalidOperationException("動的フォントを作成できません: "+source);
            asset.name=System.IO.Path.GetFileNameWithoutExtension(path);
            // Outline と Underlay が利用できる SDF シェーダーを、ビルドからも参照する。
            var shader=Shader.Find(UnityConfig.FontShader);
            if(shader==null) throw new InvalidOperationException("TMP Essential Resources の SDF shader が見つかりません。");
            asset.material.shader=shader; asset.material.name=asset.name+" Material";
            AssetDatabase.CreateAsset(asset,path);
            foreach(var atlas in asset.atlasTextures)
            { atlas.name=asset.name+" Atlas"; AssetDatabase.AddObjectToAsset(atlas,asset); }
            AssetDatabase.AddObjectToAsset(asset.material,asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
