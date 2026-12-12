#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class CutinJudgeView
    {
        private sealed class Ribbon
        {
            public RectTransform Root=null!;
            public CanvasGroup Fade=null!;
            public Sakuya.Presentation.Ribbon Model=null!;
        }
        private readonly UiFactory ui;
        private readonly RectTransform root,cutin,combo;
        private readonly TMPro.TextMeshProUGUI comboText;
        private readonly List<Ribbon> ribbons=new List<Ribbon>();
        private readonly Effects effects;
        public CutinJudgeView(UiFactory ui,Transform parent,Effects effects)
        {
            this.effects=effects; this.ui=ui; root=ui.Group(parent,"Overlay",UiRects.Screen);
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
        private void AddRibbon(Sakuya.Presentation.Ribbon model)
        {
            Judge judge=model.Judge;
            var rt=ui.Group(root,"Judge",UiFactory.R(model.X,model.Y,0,0));
            double scale=model.Scale;
            rt.localScale=Vector3.one*(float)scale;
            ui.Art(rt,judge==Judge.Perfect?"ui-ribbon-gold":judge==Judge.Shosha?"ui-ribbon-red":"ui-ribbon-cream",UiFactory.Center(0,0,Config.Art.Ribbon.Width,Config.Art.Ribbon.Height));
            ui.Text(rt,"JudgeLabel",judge==Judge.Perfect?"完璧":judge==Judge.Shosha?"瀟洒":"まあまあ",0,0,Config.Draw.LabelFontSize,true,Config.TextStyle.Ink,Config.Art.Ribbon.Width);
            ribbons.Add(new Ribbon { Root=rt,Fade=rt.gameObject.AddComponent<CanvasGroup>(),Model=model });
            // 判定とまとめ直しは HUD の上、カットインは常にいちばん上。
            combo.SetAsLastSibling(); cutin.SetAsLastSibling();
        }
        public void Render(GameState s)
        {
            root.gameObject.SetActive(s.Screen==Sakuya.Game.Screen.Play); if(!root.gameObject.activeSelf) return;
            combo.gameObject.SetActive(effects.Combo>0);
            comboText.text=effects.ComboText;
            for(int i=ribbons.Count-1;i>=0;i--) if(!effects.Ribbons.Contains(ribbons[i].Model)) { UnityEngine.Object.Destroy(ribbons[i].Root.gameObject);ribbons.RemoveAt(i); }
            foreach(var model in effects.Ribbons) if(!ribbons.Any(r=>ReferenceEquals(r.Model,model))) AddRibbon(model);
            foreach(var r in ribbons)
            {
                r.Root.anchoredPosition=new Vector2((float)r.Model.X,(float)-r.Model.DrawY);
                r.Fade.alpha=(float)r.Model.Alpha;
            }
            bool show=s.Mode==TimeMode.Stopped && s.StopElapsed<Config.CutinTime;
            cutin.gameObject.SetActive(show); if(!show) return;
            double time=s.StopElapsed;
            double offset=Poses.CutinOffset(time);
            cutin.anchoredPosition=new Vector2((float)(Config.Cutin.X+offset),(float)-Config.Cutin.Y);
        }
    }
}
