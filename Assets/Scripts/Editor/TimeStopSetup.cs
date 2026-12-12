#nullable enable
using System;
using Sakuya.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace Sakuya.Editor
{
    internal static class TimeStopSetup
    {
        // Setup Scene / Build Room からのみ呼ぶ。レンダラーをコピーし、共有の元アセットは変更しない。
        public static void ConfigurePipelines()
        {
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var entries = quality.FindProperty("m_QualitySettings");
            for (int i = 0; i < entries.arraySize; i++)
                Configure(entries.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue as UniversalRenderPipelineAsset);
        }
        private static void Configure(UniversalRenderPipelineAsset? pipeline)
        {
            if (pipeline == null) return;
            var settings = new SerializedObject(pipeline);
            var list = settings.FindProperty("m_RendererDataList");
            for (int i = 0; i < list.arraySize; i++)
            {
                var slot = list.GetArrayElementAtIndex(i);
                var source = slot.objectReferenceValue as UniversalRendererData;
                if (source == null) continue;
                string path = "Assets/Rendering/TimeStop-" + pipeline.name + "-" + i + ".asset";
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (renderer == null)
                {
                    renderer = UnityEngine.Object.Instantiate(source);
                    renderer.name = "TimeStop-" + pipeline.name + "-" + i;
                    AssetDatabase.CreateAsset(renderer,path);
                }
                TimeStopRendererFeature? feature = null;
                foreach (var item in renderer.rendererFeatures)
                    if (item is TimeStopRendererFeature stop) { feature = stop; break; }
                if (feature == null)
                {
                    feature = ScriptableObject.CreateInstance<TimeStopRendererFeature>();
                    feature.name = "Time stop base image";
                    AssetDatabase.AddObjectToAsset(feature,renderer);
                    renderer.rendererFeatures.Add(feature);
                }
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(TimeStopSettings.ShaderPath);
                if (shader == null) throw new InvalidOperationException("TimeStop.shader が見つかりません。");
                feature.Configure(shader); feature.SetActive(true);
                // ドメイン再読み込み時の Feature 復元用 local ID も保存する。
                var rendererSettings = new SerializedObject(renderer);
                var map = rendererSettings.FindProperty("m_RendererFeatureMap");
                map.arraySize = renderer.rendererFeatures.Count;
                for (int index = 0; index < map.arraySize; index++)
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[index], out string _, out long localId))
                        map.GetArrayElementAtIndex(index).longValue = localId;
                rendererSettings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feature); renderer.SetDirty(); EditorUtility.SetDirty(renderer);
                slot.objectReferenceValue = renderer;
            }
            settings.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pipeline);
        }
    }
}
