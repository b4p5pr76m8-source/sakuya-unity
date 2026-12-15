#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public readonly struct NightSelectionRow
    {
        public double Top { get; }
        public double Height { get; }
        public double Center => Top+Height/2;
        public double LargeScale => Math.Min(1,Height/RhythmConfig.MenuNightLargeHeight);
        public NightSelectionRow(double top,double height) { Top=top; Height=height; }
    }
    // Design coordinates (2340 x 1080), y down. The dial center is supplied by MenuDial.
    public static class NightSelectionLayout
    {
        public static double ArcX(double y,double centerX,double centerY) => centerX-Math.Sqrt(
            RhythmConfig.MenuNightRadius*RhythmConfig.MenuNightRadius-(y-centerY)*(y-centerY));
        public static NightSelectionRow[] Rows(IReadOnlyList<bool> playable)
        {
            if (playable.Count!=RhythmConfig.MenuNightCount) throw new ArgumentException(nameof(playable));
            double total=0;
            for(int i=0;i<playable.Count;i++) total+=playable[i] ? RhythmConfig.MenuNightLargeHeight : RhythmConfig.MenuNightSmallHeight;
            double scale=Math.Min(1,(RhythmConfig.MenuNightBottom-RhythmConfig.MenuNightTop-RhythmConfig.MenuNightFirstGap-
                (playable.Count-2)*RhythmConfig.MenuNightGap)/total);
            var rows=new NightSelectionRow[playable.Count]; double y=RhythmConfig.MenuNightTop;
            for(int i=0;i<rows.Length;i++)
            {
                double h=(playable[i] ? RhythmConfig.MenuNightLargeHeight : RhythmConfig.MenuNightSmallHeight)*scale;
                rows[i]=new NightSelectionRow(y,h);
                y+=h+(i==0 ? RhythmConfig.MenuNightFirstGap : RhythmConfig.MenuNightGap);
            }
            return rows;
        }
        public static double LeftX(double y,double cx,double cy,double inset) => ArcX(y,cx,cy)-RhythmConfig.MenuNightWidth+Math.Max(0,inset);
        public static double CenterX(NightSelectionRow row,double cx,double cy,double inset,double travelX = 0) =>
            ArcX(row.Center,cx,cy)-(RhythmConfig.MenuNightWidth-Math.Max(0,inset))/2+travelX;
        public static double ContourX(double y,double cx,double cy,double inset,double outward,bool left)
        {
            double radius=RhythmConfig.MenuNightRadius+(left ? outward : -outward);
            return cx-(left ? RhythmConfig.MenuNightWidth-Math.Max(0,inset) : 0)-Math.Sqrt(radius*radius-(y-cy)*(y-cy));
        }
        // Parallel curves use the true arc normal; corners sweep a circle around the original vertex.
        public static (double x,double y)[] GlowContour(NightSelectionRow row,double cx,double cy,double inset,
            double distance,int arcSegments,int cornerSegments)
        {
            var points=new List<(double x,double y)>();
            double top=row.Top, bottom=row.Top+row.Height, radius=RhythmConfig.MenuNightRadius;
            double RightNormal(double y) => Math.Asin(-(y-cy)/radius);
            void Corner(double y,bool left,double start,double end)
            {
                while(end<start) end+=2*Math.PI;
                double x=left ? LeftX(y,cx,cy,inset) : ArcX(y,cx,cy);
                for(int i=0;i<=cornerSegments;i++)
                {
                    double angle=start+(end-start)*i/cornerSegments;
                    points.Add((x+distance*Math.Cos(angle),y+distance*Math.Sin(angle)));
                }
            }
            void Side(bool left)
            {
                for(int i=1;i<arcSegments;i++)
                {
                    double y=left ? bottom-(bottom-top)*i/arcSegments : top+(bottom-top)*i/arcSegments;
                    double angle=RightNormal(y)+(left ? Math.PI : 0);
                    double x=left ? LeftX(y,cx,cy,inset) : ArcX(y,cx,cy);
                    points.Add((x+distance*Math.Cos(angle),y+distance*Math.Sin(angle)));
                }
            }
            Corner(top,false,-Math.PI/2,RightNormal(top)); Side(false);
            Corner(bottom,false,RightNormal(bottom),Math.PI/2);
            Corner(bottom,true,Math.PI/2,RightNormal(bottom)+Math.PI); Side(true);
            Corner(top,true,RightNormal(top)+Math.PI,3*Math.PI/2);
            return points.ToArray();
        }
        // A normalized Gaussian tail reaches zero smoothly at the finite rendering extent.
        public static double GlowFalloff(double distance,double extent,double sigma)
        {
            double d=Math.Max(0,Math.Min(distance,extent));
            double g=Math.Exp(-d*d/(2*sigma*sigma));
            // Keep the Gaussian intact until its last sigma, then taper its tail with zero endpoint slope.
            double t=Math.Max(0,Math.Min(1,(d-(extent-sigma))/sigma));
            return g*(1-t*t*(3-2*t));
        }
        public static bool Contains(double x,double y,NightSelectionRow row,double cx,double cy,double inset) =>
            y>=row.Top && y<=row.Top+row.Height && x>=LeftX(y,cx,cy,inset) && x<=ArcX(y,cx,cy);
        public static double TargetAngle(double y,double cx,double cy)
        {
            double a=Math.Atan2(ArcX(y,cx,cy)-cx,cy-y)*RhythmConfig.MenuFullTurn/(2*Math.PI);
            return a<0 ? a+RhythmConfig.MenuFullTurn : a;
        }
        // The last row also settles at 0.4s; stagger is included in that duration.
        public static double RowEntrance(double time,int row,bool fromTitle) => MenuTransition.Smooth(MenuTransition.Progress(time,
            (fromTitle ? RhythmConfig.MenuClockEnterAt : 0)+row*RhythmConfig.MenuNightRowStep,
            (fromTitle ? RhythmConfig.MenuClockEnterAt : 0)+RhythmConfig.MenuNightEnterSeconds));
        public static double NeedleStart(bool fromTitle) => fromTitle ? RhythmConfig.MenuNightNeedleTitleAt : 0;
        public static double NeedleAngle(double time,double target,bool fromTitle)
        {
            double p=MenuTransition.Progress(time,NeedleStart(fromTitle),NeedleStart(fromTitle)+RhythmConfig.MenuNightNeedleSeconds);
            return target*(1-Math.Pow(1-p,3));
        }
        public static double ArrivalFlash(double time,bool fromTitle)
        {
            double start=NeedleStart(fromTitle)+RhythmConfig.MenuNightNeedleSeconds;
            return time<start ? 0 : 1-MenuTransition.Progress(time,start,start+RhythmConfig.MenuNightArrivalSeconds);
        }
        public static double CutY(double x,double centerX,double centerY) => centerY+(x-centerX)*
            (RhythmConfig.MenuKnifeToY-RhythmConfig.MenuKnifeFromY)/(RhythmConfig.MenuKnifeToX-RhythmConfig.MenuKnifeFromX);
    }
}
