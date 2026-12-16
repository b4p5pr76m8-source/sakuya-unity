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
        private static RhythmArt LoadArt() => new RhythmArt
        {
            MeilingTrip = Load<Texture2D>(RhythmUnityConfig.MeilingTripPath),
            MeilingKungFu = Load<Texture2D>(RhythmUnityConfig.MeilingKungFuPath),
            MeilingBow = Load<Texture2D>(RhythmUnityConfig.MeilingBowPath),
            MeilingCutin = Load<Texture2D>(RhythmUnityConfig.MeilingCutinPath),
            MeilingCarry = Load<Texture2D>(RhythmUnityConfig.MeilingCarryPath),
            MeilingEmpty = Load<Texture2D>(RhythmUnityConfig.MeilingEmptyPath),
            MeilingCrushed = Load<Texture2D>(RhythmUnityConfig.MeilingCrushedPath),
            Sky = Load<Texture2D>(RhythmUnityConfig.SkyPath),
            SkyStopped = Load<Texture2D>(RhythmUnityConfig.SkyStoppedPath),
            Wall = Load<Texture2D>(RhythmUnityConfig.WallPath),
            CurtainLeft = Load<Texture2D>(RhythmUnityConfig.CurtainLeftPath),
            CurtainRight = Load<Texture2D>(RhythmUnityConfig.CurtainRightPath),
            CurtainLeftClosed = Load<Texture2D>(RhythmUnityConfig.CurtainLeftClosedPath),
            Chandelier = Load<Texture2D>(RhythmUnityConfig.ChandelierPath),
            Candelabra = Load<Texture2D>(RhythmUnityConfig.CandelabraPath),
            Floor = Load<Texture2D>(RhythmUnityConfig.FloorPath),
            Table = Load<Texture2D>(RhythmUnityConfig.TablePath),
            Chair = Load<Texture2D>(RhythmUnityConfig.ChairPath),
            RemiliaSit = Load<Texture2D>(RhythmUnityConfig.RemiliaSitPath),
            RemiliaEat = Load<Texture2D>(RhythmUnityConfig.RemiliaEatPath),
            RemiliaGrumpy = Load<Texture2D>(RhythmUnityConfig.RemiliaGrumpyPath),
            FairyWalk1 = Load<Texture2D>(RhythmUnityConfig.FairyWalk1Path),
            FairyWalk2 = Load<Texture2D>(RhythmUnityConfig.FairyWalk2Path),
            FoodSalad = Load<Texture2D>(RhythmUnityConfig.FoodSaladPath),
            FoodSoup = Load<Texture2D>(RhythmUnityConfig.FoodSoupPath),
            FoodSteak = Load<Texture2D>(RhythmUnityConfig.FoodSteakPath),
            FoodPudding = Load<Texture2D>(RhythmUnityConfig.FoodPuddingPath),
            SpillSalad = Load<Texture2D>(RhythmUnityConfig.SpillSaladPath),
            SpillSoup = Load<Texture2D>(RhythmUnityConfig.SpillSoupPath),
            SpillSteak = Load<Texture2D>(RhythmUnityConfig.SpillSteakPath),
            SpillPudding = Load<Texture2D>(RhythmUnityConfig.SpillPuddingPath),
            SakuyaThrow = Load<Texture2D>(RhythmUnityConfig.SakuyaThrowPath),
            KnifeFly = Load<Texture2D>(RhythmUnityConfig.KnifeFlyPath),
            SakuyaBow = Load<Texture2D>(RhythmUnityConfig.SakuyaBowPath),
            SakuyaServe = Load<Texture2D>(RhythmUnityConfig.SakuyaServePath),
            RemiliaYummy = Load<Texture2D>(RhythmUnityConfig.RemiliaYummyPath),
            FairyStumble = Load<Texture2D>(RhythmUnityConfig.FairyStumblePath),
            FairyFall = Load<Texture2D>(RhythmUnityConfig.FairyFallPath),
            CirnoBlow = Load<Texture2D>(RhythmUnityConfig.CirnoBlowPath),
            CirnoProud = Load<Texture2D>(RhythmUnityConfig.CirnoProudPath),
            CirnoShiver = Load<Texture2D>(RhythmUnityConfig.CirnoShiverPath),
            DaiyouseiWorry = Load<Texture2D>(RhythmUnityConfig.DaiyouseiWorryPath),
            DaiyouseiBow = Load<Texture2D>(RhythmUnityConfig.DaiyouseiBowPath),
            SakuyaDash = Load<Texture2D>(RhythmUnityConfig.SakuyaDashPath),
            SakuyaCatch = Load<Texture2D>(RhythmUnityConfig.SakuyaCatchPath),
            Frost = Load<Texture2D>(RhythmUnityConfig.FrostPath),
            PunishedCirno = Load<Texture2D>(RhythmUnityConfig.PunishedCirnoPath),
            Cutin = Load<Texture2D>(RhythmUnityConfig.CutinPath),
            Band = Load<Texture2D>(RhythmUnityConfig.BandPath),
            KeyVisual = Load<Texture2D>(RhythmUnityConfig.KeyVisualPath),
            SakuyaWink = Load<Texture2D>(RhythmUnityConfig.SakuyaWinkPath),
            HallBackground = Load<Texture2D>(RhythmUnityConfig.HallBackgroundPath),
            RemiliaBigNormal = Load<Texture2D>(RhythmUnityConfig.RemiliaBigNormalPath),
            RemiliaBigHappy = Load<Texture2D>(RhythmUnityConfig.RemiliaBigHappyPath),
            RemiliaBigPout = Load<Texture2D>(RhythmUnityConfig.RemiliaBigPoutPath),
            HudWatchGlow = Load<Texture2D>(RhythmUnityConfig.HudWatchGlowPath),
            HudWatchBody = Load<Texture2D>(RhythmUnityConfig.HudWatchBodyPath),
            HudWatchGloss = Load<Texture2D>(RhythmUnityConfig.HudWatchGlossPath),
            RemiliaFaceHappy = Load<Texture2D>(RhythmUnityConfig.RemiliaFaceHappyPath),
            RemiliaFacePout = Load<Texture2D>(RhythmUnityConfig.RemiliaFacePoutPath),
            RemiliaFaceNormal = Load<Texture2D>(RhythmUnityConfig.RemiliaFaceNormalPath),
            FingerTap = Load<Texture2D>(RhythmUnityConfig.FingerTapPath),
            FingerHold = Load<Texture2D>(RhythmUnityConfig.FingerHoldPath),
            HowToWatch = Load<Texture2D>(RhythmUnityConfig.HowToWatchPath),
            FrozenShader = Load<Shader>(RhythmUnityConfig.FrozenShaderPath)
        };
        public static void Build()
        {
            var menuFont = BuildFontsMenu.EnsureRhythmMenuFont();
            var largeHeadingFont = BuildFontsMenu.EnsureRhythmMenuLargeHeadingFont();
            ImportChapter1ArtMenu.Import();
            RhythmMusicImportSettings.ApplyAll();
            var music = Load<AudioClip>(RhythmUnityConfig.MusicPath);
            var titleMusic = Load<AudioClip>(RhythmUnityConfig.TitleMusicPath);
            var chart = Load<TextAsset>(RhythmUnityConfig.ChartPath);
            var secondMusic = Load<AudioClip>(RhythmUnityConfig.SecondMusicPath);
            var secondChart = Load<TextAsset>(RhythmUnityConfig.SecondChartPath);
            var secondErrors = Sakuya.Rhythm.ChartValidator.Validate(JsonUtility.FromJson<Sakuya.Rhythm.ChartData>(secondChart.text));
            if (secondErrors.Count > 0) throw new InvalidOperationException(string.Join("\n",secondErrors));
            var text = Load<TextAsset>(RhythmUnityConfig.TextPath);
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
            bootstrap.Configure(camera,music,titleMusic,chart,text,font,menuFont,largeHeadingFont,LoadArt());
            bootstrap.ConfigureSecondNight(secondMusic,secondChart);
            EditorSceneManager.SaveScene(scene,RhythmUnityConfig.ScenePath); AssetDatabase.SaveAssets();
            Selection.activeGameObject = bootstrap.gameObject;
            Debug.Log("Rhythm.unity を作成しました。Play でタイトルが表示されます。");
        }
    }
}
