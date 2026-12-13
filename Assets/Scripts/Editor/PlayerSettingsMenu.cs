#nullable enable
using Sakuya.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Sakuya.Editor
{
    public static class PlayerSettingsMenu
    {
        [MenuItem("Tools/Sakuya/Player Settings")]
        public static void Apply()
        {
            PlayerSettings.productName=PlayerSettingsConfig.AppName;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait=false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;
            PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.defaultScreenWidth=PlayerSettingsConfig.WindowHeight;
            PlayerSettings.defaultScreenHeight=PlayerSettingsConfig.WindowWidth;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            QualitySettings.vSyncCount=PlayerSettingsConfig.VSyncCount;
            // 既存の Main シーンにも音素材を接続できる（シーンの再構築は不要）。
            foreach(var bootstrap in Object.FindObjectsByType<Bootstrap>())
            {
                Undo.RecordObject(bootstrap,"Configure audio");
                bootstrap.ConfigureAudio(AssetDatabase.LoadAssetAtPath<AudioClip>(Sakuya.Unity.AudioSettings.TickPath));
                EditorUtility.SetDirty(bootstrap);
                EditorSceneManager.MarkSceneDirty(bootstrap.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
