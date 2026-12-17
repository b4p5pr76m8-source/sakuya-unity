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
        // How strongly the needle points at this row: 0 = idle, 1 = selected.
        public double Weight { get; }
        public NightSelectionRow(double top,double height,double weight = 1) { Top=top; Height=height; Weight=weight; }
    }
    // Design coordinates (2340 x 1080), y down. The dial center is supplied by MenuDial.
    public static class NightSelectionLayout
    {
        public static double ArcX(double y,double centerX,double centerY) => centerX-Math.Sqrt(
            RhythmConfig.MenuNightRadius*RhythmConfig.MenuNightRadius-(y-centerY)*(y-centerY));
        public static double Weight(int row,double position) => Math.Max(0,1-Math.Abs(position-row));
        // position is the needle in row units: 0 = first night, 0.5 = halfway to the second.
        public static NightSelectionRow[] Rows(IReadOnlyList<bool> playable,double position)
        {
            if (playable.Count!=RhythmConfig.MenuNightCount) throw new ArgumentException(nameof(playable));
            double Full(int i)
            {
                double idle=playable[i] ? RhythmConfig.MenuNightIdleHeight : RhythmConfig.MenuNightLockedHeight;
                double large=playable[i] ? RhythmConfig.MenuNightSelectedHeight : RhythmConfig.MenuNightLockedSelectedHeight;
                return idle+(large-idle)*Weight(i,position);
            }
            double total=0, space=RhythmConfig.MenuNightBottom-RhythmConfig.MenuNightTop; int gaps=playable.Count-1;
            for(int i=0;i<playable.Count;i++) total+=Full(i);
            double scale=Math.Min(1,(space-gaps*RhythmConfig.MenuNightGapMin)/total);
            double gap=Math.Min(RhythmConfig.MenuNightGapMax,(space-total*scale)/gaps);
            var rows=new NightSelectionRow[playable.Count]; double y=RhythmConfig.MenuNightTop;
            for(int i=0;i<rows.Length;i++)
            {
                rows[i]=new NightSelectionRow(y,Full(i)*scale,Weight(i,position)); y+=rows[i].Height+gap;
            }
            return rows;
        }
        public static double NeedleY(IReadOnlyList<NightSelectionRow> rows,double position)
        {
            int i=Math.Max(0,Math.Min(rows.Count-2,(int)Math.Floor(position)));
            return rows[i].Center+(rows[i+1].Center-rows[i].Center)*(position-i);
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
