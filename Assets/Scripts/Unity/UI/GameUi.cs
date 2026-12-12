#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    public sealed class GameUi : IDisposable
    {
        private readonly GameObject root;
        private readonly Canvas canvas;
        private readonly CanvasScaler scaler;
        private readonly Camera camera;
        private Rect pixelRect;
        private readonly RectTransform viewport;
        private readonly UiFactory ui;
        private readonly ClockFrameGraphic frame;
        private readonly HudView hud;
        private readonly ScreenViews screens;
        private readonly CutinJudgeView overlays;
        private readonly Effects effects;
        private readonly FeedbackOverlay feedback;
        internal PerformanceOverlay? Performance { get; }
        public GameUi(Transform parent,Camera camera,Texture2D[] art,TMP_FontAsset heading,TMP_FontAsset body,Effects effects)
        {
            this.effects=effects; this.camera=camera;
            root=new GameObject("Game UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)) { layer=UnityConfig.UiLayer };
            root.transform.SetParent(parent,false);
            canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera;
            canvas.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1;
            canvas.planeDistance=UnityConfig.UiPlaneDistance; canvas.sortingOrder=UnityConfig.UiSortOrder;
            scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referenceResolution=new Vector2((float)Config.VirtualWidth,(float)Config.VirtualHeight);

            ui=new UiFactory(art,heading,body);
            viewport=ui.Group(root.transform,"Virtual 360x640",UiRects.Screen);
            viewport.gameObject.AddComponent<RectMask2D>();
            var frameRect=ui.Group(viewport,"Stopped clock frame",UiRects.Screen);
            frameRect.gameObject.AddComponent<CanvasRenderer>(); frame=frameRect.gameObject.AddComponent<ClockFrameGraphic>(); frame.raycastTarget=false;
            frame.color=new Color(1,1,1,0);
            hud=new HudView(ui,viewport); screens=new ScreenViews(ui,viewport); feedback=new FeedbackOverlay(ui,viewport); overlays=new CutinJudgeView(ui,viewport,effects);
            if (PerformanceOverlay.ShouldCreate) Performance = new PerformanceOverlay(ui, viewport);
        }
        public void Render(GameState state,double now)
        {
            if(pixelRect!=camera.pixelRect)
            {
                pixelRect=camera.pixelRect;
                // CanvasScaler の画面全体の倍率ではなく、安全領域内のカメラに合わせる。
                scaler.scaleFactor=pixelRect.width/(float)Config.VirtualWidth;
                canvas.scaleFactor=scaler.scaleFactor;
                Canvas.ForceUpdateCanvases();
            }
            var bounds=((RectTransform)root.transform).rect;
            viewport.anchoredPosition=new Vector2((bounds.width-(float)Config.VirtualWidth)*(float)Config.Half,-(bounds.height-(float)Config.VirtualHeight)*(float)Config.Half);
            double score=Math.Floor(effects.DisplayedScore+Config.Half);
            Color silver=TimeStopSettings.FrameColor; silver.a=TimeStopFx.Active?.FrameOpacity ?? 0;
            if(frame.color!=silver) frame.color=silver;
            viewport.anchoredPosition+=Vector2.right*(float)effects.Offset(now);
            hud.Render(state,score,effects.Offset(now,true),now); feedback.Render(state,effects,now); screens.Render(state,now,score); overlays.Render(state);
        }
        public void Dispose() { UnityEngine.Object.Destroy(root); ui.Dispose(); }
    }
}
