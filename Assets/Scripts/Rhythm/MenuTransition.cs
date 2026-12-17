#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public enum MenuTransitionKind { ClockSweep, KnifeCut, Curtain, Fade }
    // One owner consumes the swap edge. Presentation samples are pure functions of elapsed time.
    public sealed class MenuTransition
    {
        public MenuTransitionKind Kind { get; private set; }
        public double Elapsed { get; private set; }
        public bool IsRunning { get; private set; }
        public bool BlocksInput => IsRunning;
        public bool Finished { get; private set; }
        private bool swapped, swapPending;
        public double Duration => Length(Kind);
        public double SwapAt => SwapTime(Kind);
        public bool Begin(MenuTransitionKind kind)
        {
            if (IsRunning) return false;
            if (kind < MenuTransitionKind.ClockSweep || kind > MenuTransitionKind.Fade) throw new ArgumentOutOfRangeException(nameof(kind));
            Kind = kind; Elapsed = 0; Finished = swapped = swapPending = false; IsRunning = true;
            return true;
        }
        public void Advance(double seconds)
        {
            if (!IsRunning) return;
            double next = Math.Min(Duration,AdvanceTime(Elapsed,seconds));
            // Present the exact swap pose for a frame (especially the fully opaque fade).
            // Discard the fractional remainder just as a stalled frame discards excess time.
            if (!swapped && next >= SwapAt) { Elapsed = SwapAt; swapped = swapPending = true; }
            else Elapsed = next;
            if (Elapsed >= Duration) { IsRunning = false; Finished = true; }
        }
        public bool TakeSwap()
        {
            bool result = swapPending; swapPending = false; return result;
        }
        public static double AdvanceTime(double elapsed,double seconds) =>
            elapsed+(double.IsNaN(seconds) || seconds <= 0 ? 0 : Math.Min(seconds,RhythmConfig.MenuAdvanceLimit));
        public static double Length(MenuTransitionKind kind) => kind == MenuTransitionKind.ClockSweep ? RhythmConfig.MenuClockSeconds :
            kind == MenuTransitionKind.KnifeCut ? RhythmConfig.MenuKnifeSeconds : kind == MenuTransitionKind.Curtain ? RhythmConfig.MenuCurtainSeconds : RhythmConfig.MenuFadeSeconds;
        public static double SwapTime(MenuTransitionKind kind) => kind == MenuTransitionKind.ClockSweep ? RhythmConfig.MenuClockSwapAt :
            kind == MenuTransitionKind.KnifeCut ? RhythmConfig.MenuKnifeSwapAt : kind == MenuTransitionKind.Curtain ? RhythmConfig.MenuCurtainSwapAt : RhythmConfig.MenuFadeSeconds/2;
        public static double Progress(double time,double start,double end) => Math.Max(0,Math.Min(1,(time-start)/(end-start)));
        public static double Smooth(double p) => p*p*(3-2*p);
        public static double ClockAngle(double time) => RhythmConfig.MenuFullTurn*Progress(time,RhythmConfig.MenuClockRevealAt,RhythmConfig.MenuClockSweepEnd);
        public static bool ClockEdgesVisible(double time) => time >= RhythmConfig.MenuClockRevealAt;
        public static double ClockEdgeOpacity(double time) => 1-Progress(time,RhythmConfig.MenuClockSweepEnd,RhythmConfig.MenuClockSeconds);
        // The loading screen covers the title before the swap; its watch turns once, then opens the next screen.
        public static double LoadingOpacity(double time) => Progress(time,0,RhythmConfig.MenuClockSwapAt);
        public static double WatchAngle(double time) => RhythmConfig.MenuFullTurn*Progress(time,RhythmConfig.MenuClockSwapAt,RhythmConfig.MenuClockRevealAt)+ClockAngle(time);
        public static double ClockEntrance(double time) => Smooth(Progress(time,RhythmConfig.MenuClockEnterAt,RhythmConfig.MenuClockSeconds));
        public static double KnifeProgress(double time) => Progress(time,RhythmConfig.MenuKnifeStart,RhythmConfig.MenuKnifeSwapAt);
        public static double KnifeX(double time) => RhythmConfig.MenuKnifeFromX+(RhythmConfig.MenuKnifeToX-RhythmConfig.MenuKnifeFromX)*KnifeProgress(time);
        public static double KnifeAngle => Math.Atan2(RhythmConfig.MenuKnifeToY-RhythmConfig.MenuKnifeFromY,RhythmConfig.MenuKnifeToX-RhythmConfig.MenuKnifeFromX)*RhythmConfig.MenuFullTurn/(2*Math.PI);
        public static double CutProgress(double time) => Smooth(Progress(time,RhythmConfig.MenuKnifeSwapAt,RhythmConfig.MenuKnifeExitAt));
        public static double CutOpacity(double time) => 1-CutProgress(time);
        public static double CutX(double time,bool upper) => CutProgress(time)*(upper ? RhythmConfig.MenuCutUpperX : RhythmConfig.MenuCutLowerX);
        public static double CutOffsetY(double time,bool upper) => CutProgress(time)*(upper ? RhythmConfig.MenuCutUpperY : RhythmConfig.MenuCutLowerY);
        public static double RowProgress(double time,int row) => Smooth(Progress(time,RhythmConfig.MenuStoryRowAt+row*RhythmConfig.MenuStoryRowStep,
            RhythmConfig.MenuStoryRowAt+row*RhythmConfig.MenuStoryRowStep+RhythmConfig.MenuStoryRowSeconds));
        public static double StoryButtons(double time) => Smooth(Progress(time,RhythmConfig.MenuStoryButtonsAt,RhythmConfig.MenuStoryButtonsEnd));
        public static double CurtainClosure(double time) => Smooth(Progress(time,RhythmConfig.MenuCurtainStart,RhythmConfig.MenuCurtainClosedAt))*
            (1-Smooth(Progress(time,RhythmConfig.MenuCurtainOpenAt,RhythmConfig.MenuCurtainSeconds)));
        public static double FadeOpacity(double time) => time <= RhythmConfig.MenuFadeSeconds/2 ? Progress(time,0,RhythmConfig.MenuFadeSeconds/2) :
            1-Progress(time,RhythmConfig.MenuFadeSeconds/2,RhythmConfig.MenuFadeSeconds);
        public static double FlashOpacity(MenuTransitionKind kind,double time) => 1-Progress(time,0,
            kind == MenuTransitionKind.KnifeCut ? RhythmConfig.MenuTileFlashSeconds : RhythmConfig.MenuButtonFlashSeconds);
    }
}
