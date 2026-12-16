#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public enum RemiliaSeatPose { Normal, Pout, Eating, Happy }
    public enum RemiliaHudFace { Normal, Pout, Happy }
    public static class RemiliaHudPresentation
    {
        public static RemiliaHudFace Face(int mood,bool pinch,RemiliaSeatPose seat)
        {
            if (pinch || seat == RemiliaSeatPose.Pout) return RemiliaHudFace.Pout;
            if (seat == RemiliaSeatPose.Eating || seat == RemiliaSeatPose.Happy || mood >= RhythmConfig.HappyMood) return RemiliaHudFace.Happy;
            return RemiliaHudFace.Normal;
        }
        public static RemiliaSeatPose Seat(bool pinch,RemiliaSeatPose pose) =>
            pinch && pose != RemiliaSeatPose.Eating && pose != RemiliaSeatPose.Happy ? RemiliaSeatPose.Pout : pose;
    }
    public readonly struct PocketWatchFrame
    {
        public double Level { get; }
        public double Sway { get; }
        public double Burst { get; }
        public double BurstProgress { get; }
        public double Glow { get; }
        public double BurstScale => 1+BurstProgress*RhythmConfig.WatchBurstExpansion;
        public bool ChargeFlash { get; }
        public PocketWatchFrame(double level,double sway,double burst,double progress,double glow,bool chargeFlash = false)
        { Level = level; Sway = sway; Burst = burst; BurstProgress = progress; Glow = glow; ChargeFlash = chargeFlash; }
    }
    // Retarget from the currently displayed height, never from a frame delta. The caller
    // supplies the song clock; sampling the same time while paused gives the same frame.
    public sealed class PocketWatchPresentation
    {
        private double from, target, changedAt, duration, riseAt = double.NegativeInfinity;
        private double burstAt = double.NegativeInfinity, lastStop = double.NegativeInfinity;
        private double lastDrain = double.NegativeInfinity;
        public void Reset()
        {
            from = target = changedAt = duration = 0;
            riseAt = burstAt = lastStop = lastDrain = double.NegativeInfinity;
        }
        public static double Target(bool right,int streak,int combo) => right ? 1 : combo <= 0 ? 0 : Clamp((double)streak/combo);
        private static double Clamp(double value) => Math.Max(0,Math.Min(1,value));
        private double LevelAt(double time)
        {
            double t = duration <= 0 ? 1 : Clamp((time-changedAt)/duration);
            return from+(target-from)*t*t*(3-2*t);
        }
        public PocketWatchFrame Sample(double time,double beat,bool right,int streak,int combo,double stopTime,double chargeTime,double anticipation)
        {
            double next = Target(right,streak,combo);
            bool burst = stopTime > lastStop && time >= stopTime;
            if (burst)
            {
                // Preserve the full reservoir if the stop occurred between rendered frames.
                from = Math.Max(LevelAt(time),target); target = 0;
                changedAt = burstAt = stopTime; duration = RhythmConfig.WatchDrainSeconds;
                lastStop = stopTime;
            }
            if (next != target && !burst)
            {
                double current = LevelAt(time);
                bool rising = next > current;
                from = current; target = next; changedAt = time;
                duration = rising ? RhythmConfig.WatchRiseSeconds : RhythmConfig.WatchDrainSeconds;
                if (rising) riseAt = time;
            }
            double level = LevelAt(time);
            double sway = RhythmConfig.WatchIdleWave + RhythmConfig.WatchRiseWave*Clamp(1-(time-riseAt)/RhythmConfig.WatchSettleSeconds);
            // A brim-full face has no exposed waterline.
            sway *= Math.Sin(level*Math.PI);
            double progress = Clamp((time-burstAt)/RhythmConfig.WatchDrainSeconds);
            double pulse = (1+Math.Sin(beat*Math.PI*2/RhythmConfig.WatchGlowBeats))/2;
            double glow = right ? RhythmConfig.WatchGlowMinimum+(1-RhythmConfig.WatchGlowMinimum)*pulse : level*level;
            if (right) glow = Math.Min(1,glow+Clamp(anticipation)*(1-(beat-Math.Floor(beat))));
            bool flash = right && time >= chargeTime && time-chargeTime < RhythmConfig.WatchChargeFlashSeconds;
            if (flash) glow = 1;
            return new PocketWatchFrame(level,sway,1-progress,progress,glow,flash);
        }
        // Second-night adapter shares the existing liquid/burst animation without
        // advertising a combo-charge right or a charge-complete flash.
        public PocketWatchFrame Sample(double time,double beat,RhythmSession session)
        {
            if (session.Night.UsesComboCharge)
                return Sample(time,beat,session.HasTimeStopRight,session.ChargeStreak,session.ChargeCombo,
                    session.LastTimeStopTime,session.LastChargeTime,session.AnticipationProgress(time));
            if (session.LastWatchDrainTime > lastDrain && time >= session.LastWatchDrainTime)
            {
                from = LevelAt(session.LastWatchDrainTime); target = 0;
                changedAt = lastDrain = session.LastWatchDrainTime; duration = RhythmConfig.WatchDrainSeconds;
            }
            if (session.LastWatchBurstTime > lastStop && time >= session.LastWatchBurstTime)
            {
                from = target = 1; duration = 0;
            }
            // The kung-fu finale pops the same watch without stopping time.
            return Sample(time,beat,false,(int)System.Math.Round(session.WatchLevel*RhythmConfig.TowerNoteCount),
                RhythmConfig.TowerNoteCount,session.LastWatchBurstTime,double.NegativeInfinity,0);
        }
        // Logical y points up. Both water surfaces are clipped to the circle by the mesh.
        public static double Surface(double x,double time,PocketWatchFrame frame,bool rear = false)
        {
            double radius = RhythmConfig.WatchLiquidRadius;
            double baseY = -radius+radius*2*frame.Level;
            double wave = Math.Sin(x/radius*Math.PI+time*RhythmConfig.WatchWaveSpeed)*frame.Sway;
            return baseY+(rear ? RhythmConfig.WatchRearWaveOffset*Math.Sin(frame.Level*Math.PI)-wave : wave);
        }
        public static double ParticleY(int index,double time) => -RhythmConfig.WatchParticleTravel/2+
            ((time*RhythmConfig.WatchParticleSpeed+index*RhythmConfig.WatchParticleSpacing)%RhythmConfig.WatchParticleTravel+RhythmConfig.WatchParticleTravel)%RhythmConfig.WatchParticleTravel;
    }
}
