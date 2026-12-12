#nullable enable
using System;
using System.Collections.Generic;

namespace Sakuya.Game
{
    public readonly struct PointerSample
    {
        public double Time { get; }
        public double X { get; }
        public double Y { get; }
        public int PointerId { get; }
        public Point Position => new Point(X, Y);
        public PointerSample(double time, double x, double y, int pointerId = Config.One)
        { Time = time; X = x; Y = y; PointerId = pointerId; }
    }
    public enum DragPhase { Start, Move, End }
    public enum SwipeDirection { Left, Right, Up, Down }
    public sealed class Drag
    {
        public int PressId { get; set; }
        public DragPhase Phase { get; set; }
        public double? Duration { get; set; }
        public Point Start { get; set; }
        public Point Position { get; set; }
        public bool Cancelled { get; set; }
        public Point Velocity { get; set; }
    }
    public sealed class Swipe
    {
        public int PressId { get; set; }
        public Point Start { get; set; }
        public Point End { get; set; }
        public SwipeDirection Direction { get; set; }
        public double Distance { get; set; }
        public double Duration { get; set; }
    }
    public sealed class GesturePointer
    {
        public Point Start { get; set; }
        public Point Position { get; set; }
    }
    public sealed class GestureFrame
    {
        public GesturePointer? Pointer { get; set; }
        public IReadOnlyList<Point> Taps { get; set; } = Array.Empty<Point>();
        public bool LongPress { get; set; }
        public IReadOnlyList<Drag> Drags { get; set; } = Array.Empty<Drag>();
        public IReadOnlyList<Swipe> Swipes { get; set; } = Array.Empty<Swipe>();
    }

    // gestures.ts。時刻は同じ単調増加時計の実秒。入力機器や Unity に依存しない。
    public sealed class GestureRecognizer
    {
        private PointerSample? start, current;
        private readonly List<PointerSample> samples = new List<PointerSample>();
        private bool moved;
        private int pressId;
        private List<Point> taps = new List<Point>();
        private List<Drag> drags = new List<Drag>();
        private List<Swipe> swipes = new List<Swipe>();
        public void Press(PointerSample sample)
        {
            if (start != null) return;
            pressId += Config.One;
            start = current = sample;
            samples.Clear(); samples.Add(sample); moved = false;
        }
        private Drag Event(DragPhase phase, Point position, bool cancelled = false, Point velocity = default, double? duration = null)
            => new Drag { PressId = pressId, Phase = phase, Start = start!.Value.Position,
                Position = position, Cancelled = cancelled, Velocity = velocity, Duration = duration };
        public void Move(PointerSample sample)
        {
            if (start == null || current == null || sample.PointerId != start.Value.PointerId) return;
            samples.Add(sample);
            double cutoff = sample.Time - Config.FlickSampleTime;
            while (samples.Count > Config.One && samples[Config.One].Time <= cutoff) samples.RemoveAt(Config.Zero);
            if (sample.X == current.Value.X && sample.Y == current.Value.Y) return;
            current = sample;
            if (!moved)
            {
                if (ViewMath.Distance(sample.Position, start.Value.Position) <= Config.TapSlop) return;
                drags.Add(Event(DragPhase.Start, start.Value.Position)); moved = true;
            }
            drags.Add(Event(DragPhase.Move, sample.Position));
        }
        public void Release(PointerSample sample)
        {
            if (start == null || sample.PointerId != start.Value.PointerId) return;
            Move(sample);
            var originPress = start.Value;
            double duration = Math.Max(Config.Zero, sample.Time - originPress.Time);
            if (moved)
            {
                var origin = samples.Count > Config.Zero ? samples[Config.Zero] : originPress;
                double elapsed = sample.Time - origin.Time;
                var velocity = elapsed > Config.Zero ? new Point((sample.X - origin.X) / elapsed, (sample.Y - origin.Y) / elapsed) : default;
                drags.Add(Event(DragPhase.End, sample.Position, velocity: velocity, duration: duration));
                double dx = sample.X - originPress.X, dy = sample.Y - originPress.Y;
                double distance = ViewMath.Distance(sample.Position, originPress.Position);
                if (distance > Config.Zero) swipes.Add(new Swipe { PressId = pressId, Start = originPress.Position,
                    End = sample.Position, Duration = duration, Distance = distance,
                    Direction = Math.Abs(dx) >= Math.Abs(dy) ? (dx < Config.Zero ? SwipeDirection.Left : SwipeDirection.Right)
                        : (dy < Config.Zero ? SwipeDirection.Up : SwipeDirection.Down) });
            }
            else if (duration < Config.LongPressSeconds) taps.Add(sample.Position);
            start = current = null; samples.Clear();
        }
        public void Cancel(int pointerId)
        {
            if (start == null || current == null || pointerId != start.Value.PointerId) return;
            if (moved) drags.Add(Event(DragPhase.End, current.Value.Position, cancelled: true));
            start = current = null; samples.Clear();
        }
        public void Reset()
        {
            start = current = null; samples.Clear(); taps = new List<Point>(); drags = new List<Drag>();
            swipes = new List<Swipe>(); moved = false;
        }
        public GestureFrame Read(double now)
        {
            var frame = new GestureFrame { Pointer = start != null && current != null
                ? new GesturePointer { Start = start.Value.Position, Position = current.Value.Position } : null,
                Taps = taps, Drags = drags, Swipes = swipes,
                LongPress = start != null && !moved && now - start.Value.Time >= Config.LongPressSeconds };
            taps = new List<Point>(); drags = new List<Drag>(); swipes = new List<Swipe>();
            return frame;
        }
    }
}
