#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    // The needle on the night selection. Dragging moves it, releasing snaps it to a playable night.
    public sealed class NightDial
    {
        private readonly bool[] playable;
        private readonly int first, last;
        private double target;
        private int refusing = -1;
        private bool changed;
        public double Position { get; private set; }
        public int Pointed { get; private set; }
        public bool IsDragging { get; private set; }
        public NightSelectionRow[] Rows { get; private set; }
        public double NeedleY { get; private set; }
        public double GhostNearY { get; private set; }
        public double GhostFarY { get; private set; }
        // Seconds since the pointed night last changed under the finger (infinite when it was set directly).
        public double SinceChange { get; private set; } = double.PositiveInfinity;
        public int RefusedNight { get; private set; } = -1;
        public double SinceRefused { get; private set; } = double.PositiveInfinity;
        public bool IsMoving => Position != target;
        public NightDial(IReadOnlyList<bool> nights)
        {
            playable = new bool[nights.Count]; first = -1; last = -1;
            for (int i = 0; i < playable.Length; i++)
            {
                playable[i] = nights[i];
                if (!nights[i]) continue;
                if (first < 0) first = i;
                last = i;
            }
            if (first < 0) throw new ArgumentException(nameof(nights));
            Rows = NightSelectionLayout.Rows(playable,first); Reset(first);
        }
        public void Reset(int night)
        {
            Position = target = Pointed = Nearest(night);
            IsDragging = changed = false; refusing = RefusedNight = -1;
            SinceChange = SinceRefused = double.PositiveInfinity;
            Layout(); GhostNearY = GhostFarY = NeedleY;
        }
        public void DragTo(double y)
        {
            if (double.IsNaN(y)) return;
            IsDragging = true;
            target = Limit(PositionAt(y));
            // The card that shakes is the one drawn under the finger, not the one the solver would reach.
            int night = 0;
            for (int i = 1; i < Rows.Length; i++)
                if (Math.Abs(Rows[i].Center-y) < Math.Abs(Rows[night].Center-y)) night = i;
            if (playable[night]) refusing = -1;
            else if (refusing != night) { refusing = RefusedNight = night; SinceRefused = 0; }
        }
        public void Release()
        {
            if (!IsDragging) return;
            IsDragging = false; refusing = -1; target = Nearest(target);
        }
        public void Advance(double seconds)
        {
            double dt = MenuTransition.AdvanceTime(0,seconds);
            SinceChange += dt; SinceRefused += dt;
            if (Position != target)
            {
                Position = Approach(Position,target,IsDragging ? RhythmConfig.DialFollowRate : RhythmConfig.DialSnapRate,dt);
                if (Math.Abs(Position-target) < RhythmConfig.DialSettled) Position = target;
                Layout();
                int now = Nearest(Position);
                if (now != Pointed) { Pointed = now; changed = true; SinceChange = 0; }
            }
            GhostNearY = Approach(GhostNearY,NeedleY,RhythmConfig.DialGhostNearRate,dt);
            GhostFarY = Approach(GhostFarY,NeedleY,RhythmConfig.DialGhostFarRate,dt);
        }
        // One click per change of the pointed night.
        public bool TakeChanged() { bool result = changed; changed = false; return result; }
        public double ShakeX(int night)
        {
            if (night != RefusedNight || SinceRefused >= RhythmConfig.DialShakeSeconds) return 0;
            double p = SinceRefused/RhythmConfig.DialShakeSeconds;
            return RhythmConfig.DialShakePixels*(1-p)*Math.Sin(2*Math.PI*RhythmConfig.DialShakeTurns*p);
        }
        // The rows resize as the needle moves, so solve for the position whose needle height is y.
        public double PositionAt(double y)
        {
            double low = 0, high = playable.Length-1;
            for (int i = 0; i < RhythmConfig.DialSolveSteps; i++)
            {
                double middle = (low+high)/2;
                if (NightSelectionLayout.NeedleY(NightSelectionLayout.Rows(playable,middle),middle) < y) low = middle; else high = middle;
            }
            return (low+high)/2;
        }
        private double Limit(double position)
        {
            double over = position > last ? position-last : position < first ? first-position : 0;
            if (over == 0) return position;
            double reach = RhythmConfig.DialLockedReach*(1-Math.Exp(-over/RhythmConfig.DialLockedSoftness));
            return position > last ? last+reach : first-reach;
        }
        private int Nearest(double position)
        {
            int best = first;
            for (int i = first+1; i <= last; i++)
                if (playable[i] && Math.Abs(i-position) < Math.Abs(best-position)) best = i;
            return best;
        }
        private static double Approach(double from,double to,double rate,double dt) => to+(from-to)*Math.Exp(-rate*dt);
        private void Layout()
        {
            Rows = NightSelectionLayout.Rows(playable,Position);
            NeedleY = NightSelectionLayout.NeedleY(Rows,Position);
        }
    }
}
