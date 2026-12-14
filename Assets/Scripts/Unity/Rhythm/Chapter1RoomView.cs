#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class Chapter1RoomView
    {
        public RectTransform Outside { get; }
        public RectTransform FrostLayer { get; }
        public RectTransform CurtainLayer { get; }
        public RectTransform RemiliaLayer { get; }
        public RectTransform FairyLayer { get; }
        private readonly List<RawImage> fullLayers = new List<RawImage>();
        private readonly List<(RawImage center, RawImage left, RawImage right)> sideLayers =
            new List<(RawImage center, RawImage left, RawImage right)>();
        private readonly RawImage skyStopped;
        public Chapter1RoomView(Transform root, RhythmArt art, Material material)
        {
            Full(root,"Sky",art.Sky,material,true);
            skyStopped = Full(root,"SkyStopped",art.SkyStopped,material,true);
            Outside = Window(root,"OutsideWindow");
            Full(root,"Wall",art.Wall,material,true);
            FrostLayer = RhythmVisualUi.Layer(root,"WindowFrost");
            Full(root,"CurtainLeft",art.CurtainLeft,material);
            Full(root,"CurtainRight",art.CurtainRight,material);
            CurtainLayer = RhythmVisualUi.Layer(root,"ClosingCurtains");
            RhythmVisualUi.RawRect(root,"Chandelier",art.Chandelier,RhythmUnityConfig.ChandelierRect,material);
            RhythmVisualUi.RawRect(root,"Candelabra",art.Candelabra,RhythmUnityConfig.CandelabraRect,material);
            Full(root,"Floor",art.Floor,material,true);
            Full(root,"Chair",art.Chair,material);
            RemiliaLayer = RhythmVisualUi.Layer(root,"Remilia");
            Full(root,"Table",art.Table,material);
            FairyLayer = RhythmVisualUi.Layer(root,"FairiesAndPlates");
        }
        private RawImage Full(Transform parent, string name, Texture texture, Material material, bool extendSides = false)
        {
            var image = RhythmVisualUi.RawRect(parent,name,texture,new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),material);
            if (extendSides)
                sideLayers.Add((image,
                    RhythmVisualUi.RawRect(parent,name+"LeftEdge",texture,new Rect(),material),
                    RhythmVisualUi.RawRect(parent,name+"RightEdge",texture,new Rect(),material)));
            fullLayers.Add(image); return image;
        }
        public static RectTransform Window(Transform root, string name)
        {
            var mask = RhythmUiFactory.Rect(root,name,RhythmUnityConfig.WindowGlass);
            mask.gameObject.AddComponent<RectMask2D>(); return mask;
        }
        public void Fit(RhythmScreenSpace space)
        {
            foreach (var layer in fullLayers) space.FitBackground(layer);
            foreach (var sides in sideLayers)
            {
                var rect = sides.center.rectTransform;
                float extra = Mathf.Max(0,(rect.sizeDelta.x-RhythmUnityConfig.ScreenSize.x)/2);
                float top = rect.anchoredPosition.y;
                float height = rect.sizeDelta.y;
                Rect uv = sides.center.uvRect;
                // Keep the logical room (including its window openings) fixed. Outside it,
                // sample the centers of the edge texels explicitly, without out-of-range UVs.
                rect.anchoredPosition = new Vector2(0,top);
                rect.sizeDelta = new Vector2(RhythmUnityConfig.ScreenSize.x,height);
                sides.center.uvRect = new Rect(0,uv.y,1,uv.height);
                sides.left.rectTransform.anchoredPosition = new Vector2(-extra,top);
                sides.right.rectTransform.anchoredPosition = new Vector2(RhythmUnityConfig.ScreenSize.x,top);
                sides.left.rectTransform.sizeDelta = sides.right.rectTransform.sizeDelta = new Vector2(extra,height);
                float halfTexel = sides.center.texture.texelSize.x/2;
                sides.left.uvRect = new Rect(halfTexel,uv.y,0,uv.height);
                sides.right.uvRect = new Rect(1-halfTexel,uv.y,0,uv.height);
            }
        }
        public void Present(float frozen)
        {
            RhythmVisualUi.Alpha(skyStopped,frozen);
            foreach (var sides in sideLayers)
                if (sides.center == skyStopped)
                {
                    RhythmVisualUi.Alpha(sides.left,frozen);
                    RhythmVisualUi.Alpha(sides.right,frozen);
                }
        }
    }
}
