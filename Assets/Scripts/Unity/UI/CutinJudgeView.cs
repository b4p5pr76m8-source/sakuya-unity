#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class CutinJudgeView
    {
        private sealed class Ribbon
        {
            public RectTransform Root=null!;
            public CanvasGroup Fade=null!;
            public double X,Y,Remaining,Duration;
        }
        private readonly UiFactory ui;
        private readonly RectTransform root,cutin,combo;
        private readonly TMPro.TextMeshProUGUI comboText;
        private readonly List<Ribbon> ribbons=new List<Ribbon>();
        private double comboRemaining;
        public CutinJudgeView(UiFactory ui,Transform parent)
        {
            this.ui=ui; root=ui.Group(parent,"Overlay",UiRects.Screen);
            combo=ui.Group(root,"Combo",UiRects.Combo);
            ui.Art(combo,"ui-combo",UiFactory.R(0,0,Config.Art.Combo.Width,Config.Art.Combo.Height));
            comboText=ui.Text(combo,"ComboLabel","",Config.Art.Combo.Width*Config.Half,Config.Art.Combo.Height*Config.Half,Config.Draw.LabelFontSize,isGold:true,width:Config.Art.Combo.Width);
            cutin=ui.Group(root,"Cutin",UiFactory.R(Config.Cutin.X,Config.Cutin.Y,0,0));
            cutin.localRotation=Quaternion.Euler(0,0,(float)-Config.Cutin.Angle);
            ui.Art(cutin,"cutin-band",UiFactory.Center(0,0,Config.Cutin.Width,Config.Cutin.Height));
            ui.Image(cutin,"TopBorder",UiFactory.R(-Config.Cutin.Width*Config.Half,-Config.Cutin.Height*Config.Half-Config.Cutin.Border*Config.Half,Config.Cutin.Width,Config.Cutin.Border),color:UiFactory.Color(Config.Cutin.Gold));
            double clipTop=Math.Min(-Config.Cutin.Height*Config.Half,Config.Cutin.FigureY-Config.Cutin.FigureHeight);
            var mask=ui.Group(cutin,"FigureClip",UiFactory.R(-Config.Cutin.Width*Config.Half,clipTop,Config.Cutin.Width,Config.Cutin.Height*Config.Half-clipTop));
            // ステンシルの Mask は斜めの帯と一緒に回転する。RectMask2D はここでは使わない。
            var maskImage=mask.gameObject.AddComponent<UnityEngine.UI.Image>(); maskImage.raycastTarget=false;
            mask.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=false;
            ui.Raw(mask,"sakuya-cutin",UiFactory.R(Config.Cutin.FigureX-Config.Cutin.FigureWidth*Config.Half+Config.Cutin.Width*Config.Half,
                Config.Cutin.FigureY-Config.Cutin.FigureHeight-clipTop,Config.Cutin.FigureWidth,Config.Cutin.FigureHeight));
            ui.Image(cutin,"BottomBorder",UiFactory.R(-Config.Cutin.Width*Config.Half,Config.Cutin.Height*Config.Half-Config.Cutin.Border*Config.Half,Config.Cutin.Width,Config.Cutin.Border),color:UiFactory.Color(Config.Cutin.Gold));
            ui.Text(cutin,"Spell",UnityConfig.CutinLabel,Config.Cutin.TextX,Config.Cutin.TextY,Config.Cutin.Font,isGold:true);
        }
        public void Observe(GameState before,GameState after,double dt)
        {
            if(before.Screen!=after.Screen && after.Screen==Sakuya.Game.Screen.Play)
            {
                foreach(var r in ribbons) UnityEngine.Object.Destroy(r.Root.gameObject);
                ribbons.Clear(); comboRemaining=0;
            }
            for(int i=ribbons.Count-Config.One;i>=0;i--)
            {
                var r=ribbons[i]; r.Remaining-=dt;
                if(r.Remaining<=0) { UnityEngine.Object.Destroy(r.Root.gameObject); ribbons.RemoveAt(i); }
            }
            comboRemaining=Math.Max(0,comboRemaining-dt);
            if(before.Screen!=Sakuya.Game.Screen.Play) return;
            foreach(var trouble in after.Troubles)
            {
                var previous=before.Troubles.FirstOrDefault(t=>t.Id==trouble.Id);
                if(trouble.Status!=TroubleStatus.Resolved || previous?.Status==TroubleStatus.Resolved) continue;
                Plate? last=null;
                if(trouble is DishTrouble dish)
                    last=dish.Plates.FirstOrDefault(p=>p.Status==PlateStatus.Saved && previous is DishTrouble old && old.Plates.FirstOrDefault(o=>o.Id==p.Id)?.Status!=PlateStatus.Saved)
                        ?? dish.Plates.FirstOrDefault(p=>p.Status==PlateStatus.Saved);
                var session=after.StopSession??before.StopSession;
                var resolved=session?.Resolved.FirstOrDefault(r=>r.TroubleId==trouble.Id);
                double impact=double.PositiveInfinity;
                if(session!=null && session.TimeToImpacts.TryGetValue(trouble.Id,out var time)) impact=time;
                Judge judge=resolved?.Judge??Scoring.JudgeImpact(impact);
                double x=last?.X??(trouble is MarisaTrouble m?m.X:trouble is ChandelierTrouble c?c.X:Config.Art.SunWarning.X);
                double y=(last?.Y??(trouble is MarisaTrouble m2?m2.Y:trouble is ChandelierTrouble c2?c2.Y:Config.Art.SunWarning.Y))-Config.Art.Ribbon.Offset;
                AddRibbon(judge,x,y);
            }
            if(after.Log.ComboCount>before.Log.ComboCount) { comboRemaining=Config.Fx.ComboTime; comboText.text=after.ScoreMessage??string.Empty; }
        }
        private void AddRibbon(Judge judge,double x,double y)
        {
            var rt=ui.Group(root,"Judge",UiFactory.R(x,y,0,0));
            double scale=judge==Judge.Perfect?Config.Fx.Brink.RibbonScale:Config.One;
            rt.localScale=Vector3.one*(float)scale;
            ui.Art(rt,judge==Judge.Perfect?"ui-ribbon-gold":judge==Judge.Shosha?"ui-ribbon-red":"ui-ribbon-cream",UiFactory.Center(0,0,Config.Art.Ribbon.Width,Config.Art.Ribbon.Height));
            ui.Text(rt,"JudgeLabel",judge==Judge.Perfect?"完璧":judge==Judge.Shosha?"瀟洒":"まあまあ",0,0,Config.Draw.LabelFontSize,true,Config.TextStyle.Ink,Config.Art.Ribbon.Width);
            double duration=judge==Judge.Perfect?Config.Fx.Brink.RibbonTime:Config.ScoreMessageTime;
            ribbons.Add(new Ribbon { Root=rt,Fade=rt.gameObject.AddComponent<CanvasGroup>(),X=x,Y=y,Remaining=duration,Duration=duration });
            // 判定とまとめ直しは HUD の上、カットインは常にいちばん上。
            combo.SetAsLastSibling(); cutin.SetAsLastSibling();
        }
        public void Render(GameState s)
        {
            root.gameObject.SetActive(s.Screen==Sakuya.Game.Screen.Play); if(!root.gameObject.activeSelf) return;
            combo.gameObject.SetActive(comboRemaining>0);
            foreach(var r in ribbons)
            {
                double fraction=r.Remaining/r.Duration;
                r.Root.anchoredPosition=new Vector2((float)r.X,(float)(-r.Y+Config.Art.Ribbon.Rise*(Config.One-fraction)));
                r.Fade.alpha=(float)fraction;
            }
            bool show=s.Mode==TimeMode.Stopped && s.StopElapsed<Config.CutinTime;
            cutin.gameObject.SetActive(show); if(!show) return;
            double time=s.StopElapsed;
            double offset=time<Config.Cutin.EnterTime?Config.Cutin.Travel*(Config.One-time/Config.Cutin.EnterTime)
                :time<Config.Cutin.ExitTime?-Config.Cutin.Drift*(time-Config.Cutin.EnterTime)/(Config.Cutin.ExitTime-Config.Cutin.EnterTime)
                :-Config.Cutin.Drift-Config.Cutin.Travel*(time-Config.Cutin.ExitTime)/(Config.CutinTime-Config.Cutin.ExitTime);
            cutin.anchoredPosition=new Vector2((float)(Config.Cutin.X+offset),(float)-Config.Cutin.Y);
        }
    }
}
