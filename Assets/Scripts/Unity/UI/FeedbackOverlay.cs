#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class FeedbackOverlay
    {
        private readonly RectTransform root;
        private readonly FeedbackGraphic graphic;
        private readonly TMPro.TextMeshProUGUI perfect,gain;
        private readonly CanvasGroup perfectFade,gainFade;
        public FeedbackOverlay(UiFactory ui,Transform parent)
        {
            root=ui.Group(parent,"Feedback",UiRects.Screen);
            var rect=ui.Group(root,"Rings flash and particles",UiRects.Screen);rect.gameObject.AddComponent<CanvasRenderer>();graphic=rect.gameObject.AddComponent<FeedbackGraphic>();graphic.raycastTarget=false;
            perfect=ui.Text(root,"Perfect stop","ギリギリ！",Config.Fx.Brink.MessageX,Config.Fx.Brink.MessageY,Config.Fx.Brink.MessageFont,true,width:Config.VirtualWidth,isGold:true);
            perfect.rectTransform.pivot=Vector2.one*(float)Config.Half;
            perfect.rectTransform.anchoredPosition=new Vector2((float)Config.Fx.Brink.MessageX,(float)-Config.Fx.Brink.MessageY);
            perfectFade=perfect.gameObject.AddComponent<CanvasGroup>();
            gain=ui.Text(root,"Score gain","",Config.Fx.GainX,Config.Fx.GainY,Config.Fx.GainFont,true,width:Config.Art.Score.Width,isGold:true);gainFade=gain.gameObject.AddComponent<CanvasGroup>();
            gain.rectTransform.pivot=Vector2.one*(float)Config.Half;
        }
        public void Render(GameState s,Effects e,double now)
        {
            root.gameObject.SetActive(s.Screen==Sakuya.Game.Screen.Play);graphic.Clear();
            if(s.Screen!=Sakuya.Game.Screen.Play) { graphic.Refresh();return; }
            Color gold=UiFactory.Color(Config.Fx.Gold);
            if(s.Mode==TimeMode.Stopped && s.Dash==null)
            {
                double remaining=Poses.PlanRemaining(s);var c=UiFactory.Color(remaining<=Config.StrokeDraw.WarningTime?Config.StrokeDraw.WarningColor:Config.StrokeDraw.Color);
                c.a=remaining<=Config.StrokeDraw.WarningTime && now*Config.StrokeDraw.BlinkHz%1<Config.Half?(float)Config.Half:1;
                graphic.Rectangle(RoomView.Rect(0,Config.StrokeDraw.BarY,Config.VirtualWidth*remaining/Config.StopPlanTime,Config.StrokeDraw.BarHeight),c);
            }
            if(e.Ring>0)
            {
                var ring=Visuals.StopRing(e);
                graphic.Circle(ring.Position.X,ring.Position.Y,ring.Radius,ring.Width,UiColor.From(ring.Color));
            }
            if(s.Mode!=TimeMode.Stopped && Feedback.PerfectTiming(s))
            { var c=UiFactory.Color(Config.Fx.Brink.Platinum);c.a=(float)Feedback.BlinkAlpha(now);graphic.Circle(Config.Layout.Clock.X+e.Offset(now,true),Config.Layout.Clock.Y,Config.Fx.Brink.ClockRadius,Config.Fx.Brink.ClockWidth,c); }
            foreach(var p in e.WindParticles)
            {
                var position=Visuals.Radial(p,Config.WindDraw.ParticleTime,Config.WindDraw.ParticleSpeed,p.Angle);var c=gold;c.a=(float)(p.Remaining/Config.WindDraw.ParticleTime);
                graphic.Circle(position.X,position.Y,Config.WindDraw.ParticleRadius,0,c);
            }
            if(e.Flash>0) { var c=Color.white;c.a=(float)Visuals.FlashAlpha(e);graphic.Rectangle(RoomView.Rect(0,0,Config.VirtualWidth,Config.VirtualHeight),c); }
            perfect.gameObject.SetActive(e.PerfectMessage>0);perfectFade.alpha=e.PerfectMessage>0?1:0;
            perfect.rectTransform.localScale=Vector3.one*(float)Visuals.MessageScale(e);
            gain.gameObject.SetActive(e.GainRemaining>0);gain.text="+"+e.Gain;gainFade.alpha=(float)(e.GainRemaining/Config.Fx.GainTime);
            var gainPoint=Visuals.GainPosition(e);
            gain.rectTransform.anchoredPosition=new Vector2((float)gainPoint.X,(float)-gainPoint.Y);
            graphic.Refresh();
        }
    }
}
