#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public readonly struct DashPose
    {
        public readonly string Frame;
        public readonly bool Flipped;
        public DashPose(string frame,bool flipped) { Frame=frame; Flipped=flipped; }
    }
    public readonly struct DrawRect
    {
        public readonly double X,Y,Width,Height;
        public DrawRect(double x,double y,double width,double height) { X=x;Y=y;Width=width;Height=height; }
    }
    public readonly struct DashVisual
    {
        public readonly DrawRect Rect;
        public readonly Point Position;
        public readonly DashPose Pose;
        public readonly double Alpha,FallbackRadius;
        public DashVisual(Point p,DashPose pose,double alpha) { Position=p;Rect=Poses.DashRect(p);Pose=pose;Alpha=alpha;FallbackRadius=Config.StrokeDraw.OrbRadius; }
    }
    public static class Poses
    {
        public static DashPose DashPose(IReadOnlyList<Point> points,double elapsed,double duration)
        {
            double remaining=Stroke.StrokeLength(points)*Math.Max(0,Math.Min(1,elapsed/duration)); bool flipped=false;
            for(int i=1;i<points.Count;i++)
            {
                var a=points[i-1]; var b=points[i]; double length=ViewMath.Distance(a,b); if(length==0) continue;
                if(b.X!=a.X) flipped=b.X<a.X;
                if(remaining<length) break;
                remaining-=length;
            }
            return new DashPose("sakuya-dash-"+((int)Math.Floor(Math.Max(0,elapsed)/Config.SakuyaDraw.FrameTime)%4+1),flipped);
        }
        public static DrawRect DashRect(Point p) => new DrawRect(p.X-Config.SakuyaDraw.Width*Config.Half,p.Y-Config.SakuyaDraw.Height*Config.Half,Config.SakuyaDraw.Width,Config.SakuyaDraw.Height);
        public static double TrailAlpha(double remaining) => Config.SakuyaDraw.TrailAlpha*remaining/Config.SakuyaDraw.TrailTime;
        public static double CutinOffset(double time) => time<Config.Cutin.EnterTime?Config.Cutin.Travel*(1-time/Config.Cutin.EnterTime):time<Config.Cutin.ExitTime?-Config.Cutin.Drift*(time-Config.Cutin.EnterTime)/(Config.Cutin.ExitTime-Config.Cutin.EnterTime):-Config.Cutin.Drift-Config.Cutin.Travel*(time-Config.Cutin.ExitTime)/(Config.CutinTime-Config.Cutin.ExitTime);
        public static double PlanRemaining(GameState s) => Math.Max(0,Config.StopPlanTime-Math.Max(0,s.StopElapsed-Config.CutinTime));
        public static List<Point> Visited(GameState s)
        {
            var result=new List<Point>(); if(s.Dash==null) return result;
            double length=0,total=Stroke.StrokeLength(s.Stroke),progress=s.Dash.Elapsed/s.Dash.Duration;
            for(int i=0;i<s.Stroke.Count;i++) { if(i>0) length+=ViewMath.Distance(s.Stroke[i],s.Stroke[i-1]); if(length>total*progress) break; result.Add(s.Stroke[i]); }
            result.Add(Stroke.StrokePosition(s.Stroke,progress)); return result;
        }
    }
    public static class CandelabraPose
    {
        public static List<DrawRect> Rects()
        {
            var result=new List<DrawRect>();
            foreach(var p in Config.Candelabra.Placements) { double w=p.Height*Config.Candelabra.SourceWidth/Config.Candelabra.SourceHeight; result.Add(new DrawRect(p.X-w*Config.Half,p.Y-p.Height,w,p.Height)); }
            return result;
        }
        public static List<(Point position,double radius)> Lights(double now,bool stopped,double monochrome)
        {
            var result=new List<(Point,double)>(); if(stopped || monochrome>0) return result;
            var rects=Rects(); int count=rects.Count*Config.Candelabra.Flames.Count;
            foreach(var r in rects) foreach(var f in Config.Candelabra.Flames)
            {
                int n=result.Count; double period=Config.Candelabra.Glow.MinPeriod+(Config.Candelabra.Glow.MaxPeriod-Config.Candelabra.Glow.MinPeriod)*n/(count-1);
                double wave=Math.Sin(Config.FullCircle*(now/period+n*Config.Candelabra.Glow.PhaseStep));
                result.Add((new Point(r.X+r.Width*f.X,r.Y+r.Height*f.Y),r.Height*Config.Candelabra.Glow.RadiusRatio*(1+Config.Candelabra.Glow.Amplitude*wave)));
            }
            return result;
        }
    }
}
