#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public class TimedPoint
    {
        public double X,Y,Remaining,Angle;
        public Point Position => new Point(X,Y);
        public TimedPoint(Point p,double remaining,double angle=0) { X=p.X;Y=p.Y;Remaining=remaining;Angle=angle; }
    }
    public sealed class Trail : TimedPoint
    {
        public DashPose Pose;
        public Trail(Point p,DashPose pose,double remaining):base(p,remaining) { Pose=pose; }
    }
    public sealed class Glide
    {
        public string PlateId=string.Empty;
        public Point Start,End;
        public double Remaining;
        public Point Position { get { double p=1-Remaining/Config.FlickGlideTime; return new Point(Start.X+(End.X-Start.X)*p,Start.Y+(End.Y-Start.Y)*p); } }
    }
    public sealed class Ribbon : TimedPoint
    {
        public Judge Judge;
        public double Duration => Judge==Judge.Perfect?Config.Fx.Brink.RibbonTime:Config.ScoreMessageTime;
        public double Scale => Judge==Judge.Perfect?Config.Fx.Brink.RibbonScale:1;
        public double Alpha => Remaining/Duration;
        public double DrawY => Y-Config.Art.Ribbon.Rise*(1-Alpha);
        public Ribbon(Point p,Judge judge):base(p,judge==Judge.Perfect?Config.Fx.Brink.RibbonTime:Config.ScoreMessageTime) { Judge=judge; }
    }
    public sealed class CaughtMarisa
    {
        public string Id=string.Empty;
        public double X,Y,Elapsed;
        public Point Position { get { double p=Math.Max(0,Elapsed-Config.Marisa.CaughtTime)*Config.MarisaSpeed/(Config.Marisa.EndX-X); return new Point(X+(Config.Marisa.EndX-X)*p,Y+(Config.Marisa.EndY-Y)*p); } }
    }
    public sealed class BarrierFade
    {
        public List<Barrier> Barriers=new List<Barrier>();
        public double Remaining;
    }
    // effects.ts の状態差分・実時間寿命。GameState とゲーム乱数は変更しない。
    public sealed class Effects
    {
        public readonly List<TimedPoint> ChandelierReturns=new List<TimedPoint>(), ChandelierBroken=new List<TimedPoint>(), BarrierSparks=new List<TimedPoint>(), DashSparks=new List<TimedPoint>(), Broken=new List<TimedPoint>(), WindParticles=new List<TimedPoint>(), Particles=new List<TimedPoint>();
        public readonly List<Trail> DashTrails=new List<Trail>();
        public readonly List<Glide> Glides=new List<Glide>();
        public readonly List<CaughtMarisa> CaughtMarisas=new List<CaughtMarisa>();
        public readonly List<Ribbon> Ribbons=new List<Ribbon>();
        public readonly AccidentParticles Accidents=new AccidentParticles();
        public readonly CharacterClocks CharacterClocks=new CharacterClocks();
        public readonly Punishments Punishments=new Punishments();
        public double PunishmentDuration { get; set; }
        public BarrierFade? ReimuFade;
        public double Shake,ClockShake,Hot,Happy,Combo,Monochrome,Ring,PerfectMessage,Flash,Gain,GainRemaining,DisplayedScore;
        public bool PerfectRing;
        public string ComboText=string.Empty;
        private double scoreStart,scoreTarget,scoreElapsed;
        private static void Age<T>(List<T> points,double dt) where T:TimedPoint { foreach(var p in points) p.Remaining-=dt; points.RemoveAll(p=>p.Remaining<=0); }
        private static double Decay(double value,double dt) => Math.Max(0,value-dt);
        public void Observe(GameState before,GameState after,GestureFrame input,double dt)
        {
            Accidents.Observe(before,after);
            Punishments.Observe(before,after,PunishmentDuration);
            if(before.Screen!=after.Screen || after.WorldTime<before.WorldTime) CharacterClocks.Clear();
            CharacterClocks.Elapsed("remilia","remilia-"+Remilia.RemiliaExpression(after),after.WorldTime);
            for(int i=0;i<after.Maids.Count;i++) CharacterClocks.Elapsed("maid-"+i,CharacterFrames.FairyArt(after,i),after.WorldTime);
            foreach(var t in after.Troubles.OfType<DishTrouble>())
                if(t.Source==DishSource.Meiling) CharacterClocks.Elapsed(t.Id,t.Status==TroubleStatus.Warning?"meiling-carry":"meiling-trip",after.WorldTime);
            Age(ChandelierReturns,dt); Age(ChandelierBroken,dt); Age(BarrierSparks,dt);
            if(ReimuFade!=null) { ReimuFade.Remaining-=dt; if(ReimuFade.Remaining<=0) ReimuFade=null; }
            if(before.ReimuRemaining>0 && after.ReimuRemaining==0) ReimuFade=new BarrierFade { Barriers=new List<Barrier>(before.Barriers),Remaining=Config.Reimu.FadeTime };
            if(after.BarrierHit.HasValue && (!before.BarrierHit.HasValue || !after.BarrierHit.Value.Equals(before.BarrierHit.Value))) BarrierSparks.Add(new TimedPoint(after.BarrierHit.Value,Config.Reimu.SparkTime));
            Age(DashSparks,dt); Age(DashTrails,dt);
            var dash=after.Dash??before.Dash; var source=after.Dash==null?before:after;
            if(dash!=null && source.Stroke.Count>0)
            {
                double elapsed=after.Dash?.Elapsed??dash.Duration,previous=before.Dash?.Elapsed??0;
                for(double tick=Math.Floor(previous/Config.SakuyaDraw.TrailInterval)+1;tick*Config.SakuyaDraw.TrailInterval<=elapsed;tick++)
                {
                    double time=tick*Config.SakuyaDraw.TrailInterval;
                    DashTrails.Add(new Trail(Stroke.StrokePosition(source.Stroke,time/dash.Duration),Poses.DashPose(source.Stroke,time,dash.Duration),Config.SakuyaDraw.TrailTime-(elapsed-time)));
                }
                for(double time=(Math.Floor(previous/Config.StrokeDraw.SparkInterval)+1)*Config.StrokeDraw.SparkInterval;time<=elapsed;time+=Config.StrokeDraw.SparkInterval)
                    for(int i=0;i<Config.StrokeDraw.SparkCount;i++) DashSparks.Add(new TimedPoint(Stroke.StrokePosition(source.Stroke,time/dash.Duration),Config.StrokeDraw.SparkTime-(elapsed-time),time/Config.StrokeDraw.SparkInterval+Config.FullCircle*i/Config.StrokeDraw.SparkCount));
            }
            DashTrails.RemoveAll(t=>t.Remaining<=0); DashSparks.RemoveAll(t=>t.Remaining<=0);
            var events=Feedback.Events(before,after);
            if(before.Screen!=after.Screen && after.Screen==Screen.Play)
            {
                Monochrome=Ring=Gain=GainRemaining=PerfectMessage=Flash=Shake=ClockShake=Hot=Happy=Combo=0; PerfectRing=false;
                WindParticles.Clear();Particles.Clear();DashSparks.Clear();DashTrails.Clear();ChandelierReturns.Clear();ChandelierBroken.Clear();BarrierSparks.Clear();ReimuFade=null;Broken.Clear();Ribbons.Clear();Glides.Clear();CaughtMarisas.Clear();
                DisplayedScore=scoreStart=scoreTarget=after.Score;scoreElapsed=0;
            }
            Monochrome=after.Mode==TimeMode.Stopped?Math.Min(1,Monochrome+Math.Min(dt,Math.Max(0,after.StopElapsed-Config.Cutin.ExitTime))/Config.Fx.StopFadeTime):Math.Max(0,Monochrome-dt/Config.Fx.ResumeFadeTime);
            Ring=Decay(Ring,dt);GainRemaining=Decay(GainRemaining,dt);PerfectMessage=Decay(PerfectMessage,dt);Flash=Decay(Flash,dt);Age(Particles,dt);Age(WindParticles,dt);
            for(int click=0;click<events.WindClicks;click++)
            {
                double angle=(Math.Floor(before.WindDegrees/Config.WindClickDegrees)+click+1)*Config.WindClickDegrees/Config.DegreesPerTurn*Config.FullCircle;
                for(int i=0;i<Config.WindDraw.ParticleCount;i++) WindParticles.Add(new TimedPoint(new Point(Config.Layout.Clock.X+Math.Cos(angle)*Config.Layout.Clock.Radius,Config.Layout.Clock.Y+Math.Sin(angle)*Config.Layout.Clock.Radius),Config.WindDraw.ParticleTime,angle+(i-Config.Half)*Config.WindDraw.ParticleSpread));
            }
            if(events.Stopped) { Ring=Config.Fx.RingTime;PerfectRing=events.PerfectStop; }
            if(after.Mode==TimeMode.Stopped && before.StopElapsed<Config.CutinTime && after.StopElapsed>=Config.CutinTime && PerfectRing) { PerfectMessage=Config.Fx.Brink.MessageTime;Flash=Config.Fx.Brink.FlashTime; }
            foreach(var p in events.Plates.Concat(events.Curtains)) Particles.Add(new TimedPoint(p,Config.Fx.ParticleTime));
            if(events.Gain>0) { Gain=events.Gain;GainRemaining=Config.Fx.GainTime; }
            if(after.Score!=scoreTarget) { scoreStart=DisplayedScore;scoreTarget=after.Score;scoreElapsed=0; }
            scoreElapsed=Math.Min(Config.Fx.ScoreTime,scoreElapsed+dt);DisplayedScore=scoreStart+(scoreTarget-scoreStart)*scoreElapsed/Config.Fx.ScoreTime;
            foreach(var m in CaughtMarisas) m.Elapsed+=dt;
            CaughtMarisas.RemoveAll(m=>m.Elapsed>=Config.Marisa.CaughtTime+(Config.Marisa.EndX-m.X)/Config.MarisaSpeed);
            foreach(var g in Glides) g.Remaining-=dt; Glides.RemoveAll(g=>g.Remaining<=0);
            Age(Broken,dt);Age(Ribbons,dt);Shake=Decay(Shake,dt);ClockShake=Decay(ClockShake,dt);Hot=Decay(Hot,dt);Happy=Decay(Happy,dt);Combo=Decay(Combo,dt);
            if(before.Screen!=Screen.Play) return;
            if(before.Mode!=TimeMode.Stopped && before.Gauge<Config.GaugeMinToStop && input.Taps.Any(p=>ViewMath.Distance(p,new Point(Config.Layout.Clock.X,Config.Layout.Clock.Y))<=Config.Layout.Clock.Radius)) ClockShake=Config.Fx.ClockTime;
            foreach(var t in after.Troubles)
            {
                var previous=before.Troubles.FirstOrDefault(p=>p.Id==t.Id);
                if(t is ChandelierTrouble c && t.Status!=previous?.Status)
                {
                    if(t.Status==TroubleStatus.Resolved) ChandelierReturns.Add(new TimedPoint(new Point(c.X,c.Y),Config.Chandelier.ReturnTime));
                    if(t.Status==TroubleStatus.Failed) ChandelierBroken.Add(new TimedPoint(new Point(c.X,c.Y),Config.Fx.BrokenTime));
                }
                if(t is MarisaTrouble m && t.Status==TroubleStatus.Resolved && previous?.Status==TroubleStatus.Active)
                {
                    CaughtMarisas.Add(new CaughtMarisa { Id=m.Id,X=m.X,Y=m.Y });
                    for(int i=0;i<Config.Marisa.RecoveredCount;i++) Glides.Add(new Glide { PlateId=$"{m.Id}-{i}",Start=new Point(m.X,m.Y),End=new Point(Config.Layout.Slots[i].X,Config.Layout.Slots[i].Y),Remaining=Config.FlickGlideTime });
                }
                if(t is SunTrouble && t.Status==TroubleStatus.Failed && previous?.Status!=TroubleStatus.Failed) Hot=Config.Fx.HotTime;
                if(t is DishTrouble d) foreach(var p in d.Plates)
                {
                    var old=(previous as DishTrouble)?.Plates.FirstOrDefault(o=>o.Id==p.Id);
                    if(old?.Status==PlateStatus.Flying && p.Status==PlateStatus.Saved && p.CaptureFrom.HasValue) Glides.Add(new Glide { PlateId=p.Id,Start=p.CaptureFrom.Value,End=new Point(p.X,p.Y),Remaining=Config.FlickGlideTime });
                    if(p.Status==PlateStatus.Broken && old?.Status!=PlateStatus.Broken) { Broken.Add(new TimedPoint(new Point(p.X,Config.Layout.FloorY),Config.Fx.BrokenTime));Shake=Config.Fx.ShakeTime; }
                }
                if(t.Status==TroubleStatus.Resolved && previous?.Status!=TroubleStatus.Resolved)
                {
                    var last=t is DishTrouble dish?dish.Plates.FirstOrDefault(p=>p.Status==PlateStatus.Saved && (previous as DishTrouble)?.Plates.FirstOrDefault(o=>o.Id==p.Id)?.Status!=PlateStatus.Saved)??dish.Plates.FirstOrDefault(p=>p.Status==PlateStatus.Saved):null;
                    var session=after.StopSession??before.StopSession; double impact=double.PositiveInfinity;
                    if(session!=null && session.TimeToImpacts.TryGetValue(t.Id,out var time)) impact=time;
                    Judge judge=session?.Resolved.FirstOrDefault(r=>r.TroubleId==t.Id)?.Judge??Scoring.JudgeImpact(impact);
                    double x=last?.X??(t is MarisaTrouble mt?mt.X:t is ChandelierTrouble ct?ct.X:Config.Art.SunWarning.X),y=last?.Y??(t is MarisaTrouble mt2?mt2.Y:t is ChandelierTrouble ct2?ct2.Y:Config.Art.SunWarning.Y);
                    Ribbons.Add(new Ribbon(new Point(x,y-Config.Art.Ribbon.Offset),judge));
                }
            }
            if(events.Resumed && before.StopSession!=null)
            {
                var resolved=new HashSet<string>(before.StopSession.Resolved.Select(r=>r.TroubleId));
                foreach(var t in after.Troubles) if(t.Status==TroubleStatus.Resolved && before.Troubles.FirstOrDefault(o=>o.Id==t.Id)?.Status==TroubleStatus.Active) resolved.Add(t.Id);
                if(resolved.Count>=Config.Fx.HappyCount) Happy=Config.Fx.HappyTime;
            }
            if(after.Log.ComboCount>before.Log.ComboCount) { Combo=Config.Fx.ComboTime;ComboText=after.ScoreMessage??string.Empty; }
        }
        public Point? GlidePosition(string id) => Glides.FirstOrDefault(g=>g.PlateId==id)?.Position;
        public double Offset(double now,bool clock=false) => Math.Sin(now*(clock?Config.Fx.ClockSpeed:Config.Fx.ShakeSpeed))*(clock?Config.Fx.ClockSize:Config.Fx.ShakeSize)*(clock?ClockShake:Shake)/(clock?Config.Fx.ClockTime:Config.Fx.ShakeTime);
        public double Jump() { double elapsed=Config.Fx.HotTime-Hot; return Hot>0 && elapsed<Config.Fx.JumpTime?Math.Sin(elapsed/Config.Fx.JumpTime*Config.FullCircle*Config.Half)*Config.Fx.JumpHeight:0; }
    }
}
