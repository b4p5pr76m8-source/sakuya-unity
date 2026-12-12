#nullable enable
using System.Globalization;
using Sakuya.Game;
using TMPro;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class ScreenViews
    {
        private readonly UiFactory ui;
        private readonly RectTransform title,result;
        private readonly TextMeshProUGUI heading,score,line;
        private readonly TextMeshProUGUI[] values;
        private readonly UnityEngine.UI.Image dim,mistress;
        private readonly UnityEngine.UI.RawImage sakuya;
        private readonly CanvasGroup retry,toTitle;
        public ScreenViews(UiFactory ui,Transform parent)
        {
            this.ui=ui;
            title=ui.Group(parent,"Title",UiRects.Screen);
            ui.Image(title,"Backing",UiRects.Screen,color:UiFactory.Color(Config.Fx.Panel));
            ui.Art(title,"title",UiRects.Background);
            var bandClear=UnityConfig.TitleBandFill; bandClear.a=0;
            ui.Gradient(title,"TitleShade",UiRects.TitleBand,bandClear,UnityConfig.TitleBandFill,true,true,darkOverlay:true);
            ui.Text(title,"Title",Config.Title,Config.Art.TitleCenter.X,Config.Art.TitleCenter.Y,Config.ScreenDraw.TitleFont,isGold:true);
            ui.Text(title,"Subtitle",Config.Subtitle,Config.Art.SubtitleCenter.X,Config.Art.SubtitleCenter.Y,Config.ScreenDraw.SubtitleFont,isGold:true);
            ui.Button(title,"Start",UiRects.Start,UnityConfig.StartLabel);
            Credit(title);
            result=ui.Group(parent,"Result",UiRects.Screen);
            ui.Image(result,"Backing",UiRects.Screen,color:UiFactory.Color(Config.Fx.Panel));
            ui.Art(result,"dawn",UiRects.Background);
            dim=ui.Image(result,"Dim",UiRects.Background,color:Color.black);
            ui.Art(result,"ui-result-panel",UiRects.Result);
            heading=ui.Text(result,"Heading","",Config.ScreenDraw.CenterX,Config.ScreenDraw.HeadingY,Config.ScreenDraw.HeadingFont,isGold:true);
            score=ui.Text(result,"Score","",Config.ScreenDraw.CenterX,Config.ScreenDraw.ScoreY,Config.ScreenDraw.ScoreFont,isGold:true);
            values=new TextMeshProUGUI[UnityConfig.ResultLabels.Length];
            for(int i=0;i<values.Length;i++)
            {
                double y=Config.ScreenDraw.RowY+i*Config.ScreenDraw.RowHeight;
                double width=Config.ScreenDraw.ValueX-Config.ScreenDraw.LabelX;
                var label=ui.Text(result,"RowLabel",UnityConfig.ResultLabels[i],0,0,Config.ScreenDraw.BodyFont,width:width,align:TextAlignmentOptions.MidlineLeft);
                UiFactory.Place(label.rectTransform,UiFactory.R(Config.ScreenDraw.LabelX,y-Config.ScreenDraw.BodyFont,width,Config.ScreenDraw.BodyFont*UnityConfig.TextBoxHeightFactor));
                values[i]=ui.Text(result,"RowValue","",0,0,Config.ScreenDraw.BodyFont,width:width,align:TextAlignmentOptions.MidlineRight);
                values[i].rectTransform.sizeDelta=label.rectTransform.sizeDelta;
                values[i].rectTransform.anchoredPosition=label.rectTransform.anchoredPosition;
            }
            mistress=ui.Art(result,"remilia-idle",UiRects.ResultMistress);
            var bubble=ui.Image(result,"SpeechBorder",UiRects.ResultLine,ui.RoundedBubble,UiFactory.Color(Config.Art.ResultLineBorder));
            double inset=Config.Art.ResultLineBorderWidth;
            ui.Image(bubble.transform,"SpeechFill",UiFactory.R(inset,inset,Config.Art.ResultLine.Width-inset*(Config.One+Config.One),Config.Art.ResultLine.Height-inset*(Config.One+Config.One)),ui.RoundedBubble,UiFactory.Color(Config.Art.ResultLineFill));
            line=ui.Text(result,"ResultLine","",Config.Art.ResultLineCenter.X,Config.Art.ResultLineCenter.Y,Config.ScreenDraw.LineFont,true,Config.Art.ResultLineInk,Config.Art.ResultLineWidth);
            UiFactory.Place(line.rectTransform,UiFactory.Center(Config.Art.ResultLineCenter.X,Config.Art.ResultLineCenter.Y,Config.Art.ResultLineWidth,Config.Art.ResultLine.Height));
            line.textWrappingMode=TextWrappingModes.Normal;
            line.richText=true;
            sakuya=ui.Raw(result,"sakuya-bow",UiFactory.R(0,0,0,0));
            retry=ui.Button(result,"Retry",UiRects.Retry,UnityConfig.RetryLabel);
            toTitle=ui.Button(result,"Title",UiRects.Title,UnityConfig.TitleLabel);
            Credit(result);
        }
        private void Credit(Transform parent) => ui.Text(parent,"Credit",UnityConfig.Credit,Config.Layout.Credit.X,Config.Layout.Credit.Y,Config.Draw.CreditFontSize);
        public void Render(GameState s,double now,double displayedScore)
        {
            title.gameObject.SetActive(s.Screen==Sakuya.Game.Screen.Title); result.gameObject.SetActive(s.Screen==Sakuya.Game.Screen.Result);
            if(!result.gameObject.activeSelf) return;
            bool success=s.Result==GameResult.Success;
            dim.color=new Color(0,0,0,UiColor.DarkOverlayAlpha(success?Config.Fx.ResultDim:Config.Fx.FailureDim));
            heading.text=success?UnityConfig.SuccessHeading:UnityConfig.FailureHeading;
            score.text=displayedScore.ToString(CultureInfo.InvariantCulture);
            values[0].text=s.Log.Judges[Judge.Perfect]+" 回"; values[1].text=s.Log.Judges[Judge.Shosha]+" 回";
            values[2].text=s.Log.Judges[Judge.Normal]+" 回"; values[3].text=s.Log.ComboCount+" 回";
            values[4].text=s.Log.BrokenDishes+" 枚"; values[5].text=s.Mood.ToString(CultureInfo.InvariantCulture);
            mistress.sprite=ui.Sprite(!success?"remilia-grumpy":s.Mood>=Config.ResultLineMood?"remilia-happy":"remilia-idle");
            line.text="<line-height="+Config.Art.ResultLineHeight.ToString(CultureInfo.InvariantCulture)+"px>「"+Lines.GetResultLine(s)+"」";
            var texture=ui.Texture(success?"sakuya-bow":"sakuya-sorry"); sakuya.texture=texture;
            double height=Config.Art.ResultSakuya.Height,width=height*texture.width/texture.height;
            UiFactory.Place(sakuya.rectTransform,UiFactory.R(Config.Art.ResultSakuya.X-width*Config.Half,Config.Art.ResultSakuya.Y-height,width,height));
            retry.alpha=toTitle.alpha=Screens.ResultInputEnabled(s,now)?Config.One:(float)Config.Half;
        }
    }
}
