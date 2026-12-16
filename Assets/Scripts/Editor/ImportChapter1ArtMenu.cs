#nullable enable
using System;
using System.IO;
using System.Linq;
using Sakuya.Unity.Rhythm;
using UnityEditor;
using UnityEngine;
namespace Sakuya.Editor
{
    public static class ImportChapter1ArtMenu
    {
        private const string SourceFolder = "ArtReview/ch1/";
        // One manifest, shared by the standalone menu and scene setup.
        private static readonly string[] Files =
        {
            RhythmUnityConfig.MeilingCarryPath,
            RhythmUnityConfig.MeilingEmptyPath,
            RhythmUnityConfig.MeilingCrushedPath,
            RhythmUnityConfig.MeilingTripPath,
            RhythmUnityConfig.MeilingKungFuPath,
            RhythmUnityConfig.MeilingBowPath,
            RhythmUnityConfig.MeilingCutinPath,
            RhythmUnityConfig.SkyPath,
            RhythmUnityConfig.SkyStoppedPath,
            RhythmUnityConfig.WallPath,
            RhythmUnityConfig.CurtainLeftPath,
            RhythmUnityConfig.CurtainRightPath,
            RhythmUnityConfig.CurtainLeftClosedPath,
            RhythmUnityConfig.ChandelierPath,
            RhythmUnityConfig.CandelabraPath,
            RhythmUnityConfig.FloorPath,
            RhythmUnityConfig.TablePath,
            RhythmUnityConfig.ChairPath,
            RhythmUnityConfig.RemiliaSitPath,
            RhythmUnityConfig.RemiliaEatPath,
            RhythmUnityConfig.RemiliaGrumpyPath,
            RhythmUnityConfig.FairyWalk1Path,
            RhythmUnityConfig.FairyWalk2Path,
            RhythmUnityConfig.FoodSaladPath,
            RhythmUnityConfig.FoodSoupPath,
            RhythmUnityConfig.FoodSteakPath,
            RhythmUnityConfig.FoodPuddingPath,
            RhythmUnityConfig.SpillSaladPath,
            RhythmUnityConfig.SpillSoupPath,
            RhythmUnityConfig.SpillSteakPath,
            RhythmUnityConfig.SpillPuddingPath,
            RhythmUnityConfig.SakuyaThrowPath,
            RhythmUnityConfig.KnifeFlyPath,
            RhythmUnityConfig.SakuyaServePath,
            RhythmUnityConfig.SakuyaBowPath,
            RhythmUnityConfig.RemiliaYummyPath,
            RhythmUnityConfig.FairyStumblePath,
            RhythmUnityConfig.FairyFallPath,
            RhythmUnityConfig.CirnoBlowPath,
            RhythmUnityConfig.CirnoProudPath,
            RhythmUnityConfig.CirnoShiverPath,
            RhythmUnityConfig.DaiyouseiWorryPath,
            RhythmUnityConfig.DaiyouseiBowPath,
            RhythmUnityConfig.SakuyaDashPath,
            RhythmUnityConfig.SakuyaCatchPath,
            RhythmUnityConfig.FrostPath,
            RhythmUnityConfig.PunishedCirnoPath,
            RhythmUnityConfig.CutinPath,
            RhythmUnityConfig.BandPath,
            RhythmUnityConfig.KeyVisualPath,
            RhythmUnityConfig.SakuyaWinkPath,
            RhythmUnityConfig.RemiliaFaceNormalPath,
            RhythmUnityConfig.RemiliaFaceHappyPath,
            RhythmUnityConfig.RemiliaFacePoutPath,
            RhythmUnityConfig.HudWatchGlowPath,
            RhythmUnityConfig.HudWatchBodyPath,
            RhythmUnityConfig.HudWatchGlossPath,
            RhythmUnityConfig.RemiliaBigNormalPath,
            RhythmUnityConfig.RemiliaBigHappyPath,
            RhythmUnityConfig.RemiliaBigPoutPath,
            RhythmUnityConfig.FingerTapPath,
            RhythmUnityConfig.FingerHoldPath,
        };
        [MenuItem("Tools/Sakuya/Import Chapter 1 Art")]
        public static void Import()
        {
            string project = Path.GetDirectoryName(Application.dataPath)!;
            string Source(string destination) => Path.Combine(project,SourceFolder,
                destination.Substring(RhythmUnityConfig.Chapter1ArtFolder.Length));
            var missing = Files.Where(path => !File.Exists(Source(path))).Select(Source).ToArray();
            if (missing.Length != 0)
                throw new FileNotFoundException("Chapter 1 art is missing:\n" + string.Join("\n",missing));
            // Validate the entire manifest before writing anything.
            foreach (string path in Files)
            {
                string destination = Path.Combine(project,path);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(Source(path),destination,true);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                string relative = path.Substring(RhythmUnityConfig.Chapter1ArtFolder.Length);
                importer.maxTextureSize = relative.StartsWith("bg/",StringComparison.Ordinal) ||
                    relative.StartsWith("keyvisual/",StringComparison.Ordinal) ||
                    relative.StartsWith("cutin/",StringComparison.Ordinal) ||
                    relative.StartsWith("card/",StringComparison.Ordinal) ? 2048 : 1024;
                // Keep platform compression defaults/overrides untouched.
                importer.SaveAndReimport();
            }
            Debug.Log("Imported Chapter 1 art: " + Files.Length);
        }
    }
}
