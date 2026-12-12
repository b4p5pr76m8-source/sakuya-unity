#nullable enable
using System;
using Sakuya.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    public sealed class GameUi : IDisposable
    {
        private readonly GameObject root;
        private readonly RectTransform viewport;
        private readonly UiFactory ui;
        private readonly ClockFrameGraphic frame;
        private readonly HudView hud;
        private readonly ScreenViews screens;
        private readonly CutinJudgeView overlays;
        private double displayedScore, scoreStart, scoreTarget, scoreElapsed;
        public GameUi(Transform parent,Camera camera,Texture2D[] art,TMP_FontAsset heading,TMP_FontAsset body)
        {
            root=new GameObject("Game UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)) { layer=UnityConfig.UiLayer };
            root.transform.SetParent(parent,false);
            var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera;
            canvas.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1;
            canvas.planeDistance=UnityConfig.UiPlaneDistance; canvas.sortingOrder=UnityConfig.UiSortOrder;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2((float)Config.VirtualWidth,(float)Config.VirtualHeight);
            // Expand は黒帯を除いた 9:16 の領域と同じ倍率になる（縦長・横長の両方）。
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            ui=new UiFactory(art,heading,body);
            viewport=ui.Group(root.transform,"Virtual 360x640",UiRects.Screen);
            viewport.gameObject.AddComponent<RectMask2D>();
            var frameRect=ui.Group(viewport,"Stopped clock frame",UiRects.Screen);
            frameRect.gameObject.AddComponent<CanvasRenderer>(); frame=frameRect.gameObject.AddComponent<ClockFrameGraphic>(); frame.raycastTarget=false;
            frame.color=new Color(1,1,1,0);
            hud=new HudView(ui,viewport); screens=new ScreenViews(ui,viewport); overlays=new CutinJudgeView(ui,viewport);
        }
        public void Observe(GameState before,GameState after,double dt)
        {
            if(before.Screen!=after.Screen && after.Screen==Sakuya.Game.Screen.Play)
                displayedScore=scoreStart=scoreTarget=after.Score;
            if(after.Score!=scoreTarget) { scoreStart=displayedScore; scoreTarget=after.Score; scoreElapsed=0; }
            scoreElapsed=Math.Min(Config.Fx.ScoreTime,scoreElapsed+dt);
            displayedScore=scoreStart+(scoreTarget-scoreStart)*scoreElapsed/Config.Fx.ScoreTime;
            overlays.Observe(before,after,dt);
        }
        public void Render(GameState state,double now)
        {
            var bounds=((RectTransform)root.transform).rect;
            viewport.anchoredPosition=new Vector2((bounds.width-(float)Config.VirtualWidth)*(float)Config.Half,-(bounds.height-(float)Config.VirtualHeight)*(float)Config.Half);
            double score=Math.Floor(displayedScore+Config.Half);
            Color silver=TimeStopSettings.FrameColor; silver.a=TimeStopFx.Active?.FrameOpacity ?? 0;
            if(frame.color!=silver) frame.color=silver;
            hud.Render(state,score); screens.Render(state,now,score); overlays.Render(state);
        }
        public void Dispose() { UnityEngine.Object.Destroy(root); ui.Dispose(); }
    }
}
