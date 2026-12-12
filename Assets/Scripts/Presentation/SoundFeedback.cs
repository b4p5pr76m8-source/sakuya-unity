#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public enum SoundKind { Button, ResultSuccess, ResultFailure, Cutin, Stop, Resume, Perfect, Warning, Plate, Curtain, Fanfare, BundleTwo, BundleMany, WindClick, WindFull, Resolved, SunFailed, Broken, Pen, Dash, Barrier }
    public readonly struct SoundCue
    {
        public readonly SoundKind Kind;
        public readonly int PitchStep;
        public SoundCue(SoundKind kind,int pitchStep=0) { Kind=kind; PitchStep=pitchStep; }
    }
    // sound.ts observe の状態差分。音声デバイスから独立してテストする。
    public sealed class SoundFeedback
    {
        private int plateCount;
        private double penElapsed;
        public IReadOnlyList<SoundCue> Observe(GameState before,GameState after,double dt)
        {
            var cues=new List<SoundCue>();
            void Add(SoundKind kind,int pitch=0) => cues.Add(new SoundCue(kind,pitch));
            if(before.Screen!=after.Screen)
            {
                if(after.Screen==Screen.Play) plateCount=0;
                if(before.Screen==Screen.Title && after.Screen==Screen.Play || before.Screen==Screen.Result && (after.Screen==Screen.Play || after.Screen==Screen.Title)) Add(SoundKind.Button);
                if(after.Screen==Screen.Result && after.Result.HasValue) Add(after.Result==GameResult.Success?SoundKind.ResultSuccess:SoundKind.ResultFailure);
            }
            if(before.Screen!=Screen.Play) return cues;
            if(after.Gauge<before.Gauge && after.StrokePressId!=null)
            {
                penElapsed+=dt;
                if(penElapsed>=Config.StrokeSound.Interval) { penElapsed%=Config.StrokeSound.Interval; Add(SoundKind.Pen); }
            }
            else if(after.StrokePressId==null) penElapsed=0;
            if(before.Dash==null && after.Dash!=null) Add(SoundKind.Dash);
            if(after.BarrierHit!=null && !Nullable.Equals(after.BarrierHit,before.BarrierHit)) Add(SoundKind.Barrier);
            var e=Feedback.Events(before,after);
            if(e.Stopped) { plateCount=0; Add(SoundKind.Cutin); }
            if(e.PerfectStop) Add(SoundKind.Perfect);
            foreach(var _ in e.Warnings) Add(SoundKind.Warning);
            foreach(var _ in e.Plates) Add(SoundKind.Plate,plateCount++);
            foreach(var _ in e.Curtains) Add(SoundKind.Curtain);
            if(e.Gain>0)
            {
                var ids=new HashSet<string>(before.StopSession?.Resolved.Select(r=>r.TroubleId) ?? Enumerable.Empty<string>());
                foreach(var t in after.Troubles) if(t.Status==TroubleStatus.Resolved && before.Troubles.FirstOrDefault(p=>p.Id==t.Id)?.Status==TroubleStatus.Active) ids.Add(t.Id);
                Add(ids.Count==1?SoundKind.Fanfare:ids.Count==2?SoundKind.BundleTwo:SoundKind.BundleMany);
            }
            if(e.Resumed) plateCount=0;
            if(before.Mode!=TimeMode.Stopped && after.Mode==TimeMode.Stopped) Add(SoundKind.Stop);
            if(before.Mode==TimeMode.Stopped && after.Mode!=TimeMode.Stopped) Add(SoundKind.Resume);
            for(int i=0;i<e.WindClicks;i++)
            {
                double degrees=(Math.Floor(before.WindDegrees/Config.WindClickDegrees)+i+1)*Config.WindClickDegrees-before.WindDegrees;
                if(before.Gauge+degrees/Config.DegreesPerTurn*Config.WindPerTurn<Config.GaugeMax) Add(SoundKind.WindClick);
            }
            if(e.WindFull) Add(SoundKind.WindFull);
            foreach(var t in after.Troubles)
            {
                var previous=before.Troubles.FirstOrDefault(p=>p.Id==t.Id);
                if(t.Status==TroubleStatus.Resolved && previous?.Status!=TroubleStatus.Resolved) Add(SoundKind.Resolved);
                if(t is SunTrouble && t.Status==TroubleStatus.Failed && previous?.Status!=TroubleStatus.Failed) Add(SoundKind.SunFailed);
                if(t is DishTrouble dish && dish.Plates.Any(p=>p.Status==PlateStatus.Broken && !(previous is DishTrouble old && old.Plates.Any(o=>o.Id==p.Id && o.Status==PlateStatus.Broken)))) Add(SoundKind.Broken);
            }
            return cues;
        }
    }
}
