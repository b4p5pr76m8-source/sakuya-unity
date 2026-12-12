#nullable enable
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    internal static class UiRects
    {
        public static Rect Hud => UiFactory.R(Config.Layout.Hud.X,Config.Layout.Hud.Y,Config.Layout.Hud.Width,Config.Layout.Hud.Height);
        public static Rect Background => UiFactory.R(Config.Art.Background.X,Config.Art.Background.Y,Config.Art.Background.Width,Config.Art.Background.Height);
        public static Rect MoodFill => UiFactory.R(Config.HudDraw.Mood.X,Config.HudDraw.Mood.Y,Config.HudDraw.Mood.Width,Config.HudDraw.Mood.Height);
        public static Rect Mood => UiFactory.R(Config.Art.Mood.X,Config.Art.Mood.Y,Config.Art.Mood.Width,Config.Art.Mood.Height);
        public static Rect Score => UiFactory.R(Config.Art.Score.X,Config.Art.Score.Y,Config.Art.Score.Width,Config.Art.Score.Height);
        public static Rect Controls => UiFactory.R(Config.Art.Controls.X,Config.Art.Controls.Y,Config.Art.Controls.Width,Config.Art.Controls.Height);
        public static Rect Night => UiFactory.R(Config.Art.Night.X,Config.Art.Night.Y,Config.Art.Night.Width,Config.Art.Night.Height);
        public static Rect Groove => UiFactory.R(Config.ControlsDraw.Groove.X,Config.ControlsDraw.Groove.Y,Config.ControlsDraw.Groove.Width,Config.ControlsDraw.Groove.Height);
        public static Rect Watch => UiFactory.R(Config.Art.Watch.X,Config.Art.Watch.Y,Config.Art.Watch.Width,Config.Art.Watch.Height);
        public static Rect Combo => UiFactory.R(Config.Art.Combo.X,Config.Art.Combo.Y,Config.Art.Combo.Width,Config.Art.Combo.Height);
        public static Rect TitleBand => UiFactory.R(Config.Art.TitleBand.X,Config.Art.TitleBand.Y,Config.Art.TitleBand.Width,Config.Art.TitleBand.Height);
        public static Rect Result => UiFactory.R(Config.Art.Result.X,Config.Art.Result.Y,Config.Art.Result.Width,Config.Art.Result.Height);
        public static Rect ResultMistress => UiFactory.R(Config.Art.ResultMistress.X,Config.Art.ResultMistress.Y,Config.Art.ResultMistress.Width,Config.Art.ResultMistress.Height);
        public static Rect ResultLine => UiFactory.R(Config.Art.ResultLine.X,Config.Art.ResultLine.Y,Config.Art.ResultLine.Width,Config.Art.ResultLine.Height);
        public static Rect Start => UiFactory.R(Config.ScreenButtons.Start.X,Config.ScreenButtons.Start.Y,Config.ScreenButtons.Start.Width,Config.ScreenButtons.Start.Height);
        public static Rect Retry => UiFactory.R(Config.ScreenButtons.Retry.X,Config.ScreenButtons.Retry.Y,Config.ScreenButtons.Retry.Width,Config.ScreenButtons.Retry.Height);
        public static Rect Title => UiFactory.R(Config.ScreenButtons.Title.X,Config.ScreenButtons.Title.Y,Config.ScreenButtons.Title.Width,Config.ScreenButtons.Title.Height);
        public static Rect Screen => UiFactory.R(0,0,Config.VirtualWidth,Config.VirtualHeight);
    }
}
