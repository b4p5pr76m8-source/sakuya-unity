#nullable enable
using System;
namespace Sakuya.Rhythm
{
    // Geometry in y-down design coordinates; renderer dimensions are supplied by Unity config.
    public static class TowerPresentation
    {
        public static double CenterY(double floor,double height,double canvas,double soleY) =>
            floor-(soleY/canvas-0.5)*height;
        public static (double x,double y) ImagePoint(double x,double y,double height,double canvas,
            double pointX,double pointY,bool flip) =>
            (x+(flip ? canvas/2-pointX : pointX-canvas/2)*height/canvas,y+(pointY-canvas/2)*height/canvas);
        public static (double x,double y) PlateBase(double x,double y,double height,double canvas,
            double palmX,double palmY,double forwardOffset,bool flip)
        {
            var palm=ImagePoint(x,y,height,canvas,palmX,palmY,flip);
            return (palm.x+(flip ? -forwardOffset : forwardOffset),palm.y);
        }
        public static (double x,double y) PlateOffset(int index,int count,double tilt,double maxShift,double gap)
        {
            double p = count <= 1 ? 0 : index/(double)(count-1);
            // Quadratic bend keeps the bottom on the palm and limits the top displacement.
            return (Math.Max(-1,Math.Min(1,tilt))*maxShift*p*p,-index*gap);
        }
        public static (double x,double y) ServeCenter(bool fromLeft) =>
            (MirrorX(RhythmConfig.TowerServeX,fromLeft),RhythmConfig.TowerServeY);
        private static double MirrorX(double x,bool fromLeft) => fromLeft ? x : RhythmConfig.ScreenWidth-x;

        // Top-left of the complete caption box, including a margin for its strokes/shadow.
        public static (double x,double y) CallPosition(double x,double centerY,double characterSize,
            bool fromLeft,double width,double height,double margin)
        {
            double half=characterSize/2, gap=RhythmConfig.TowerCaptionGap;
            double desired=fromLeft ? x-half-gap-width : x+half+gap;
            double left=Clamp(desired,margin,RhythmConfig.ScreenWidth-margin-width);
            // Near an edge there is insufficient room behind the hair: lift above the hat.
            double top=left < x+half+gap && left+width > x-half-gap
                ? Math.Min(RhythmConfig.TowerCallTop,centerY-half-gap-height) : RhythmConfig.TowerCallTop;
            return (left,Clamp(top,margin,RhythmConfig.ScreenHeight-margin-height));
        }
        public static (double x,double y) CrashCallPosition(double x,double rubbleSize,double canvas,
            bool fromLeft,double width,double height,double margin)
        {
            double leftEdge=x+(RhythmConfig.TowerRubblePlateLeft-canvas/2)*rubbleSize/canvas;
            double rightEdge=x+(RhythmConfig.TowerRubblePlateRight-canvas/2)*rubbleSize/canvas;
            double left=leftEdge-RhythmConfig.TowerCaptionGap-width;
            double right=rightEdge+RhythmConfig.TowerCaptionGap;
            bool leftFits=left>=margin, rightFits=right+width<=RhythmConfig.ScreenWidth-margin;
            double result=(fromLeft && leftFits || !rightFits) ? left : right;
            // Below every tower note's fully expanded miss ring, beside the embedded plate stack.
            return (result,Clamp(RhythmConfig.TowerCrashCallTop,margin,RhythmConfig.ScreenHeight-margin-height));
        }
        public static (double x,double y) ShardPosition(double x,int index,double size,double angle,double margin,
            double rubbleY,double rubbleSize,double canvas)
        {
            double radians=angle*Math.PI/180;
            double extent=size/2*(Math.Abs(Math.Cos(radians))+Math.Abs(Math.Sin(radians)));
            double dx=index==0 ? RhythmConfig.TowerShardLeftX : index==1 ? RhythmConfig.TowerShardFeetX : RhythmConfig.TowerShardRightX;
            double y=index==0 ? RhythmConfig.TowerShardLeftY : index==1 ? RhythmConfig.TowerShardFeetY : RhythmConfig.TowerShardRightY;
            double shardX=Clamp(x+dx,margin+extent,RhythmConfig.ScreenWidth-margin-extent);
            double faceLeft=x+(RhythmConfig.TowerRubbleFaceLeft-canvas/2)*rubbleSize/canvas;
            double faceRight=x+(RhythmConfig.TowerRubbleFaceRight-canvas/2)*rubbleSize/canvas;
            double faceTop=rubbleY+(RhythmConfig.TowerRubbleFaceTop-canvas/2)*rubbleSize/canvas;
            // At the left screen edge the flank shard cannot fit beside the face.
            // Raise it above the face rather than pushing it across her eyes.
            if (shardX+extent>faceLeft && shardX-extent<faceRight)
                y=Math.Min(y,faceTop-RhythmConfig.TowerCaptionGap-extent);
            return (shardX,Clamp(y,margin+extent,RhythmConfig.ScreenHeight-margin-extent));
        }
        private static double Clamp(double value,double min,double max) => Math.Max(min,Math.Min(max,value));
        public static double CollapseCenter(double x,double min,double max) => Math.Max(min,Math.Min(max,x));
    }
}
