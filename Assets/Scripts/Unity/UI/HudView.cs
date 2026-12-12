#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    internal sealed class HudView
    {
        private readonly UiFactory ui;
        private readonly ClockHandView hand;
        private readonly RectTransform root,tip;
        private readonly UnityEngine.UI.Image mood,gauge,watch,faceBorder;
        private readonly RawImage night,face;
        private readonly TextMeshProUGUI score,hint,next;
        private readonly List<UnityEngine.UI.Image> markers=new List<UnityEngine.UI.Image>();
        private readonly RectTransform gear,clock;
        public HudView(UiFactory ui,Transform parent)
        {
            this.ui=ui; root=ui.Group(parent,"HUD",UiRects.Screen);
            ui.Image(root,"HudBacking",UiRects.Hud,color:UiColor.DarkOverlay(UnityConfig.HudFill));
            // 枠の内側も不透明なので、下地と棒は枠より後に描く。
            var moodGroup=ui.Group(root,"Quiet mood bar",UiRects.Screen);
            moodGroup.gameObject.AddComponent<CanvasGroup>().alpha=HandSettings.MoodOpacity;
            ui.Art(moodGroup,"ui-gauge",UiRects.Mood);
            ui.Image(moodGroup,"MoodTrack",UiRects.MoodFill,color:UiFactory.Color(Config.Colors.Clock));
            mood=ui.Image(moodGroup,"Mood",UiRects.MoodFill,color:UiFactory.Color(Config.Fx.Mood));
            ui.Art(root,"ui-score",UiRects.Score);
            score=ui.Text(root,"Score","",Config.HudDraw.Score.X,Config.HudDraw.Score.Y,Config.Draw.LabelFontSize,true,Config.TextStyle.Ink,Config.Art.Score.Width);
            ui.Art(root,"ui-controls",UiRects.Controls); ui.Art(root,"ui-night",UiRects.Night);
            night=ui.Gradient(root,"NightProgress",UiRects.Groove,UiFactory.Color(Config.ControlsDraw.NightStart),UiFactory.Color(Config.ControlsDraw.NightEnd));
            tip=ui.Image(root,"NightTip",UiFactory.Center(Config.ControlsDraw.Groove.X,Config.ControlsDraw.Groove.Y+Config.ControlsDraw.Groove.Height*Config.Half,
                Config.ControlsDraw.TipRadius*(Config.One+Config.One),Config.ControlsDraw.TipRadius*(Config.One+Config.One)),ui.Disc,UiFactory.Color(Config.ControlsDraw.Tip)).rectTransform;
            // 来客のマーカー数は順番によらずスケジュールから決まる。
            foreach(var arrival in Config.TroubleSchedule)
            {
                if(arrival.Kind!="visitor" && arrival.Kind!="reimu") continue;
                markers.Add(ui.Image(root,"Arrival",UiFactory.R(Config.ControlsDraw.Groove.X+Config.ControlsDraw.Groove.Width*Night.NightProgress(arrival.Time)-Config.ControlsDraw.MarkerHalfWidth,
                    Config.ControlsDraw.Groove.Y+Config.ControlsDraw.Groove.Height,Config.ControlsDraw.MarkerHalfWidth*(Config.One+Config.One),Config.ControlsDraw.MarkerHeight),ui.Triangle));
            }
            hint=ui.Text(root,"Hint","",Config.ControlsDraw.Hint.X,Config.ControlsDraw.Hint.Y,Config.Draw.LabelFontSize,width:Config.ControlsDraw.Hint.MaxWidth);
            double diameter=Config.ControlsDraw.Face.Radius*(Config.One+Config.One);
            faceBorder=ui.Image(root,"VisitorFaceBorder",UiFactory.Center(Config.ControlsDraw.Face.X,Config.ControlsDraw.Face.Y,diameter,diameter),ui.Disc,UiFactory.Color(Config.ControlsDraw.NightEnd));
            double inset=Config.ControlsDraw.Face.BorderWidth, inner=diameter-inset*(Config.One+Config.One);
            var mask=ui.Image(faceBorder.transform,"FaceMask",UiFactory.R(inset,inset,inner,inner),ui.Disc);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            face=ui.Raw(mask.transform,"reimu",UiFactory.R(0,0,inner,inner));
            next=ui.Text(root,"NextVisitor","",Config.ControlsDraw.Next.X,Config.ControlsDraw.Next.Y,Config.Draw.LabelFontSize,width:Config.ControlsDraw.Hint.MaxWidth,align:TextAlignmentOptions.MidlineLeft);
            UiFactory.Place(next.rectTransform,UiFactory.R(Config.ControlsDraw.Next.X,Config.ControlsDraw.Next.Y-Config.Draw.LabelFontSize,Config.ControlsDraw.Hint.MaxWidth,Config.Draw.LabelFontSize*UnityConfig.TextBoxHeightFactor));
            next.richText=true;
            clock=ui.Group(root,"Clock feedback",UiRects.Screen);
            watch=ui.Art(clock,"watch",UiRects.Watch);
            // 掌・袖 → 時計 → 指先 → ゲージ。操作用の円弧は最前面に保つ。
            hand=new ClockHandView(ui,clock,watch.transform);
            double radius=Config.Layout.Clock.GaugeRadius;
            gauge=ui.Image(clock,"GaugeArc",UiFactory.Center(Config.Layout.Clock.X,Config.Layout.Clock.Y,radius*(Config.One+Config.One),radius*(Config.One+Config.One)),ui.Ring);
            gauge.type=UnityEngine.UI.Image.Type.Filled; gauge.fillMethod=UnityEngine.UI.Image.FillMethod.Radial360;
            gauge.fillOrigin=(int)UnityEngine.UI.Image.Origin360.Top; gauge.fillClockwise=true;
            gear=ui.Group(clock,"WindingGear",UiFactory.R(Config.Layout.Clock.X,Config.Layout.Clock.Y,0,0));
            // 細い輪と 12 個の歯。回転の角度はロジックの WindDegrees を読む。
            double gr=Config.WindDraw.Radius;
            var ring=ui.Image(gear,"GearRing",UiFactory.Center(0,0,gr*(Config.One+Config.One),gr*(Config.One+Config.One)),ui.GearRing,UiFactory.Color(Config.Fx.Gold));
            for(int i=0;i<Config.WindDraw.Teeth;i++)
            {
                double angle=Config.FullCircle*i/Config.WindDraw.Teeth;
                double toothWidth=Config.FullCircle/Config.WindDraw.Teeth*Config.WindDraw.ToothWidth;
                var tooth=ui.Image(gear,"Tooth",UiFactory.Center(Math.Cos(angle)*(gr+Config.WindDraw.ToothDepth*Config.Half),Math.Sin(angle)*(gr+Config.WindDraw.ToothDepth*Config.Half),
                    Config.WindDraw.ToothDepth,gr*toothWidth*(Config.One+Config.One)),color:UiFactory.Color(Config.Fx.Gold));
                tooth.rectTransform.pivot=Vector2.one*(float)Config.Half;
                tooth.rectTransform.anchoredPosition=new Vector2((float)(Math.Cos(angle)*(gr+Config.WindDraw.ToothDepth*Config.Half)),(float)(-Math.Sin(angle)*(gr+Config.WindDraw.ToothDepth*Config.Half)));
                tooth.rectTransform.localRotation=Quaternion.Euler(0,0,(float)(-angle/Config.FullCircle*Config.DegreesPerTurn));
            }
            ui.Text(root,"Credit",UnityConfig.Credit,Config.Layout.Credit.X,Config.Layout.Credit.Y,Config.Draw.CreditFontSize);
        }
        public void Render(GameState s,double displayedScore,double clockOffset,double now)
        {
            root.gameObject.SetActive(s.Screen==Sakuya.Game.Screen.Play); if(!root.gameObject.activeSelf) return;
            score.text=displayedScore.ToString(System.Globalization.CultureInfo.InvariantCulture);
            mood.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,(float)(Config.HudDraw.Mood.Width*s.Mood/Config.MoodMax));
            float progress=(float)Night.NightProgress(s.WorldTime), width=(float)Config.ControlsDraw.Groove.Width*progress;
            night.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            night.uvRect=new Rect(0,0,progress,1);
            tip.anchoredPosition=new Vector2((float)Config.ControlsDraw.Groove.X+width-(float)Config.ControlsDraw.TipRadius,tip.anchoredPosition.y);
            var arrivals=Night.VisitorArrivals(s);
            for(int i=0;i<markers.Count;i++) markers[i].color=UiFactory.Color(arrivals[i].Time<=s.WorldTime?Config.ControlsDraw.MarkerPassed:Config.ControlsDraw.NightEnd);
            string? help=Scoring.GetHint(s); var visitor=Night.NextVisitor(s);
            bool showVisitor=help==null && visitor!=null;
            hint.gameObject.SetActive(!showVisitor); next.gameObject.SetActive(showVisitor); faceBorder.gameObject.SetActive(showVisitor);
            if(!showVisitor)
            {
                hint.text=help??UnityConfig.NoVisitors;
                // Canvas fillText(maxWidth) と同じ、1行の横方向だけを縮める。
                hint.rectTransform.localScale=Vector3.one;
                hint.ForceMeshUpdate(); float preferred=hint.preferredWidth;
                hint.rectTransform.pivot=Vector2.one*(float)Config.Half;
                hint.rectTransform.anchoredPosition=new Vector2((float)Config.ControlsDraw.Hint.X,(float)-Config.ControlsDraw.Hint.Y);
                hint.rectTransform.localScale=new Vector3(Mathf.Min(1,(float)Config.ControlsDraw.Hint.MaxWidth/Mathf.Max(1,preferred)),1,1);
            }
            else SetVisitor(visitor!.Value.Visitor);
            clock.anchoredPosition=Vector2.right*(float)clockOffset;
            hand.Render(s,now);
            bool stopped=s.Mode==TimeMode.Stopped;
            watch.sprite=stopped?ui.BlueWatch:s.Gauge<Config.GaugeMinToStop?ui.GrayWatch:ui.Sprite("watch");
            gauge.color=UiFactory.Color(stopped?Config.Fx.Blue:Config.Fx.Gold); gauge.fillAmount=(float)(s.Gauge/Config.GaugeMax);
            gear.gameObject.SetActive(!stopped && s.Wind!=null); gear.localRotation=Quaternion.Euler(0,0,(float)-s.WindDegrees);
        }
        private void SetVisitor(NightVisitor visitor)
        {
            string name,image; double x,y,r;
            switch(visitor)
            {
                case NightVisitor.Meiling: name=Config.ControlsDraw.Visitors.Meiling.Name; image=Config.ControlsDraw.Visitors.Meiling.Image; x=Config.ControlsDraw.Visitors.Meiling.X; y=Config.ControlsDraw.Visitors.Meiling.Y; r=Config.ControlsDraw.Visitors.Meiling.Radius; break;
                case NightVisitor.Flandre: name=Config.ControlsDraw.Visitors.Flandre.Name; image=Config.ControlsDraw.Visitors.Flandre.Image; x=Config.ControlsDraw.Visitors.Flandre.X; y=Config.ControlsDraw.Visitors.Flandre.Y; r=Config.ControlsDraw.Visitors.Flandre.Radius; break;
                case NightVisitor.Marisa: name=Config.ControlsDraw.Visitors.Marisa.Name; image=Config.ControlsDraw.Visitors.Marisa.Image; x=Config.ControlsDraw.Visitors.Marisa.X; y=Config.ControlsDraw.Visitors.Marisa.Y; r=Config.ControlsDraw.Visitors.Marisa.Radius; break;
                default: name=Config.ControlsDraw.Visitors.Reimu.Name; image=Config.ControlsDraw.Visitors.Reimu.Image; x=Config.ControlsDraw.Visitors.Reimu.X; y=Config.ControlsDraw.Visitors.Reimu.Y; r=Config.ControlsDraw.Visitors.Reimu.Radius; break;
            }
            next.text=UnityConfig.NextVisitor+"<color="+Config.Fx.Gold+">"+name+"</color>";
            var texture=ui.Texture(System.IO.Path.GetFileNameWithoutExtension(image)); face.texture=texture;
            double scale=Config.ControlsDraw.Face.Radius/(r*texture.width);
            double center=Config.ControlsDraw.Face.Radius-Config.ControlsDraw.Face.BorderWidth;
            UiFactory.Place(face.rectTransform,UiFactory.R(center-x*texture.width*scale,center-y*texture.width*scale,texture.width*scale,texture.height*scale));
        }
    }
}
