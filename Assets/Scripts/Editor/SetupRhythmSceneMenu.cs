#nullable enable
using System;
using System.IO;
using Sakuya.Unity.Rhythm;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace Sakuya.Editor
{
    public static class SetupRhythmSceneMenu
    {
        [MenuItem("Tools/Sakuya/Setup Rhythm Scene")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(RhythmUnityConfig.ScenePath) && !EditorUtility.DisplayDialog("Setup Rhythm Scene","Rhythm.unity を組み立て直します。続けますか？","作成","キャンセル")) return;
            BuildFontsMenu.EnsureFonts((heading,body) => Build());
        }
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing rhythm asset: "+path);
        private static void Build()
        {
            // Reimport only rhythm assets; the existing game's settings and references stay intact.
            AssetDatabase.ImportAsset(RhythmUnityConfig.BackgroundPath,ImportAssetOptions.ForceUpdate);
            RhythmMusicImportSettings.ApplyAll();
            var music = Load<AudioClip>(RhythmUnityConfig.MusicPath);
            var chart = Load<TextAsset>(RhythmUnityConfig.ChartPath);
            var text = Load<TextAsset>(RhythmUnityConfig.TextPath);
            var background = Load<Sprite>(RhythmUnityConfig.BackgroundPath);
            var font = Load<TMP_FontAsset>(RhythmUnityConfig.FontPath);
            var errors = Sakuya.Rhythm.ChartValidator.Validate(JsonUtility.FromJson<Sakuya.Rhythm.ChartData>(chart.text));
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n",errors));
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets","Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera = new GameObject("RhythmCamera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera"; camera.orthographic = true;
            camera.orthographicSize = RhythmUnityConfig.ScreenSize.y/2;
            camera.transform.position = new Vector3(0,0,RhythmUnityConfig.CameraDepth);
            camera.nearClipPlane = RhythmUnityConfig.NearClip; camera.farClipPlane = RhythmUnityConfig.FarClip;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = RhythmUnityConfig.Ink;
            var module = new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            var bootstrap = new GameObject("RhythmBootstrap",typeof(SongClock),typeof(RhythmAudio),typeof(RhythmBootstrap)).GetComponent<RhythmBootstrap>();
            bootstrap.Configure(camera,music,chart,text,background,font);
            EditorSceneManager.SaveScene(scene,RhythmUnityConfig.ScenePath); AssetDatabase.SaveAssets();
            Selection.activeGameObject = bootstrap.gameObject;
            Debug.Log("Rhythm.unity を作成しました。Play で曲が始まります。");
        }
    }
}
