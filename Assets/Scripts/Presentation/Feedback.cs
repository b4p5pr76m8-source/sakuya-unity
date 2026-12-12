#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public readonly struct Shadow
    {
        public readonly string Color;
        public readonly double Alpha, Radius;
        public Rgba Tint => Rgba.Parse(Color).WithAlpha(Rgba.Parse(Color).A*Alpha);
        public Shadow(string color, double alpha, double radius) { Color=color; Alpha=alpha; Radius=radius; }
    }
    public sealed class FeedbackEvents
    {
        public bool Stopped, Resumed, PerfectStop, WindFull;
        public int WindClicks;
        public double Gain;
        public readonly List<Point> Plates=new List<Point>(), Curtains=new List<Point>();
        public readonly List<TroubleBase> Warnings=new List<TroubleBase>();
    }
    // reference/web/src/render/effects.ts: 表示の <= と採点の < を分ける。
    public static class Feedback
    {
        public static Judge ImpactStage(double impact) => impact<=Config.PerfectThreshold ? Judge.Perfect : impact<=Config.ShoshaThreshold ? Judge.Shosha : Judge.Normal;
        public static double Impact(TroubleBase t) => t is DishTrouble d ? Dish.TimeToImpact(d) : t is SunTrouble s ? Sun.TimeToImpact(s) : t is MarisaTrouble m ? Marisa.TimeToImpact(m) : t is ChandelierTrouble c ? Chandelier.TimeToImpact(c) : double.PositiveInfinity;
        public static bool PerfectTiming(GameState s) => s.Screen==Screen.Play && s.Troubles.Any(t=>t.Status==TroubleStatus.Active && ImpactStage(Impact(t))==Judge.Perfect);
        public static double BlinkAlpha(double now) => now*Config.Fx.Brink.BlinkHz%1<Config.Half ? Config.Fx.Brink.BlinkHigh : Config.Fx.Brink.BlinkLow;
        public static Shadow ShadowStyle(double impact,double now)
        {
            var stage=ImpactStage(impact);
            return new Shadow(stage==Judge.Perfect?Config.Fx.Brink.Red:stage==Judge.Shosha?Config.Fx.Brink.ShadowRed:Config.Fx.Brink.ShadowBlack,
                stage==Judge.Perfect?BlinkAlpha(now):1,stage==Judge.Perfect?Config.Fx.Brink.ShadowPerfectRadius:Config.Fx.Brink.ShadowRadius);
        }
        public static double PlatePitch(int step) => Math.Pow(2,Math.Min(Config.Sound.MaxPitchStep,Math.Max(0,step))/Config.Sound.Semitones);
        public static FeedbackEvents Events(GameState before,GameState after)
        {
            var e=new FeedbackEvents(); bool playing=before.Screen==Screen.Play && after.Screen==Screen.Play;
            e.Stopped=playing && before.Mode!=TimeMode.Stopped && after.Mode==TimeMode.Stopped;
            e.Resumed=playing && before.Mode==TimeMode.Stopped && after.Mode!=TimeMode.Stopped;
            if(playing) foreach(var t in after.Troubles)
            {
                var old=before.Troubles.FirstOrDefault(p=>p.Id==t.Id);
                if(t is DishTrouble d && old is DishTrouble previous)
                    foreach(var p in d.Plates) if(p.Status==PlateStatus.Saved && previous.Plates.FirstOrDefault(o=>o.Id==p.Id)?.Status==PlateStatus.Flying) e.Plates.Add(new Point(p.X,p.Y));
                if(t is SunTrouble && old?.Status==TroubleStatus.Active && t.Status==TroubleStatus.Resolved)
                    e.Curtains.Add(new Point(Config.Layout.Window.X+Config.Layout.Window.Width*Config.Half,Config.Layout.Window.Y+Config.Layout.Window.Height*Config.Half));
                if(t.Status==TroubleStatus.Warning && old?.Status!=TroubleStatus.Warning) e.Warnings.Add(t);
            }
            e.Gain=e.Resumed && before.StopSession!=null && (before.StopSession.Resolved.Count>0 || after.Troubles.Any(t=>t.Status==TroubleStatus.Resolved && before.Troubles.FirstOrDefault(o=>o.Id==t.Id)?.Status==TroubleStatus.Active)) ? Math.Max(0,after.Score-before.Score):0;
            e.PerfectStop=e.Stopped && PerfectTiming(before);
            e.WindClicks=playing?(int)Math.Max(0,Math.Floor(after.WindDegrees/Config.WindClickDegrees)-Math.Floor(before.WindDegrees/Config.WindClickDegrees)):0;
            e.WindFull=playing && before.Gauge<Config.GaugeMax && after.Gauge==Config.GaugeMax && after.WindDegrees>before.WindDegrees;
            return e;
        }
    }
}
