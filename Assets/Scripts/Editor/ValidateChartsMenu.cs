#nullable enable
using System;
using System.IO;
using Sakuya.Rhythm;
using Sakuya.Unity.Rhythm;
using UnityEditor;
using UnityEngine;
namespace Sakuya.Editor
{
    public static class ValidateChartsMenu
    {
        [MenuItem("Tools/Sakuya/Validate Charts")]
        public static void Validate()
        {
            foreach (string path in Directory.GetFiles(RhythmUnityConfig.ChartFolder,"*.json"))
            {
                try
                {
                    var c = JsonUtility.FromJson<ChartData>(File.ReadAllText(path));
                    var errors = ChartValidator.Validate(c);
                    foreach (string error in errors) Debug.LogError(path+": "+error);
                    if (errors.Count == 0) Debug.Log(path+": 譜面 OK / "+c.events.Length+" 個（懐中時計 "+c.fevers.Length+" 個）");
                }
                catch (Exception error) { Debug.LogError(path+": "+error.Message); }
            }
        }
    }
}
