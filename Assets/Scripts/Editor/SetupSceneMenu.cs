#nullable enable
using System;
using System.IO;
using System.Linq;
using Sakuya.Game;
using Sakuya.Unity;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Sakuya.Editor
{
    public static class SetupSceneMenu
    {
        [MenuItem("Tools/Sakuya/Setup Scene")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(UnityConfig.ScenePath) && !EditorUtility.DisplayDialog("Setup Scene","Main.unity を組み立て直します。続けますか？","作成","キャンセル")) return;
            BuildFontsMenu.EnsureFonts(SetupWithFonts);
        }
        private static void SetupWithFonts(TMP_FontAsset heading, TMP_FontAsset body)
        {
            int fixableLayer = EnsureFixableLayer();
            ArtImportSettings.ApplyAll();
            EnsureFolder("Assets/Scenes"); EnsureFolder("Assets/Rendering");
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(UnityConfig.ShaderPath);
            if (shader == null) throw new InvalidOperationException("Illustration.shader が見つかりません。");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Camera room = new GameObject("Room Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            room.tag = "MainCamera"; room.clearFlags = CameraClearFlags.SolidColor; room.backgroundColor = Color.black;
            room.cullingMask = ~((Config.One << UnityConfig.UiLayer) | (Config.One << fixableLayer));
            var baseData = room.GetUniversalAdditionalCameraData(); baseData.renderType = CameraRenderType.Base;
            Camera overlay = new GameObject("Fixable Camera",typeof(Camera)).GetComponent<Camera>();
            overlay.cullingMask = (Config.One << UnityConfig.UiLayer) | (Config.One << fixableLayer);
            overlay.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
            baseData.cameraStack.Add(overlay);
            // S2a から停止用 Volume は使わない。部屋の通常の光用 Volume は Build Room が作る。
            AssetDatabase.DeleteAsset("Assets/Rendering/TimeStop.asset");
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var bootstrap = new GameObject("Bootstrap",typeof(RoomCameraRig),typeof(Bootstrap)).GetComponent<Bootstrap>();
            var rig = bootstrap.GetComponent<RoomCameraRig>(); rig.Configure(room,overlay);
            var textures = AssetDatabase.FindAssets("t:Texture2D",new[] { UnityConfig.ArtRoot.TrimEnd('/') })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).Where(t => t != null).ToArray();
            bootstrap.Configure(rig,shader,textures,heading,body);
            var dustShader = AssetDatabase.LoadAssetAtPath<Shader>(TimeStopSettings.DustShaderPath);
            if (dustShader == null) throw new InvalidOperationException("FrozenDust.shader が見つかりません。");
            bootstrap.ConfigureTimeStop(dustShader);
            bootstrap.ConfigureAudio(AssetDatabase.LoadAssetAtPath<AudioClip>(Sakuya.Unity.AudioSettings.TickPath));
            BuildRoomMenu.BuildFor(rig);
            EditorSceneManager.SaveScene(scene,UnityConfig.ScenePath); AssetDatabase.SaveAssets();
            Selection.activeGameObject = bootstrap.gameObject;
        }
        private static void EnsureFolder(string path)
        { if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder("Assets",Path.GetFileName(path)); }
        private static int EnsureFixableLayer()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[Config.Zero]);
            var layers = tags.FindProperty("layers");
            for (int i = Config.Zero; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == UnityConfig.FixableLayer) return i;
            for (int i = UnityConfig.FirstUserLayer; i < layers.arraySize; i++)
            {
                var entry = layers.GetArrayElementAtIndex(i); if (!string.IsNullOrEmpty(entry.stringValue)) continue;
                entry.stringValue = UnityConfig.FixableLayer; tags.ApplyModifiedProperties(); return i;
            }
            throw new InvalidOperationException("Fixable を追加できる空きレイヤーがありません。");
        }
    }
}
