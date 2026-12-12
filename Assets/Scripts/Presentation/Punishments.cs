#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public sealed class PunishedActor
    {
        public string Id=string.Empty, Art=string.Empty;
        public int? MaidIndex;
        public double X,Y,Width,Height,ExitX,Elapsed;
        public bool Flip,Started;
        public double Delay => Art=="marisa-punished"?Config.Marisa.CaughtTime:0;
        public double ExitDuration => Art=="aya-punished"?0:Art=="meiling-punished"?Config.Meiling.FadeTime:
            Art=="fairy-punished"?Math.Abs(ExitX-X)/Config.MaidFlySpeed:
            Art=="flandre-punished"?Math.Abs(ExitX-X)*Config.Flan.ExitTime/Math.Abs(Config.Flan.EndX-Config.Flan.TargetX):
            (Config.Marisa.EndX-X)/Config.MarisaSpeed;
        public bool IsPunished(double duration) => Started && Elapsed>=Delay && Elapsed<Delay+duration;
        public double ExitElapsed(double duration) => Math.Max(0,Elapsed-Delay-duration);
        public Point Position(double duration)
        {
            double p=ExitDuration>0?Math.Min(1,ExitElapsed(duration)/ExitDuration):0;
            return new Point(X+(ExitX-X)*p,Art=="marisa-punished"?Y+(Config.Marisa.EndY-Y)*p:Y);
        }
    }
    // Snapshots survive resolution/removal. Only transitions during this stop qualify.
    public sealed class Punishments
    {
        public readonly List<PunishedActor> Actors=new List<PunishedActor>();
        private readonly HashSet<string> seen=new HashSet<string>();
        private readonly Dictionary<string,PunishedActor> snapshots=new Dictionary<string,PunishedActor>();
        public void Observe(GameState before,GameState after,double duration)
        {
            if(after.Screen!=Screen.Play || before.Screen!=Screen.Play || after.WorldTime<before.WorldTime)
            { Actors.Clear();seen.Clear();snapshots.Clear();return; }
            double dt=Math.Max(0,after.WorldTime-before.WorldTime);
            foreach(var actor in Actors) if(actor.Started) actor.Elapsed+=dt;
            Actors.RemoveAll(a=>a.Started && a.Elapsed>=a.Delay+duration+a.ExitDuration);
            if(before.Mode!=TimeMode.Stopped) return;
            foreach(var t in before.Troubles.Where(t=>t.Status==TroubleStatus.Active))
            { var snapshot=Snapshot(before,t);if(snapshot!=null) snapshots[t.Id]=snapshot; }
            var resolved=new HashSet<string>(after.Troubles.Where(t=>t.Status==TroubleStatus.Resolved &&
                before.Troubles.FirstOrDefault(x=>x.Id==t.Id)?.Status!=TroubleStatus.Resolved).Select(t=>t.Id));
            foreach(var session in new[]{before.StopSession,after.StopSession})
                if(session!=null) foreach(var r in session.Resolved) resolved.Add(r.TroubleId);
            foreach(string id in resolved)
                if(!seen.Contains(id) && snapshots.TryGetValue(id,out var actor))
                { seen.Add(id);Actors.Add(actor); }
            if(after.Mode!=TimeMode.Stopped)
            {
                foreach(var actor in Actors) if(!actor.Started) { actor.Started=true;actor.Elapsed=0; }
                snapshots.Clear();
            }
        }
        private static PunishedActor? Snapshot(GameState s,TroubleBase t)
        {
            var a=new PunishedActor { Id=t.Id };
            if(t is DishTrouble d)
            {
                if(d.Source==DishSource.Fairy && d.MaidIndex.HasValue)
                {
                    var m=s.Maids[d.MaidIndex.Value];a.Art="fairy-punished";a.MaidIndex=d.MaidIndex;
                    a.X=m.X;a.Y=m.Y;a.Width=a.Height=Config.Art.FairySize;a.Flip=m.Direction>0;
                    a.ExitX=m.EntrySide==EntrySide.Left?Config.MaidRoute.RightX:Config.MaidRoute.LeftX;
                }
                else { a.Art="meiling-punished";a.X=Dish.MeilingX(d);a.Width=a.Height=Config.Meiling.TripSize;a.Y=Config.Meiling.FeetY-a.Height/2;a.ExitX=a.X; }
            }
            else if(t is SunTrouble)
            { a.Art="aya-punished";a.Width=Config.SunDraw.Aya.Width;a.Height=Config.SunDraw.Aya.Height;a.X=Config.SunDraw.Aya.X+a.Width/2;a.Y=Config.SunDraw.Aya.Y+a.Height/2;a.ExitX=a.X; }
            else if(t is ChandelierTrouble c)
            { a.Art="flandre-punished";// If she has already flown out, retain her at the last fully visible departure position.
                a.X=Math.Min(Config.VirtualWidth-Config.Flan.Size/2,Config.Flan.TargetX+(Config.Flan.EndX-Config.Flan.TargetX)*Math.Min(1,c.FlightElapsed/Config.Flan.ExitTime));a.Y=Config.Flan.Y;a.Width=a.Height=Config.Flan.Size;a.Flip=true;a.ExitX=Config.Flan.EndX; }
            else if(t is MarisaTrouble m)
            { a.Art="marisa-punished";a.X=m.X;a.Y=m.Y;a.Width=a.Height=Config.Marisa.Size;a.Flip=true;a.ExitX=Config.Marisa.EndX; }
            else return null;
            return a;
        }
    }
}
