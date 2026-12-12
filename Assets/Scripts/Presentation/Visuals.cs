#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public readonly struct Rgba
    {
        public readonly double R,G,B,A;
        public Rgba(double r,double g,double b,double a=1) {R=r;G=g;B=b;A=a;}
        public Rgba WithAlpha(double a) => new Rgba(R,G,B,a);
        public static Rgba Parse(string value)
        {
            if(value.StartsWith("rgba(")) { var parts=value.Substring(5,value.Length-6).Split(',');return new Rgba(double.Parse(parts[0],CultureInfo.InvariantCulture)/255,double.Parse(parts[1],CultureInfo.InvariantCulture)/255,double.Parse(parts[2],CultureInfo.InvariantCulture)/255,double.Parse(parts[3],CultureInfo.InvariantCulture)); }
            string h=value.TrimStart('#');if(h.Length==3) h=""+h[0]+h[0]+h[1]+h[1]+h[2]+h[2];
            return new Rgba(Convert.ToInt32(h.Substring(0,2),16)/255d,Convert.ToInt32(h.Substring(2,2),16)/255d,Convert.ToInt32(h.Substring(4,2),16)/255d);
        }
    }
    public readonly struct CircleVisual
    {
        public readonly Point Position;
        public readonly double Radius,Width;
        public readonly Rgba Color;
        public CircleVisual(Point p,double radius,double width,Rgba color) {Position=p;Radius=radius;Width=width;Color=color;}
    }
    public static class Visuals
    {
        public static Point Radial(TimedPoint p,double duration,double speed,double angle)
        {double d=(duration-p.Remaining)*speed;return new Point(p.X+Math.Cos(angle)*d,p.Y+Math.Sin(angle)*d);}
        public static CircleVisual StopRing(Effects e)
        {
            double p=1-e.Ring/Config.Fx.RingTime,start=e.PerfectRing?Config.Fx.Brink.RingWidthStart:Config.Fx.RingWidthStart,end=e.PerfectRing?Config.Fx.Brink.RingWidthEnd:Config.Fx.RingWidthEnd;
            return new CircleVisual(new Point(Config.Layout.Clock.X,Config.Layout.Clock.Y),Config.Fx.RingRadius*p,start+(end-start)*p,Rgba.Parse(Config.Fx.Gold).WithAlpha(Config.Fx.RingAlpha*(1-p)));
        }
        public static double FlashAlpha(Effects e) => Config.Fx.Brink.FlashAlpha*e.Flash/Config.Fx.Brink.FlashTime;
        public static double MessageScale(Effects e) => 1+(Config.Fx.Brink.MessageScale-1)*Math.Max(0,1-(Config.Fx.Brink.MessageTime-e.PerfectMessage)/Config.Fx.Brink.ShrinkTime);
        public static Point GainPosition(Effects e) => new Point(Config.Fx.GainX,Config.Fx.GainY-Config.Fx.GainRise*(1-e.GainRemaining/Config.Fx.GainTime));
        public static double ChandelierReturnY(TimedPoint p) => Config.Chandelier.Y+(p.Y-Config.Chandelier.Y)*p.Remaining/Config.Chandelier.ReturnTime;
        public static (List<Point[]> corners,Rgba color) Focus(SunTrouble sun,double now)
        {
            double side=Config.SunDraw.Focus.Start+(Config.SunDraw.Focus.End-Config.SunDraw.Focus.Start)*sun.Progress;
            var stage=Feedback.ImpactStage(Sun.TimeToImpact(sun));var color=Rgba.Parse(stage==Judge.Normal?Config.SunDraw.Focus.Color:Config.Fx.Brink.Red).WithAlpha(stage==Judge.Perfect?Feedback.BlinkAlpha(now):1);
            var corners=new List<Point[]>();foreach(int dx in new[]{-1,1}) foreach(int dy in new[]{-1,1})
            {double x=Config.SunDraw.Focus.X+dx*side*Config.Half,y=Config.SunDraw.Focus.Y+dy*side*Config.Half;corners.Add(new[]{new Point(x-dx*side*Config.SunDraw.Focus.Corner,y),new Point(x,y),new Point(x,y-dy*side*Config.SunDraw.Focus.Corner)});}
            return (corners,color);
        }
    }
}
