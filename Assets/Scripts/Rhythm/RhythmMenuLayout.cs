#nullable enable
using System;
namespace Sakuya.Rhythm
{
    // All inputs are in the same logical viewport coordinates, with y downwards.
    public readonly struct RhythmMenuLayout
    {
        public double Scale { get; }
        public double OriginX { get; }
        public double TopY { get; }
        public double BottomY { get; }
        private readonly double safeLeft, safeRight;
        public RhythmMenuLayout(double width, double height, double safeLeft, double safeRight)
        {
            if (width <= 0 || height <= 0 || safeLeft < 0 || safeRight > width || safeLeft > safeRight)
                throw new ArgumentOutOfRangeException(nameof(width));
            Scale = Math.Min(1,Math.Min(width/RhythmConfig.MenuWidth,height/RhythmConfig.MenuHeight));
            OriginX = (width-RhythmConfig.MenuWidth*Scale)/2;
            TopY = 0; BottomY = height-RhythmConfig.MenuHeight*Scale;
            this.safeLeft = safeLeft; this.safeRight = safeRight;
        }
        // Return design-space offsets. Move only the portion that crosses safe area + padding.
        public double LeftShift(double contentLeft) => Math.Max(0,
            (safeLeft+RhythmConfig.MenuSafePadding*Scale-OriginX)/Scale-contentLeft);
        public double RightShift(double contentRight) => Math.Min(0,
            (safeRight-RhythmConfig.MenuSafePadding*Scale-OriginX)/Scale-contentRight);
    }
}
