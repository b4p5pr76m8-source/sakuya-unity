#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    public readonly struct AccidentParticle
    {
        public readonly Point Origin;
        public readonly double Born,Vx,Vy,Floor,Size,Spin;
        public readonly bool Shard;
        public AccidentParticle(Point origin,double born,int index,bool shard)
        {
            Origin=origin;Born=born;Shard=shard;Floor=shard?origin.Y:Config.Layout.FloorY;
            double spread=(index-(shard?ActingSettings.ShardCount:ActingSettings.SauceCount)/2d);
            Vx=spread*ActingSettings.ParticleSpread;
            Vy=-ActingSettings.ParticleUp-Math.Abs(spread)*ActingSettings.ParticleSpread;
            Size=shard?ActingSettings.ShardSize:ActingSettings.SauceSize;Spin=spread*ActingSettings.ParticleSpin;
        }
        public BoardMotion Pose(double worldTime)
        {
            double t=Math.Max(0,worldTime-Born),g=ActingSettings.ParticleGravity;
            double hit=(-Vy+Math.Sqrt(Vy*Vy+2*g*Math.Max(0,Floor-Origin.Y)))/g;
            double y=Origin.Y+Vy*t+g*t*t/2;
            if(t>hit)
            {
                double bounce=t-hit,up=(Vy+g*hit)*ActingSettings.Bounce;
                y=Math.Min(Floor,Floor-up*bounce+g*bounce*bounce/2);
            }
            return new BoardMotion(Origin.X+Vx*t,y,Spin*t,alpha:Math.Max(0,1-t/ActingSettings.ParticleLife));
        }
    }
    // 発生は状態差分で一度だけ。寿命・軌道は world 時間、停止中も同じ板が残る。
    public sealed class AccidentParticles
    {
        public readonly List<AccidentParticle> Items=new List<AccidentParticle>();
        private void Emit(Point p,double time,bool shard)
        {
            int count=shard?ActingSettings.ShardCount:ActingSettings.SauceCount;
            for(int i=0;i<count && Items.Count<ActingSettings.WorldParticleLimit;i++) Items.Add(new AccidentParticle(p,time,i,shard));
        }
        public void Observe(GameState before,GameState after)
        {
            if(before.Screen!=after.Screen || after.WorldTime<before.WorldTime) Items.Clear();
            Items.RemoveAll(p=>after.WorldTime-p.Born>=ActingSettings.ParticleLife);
            if(before.Screen!=Screen.Play || after.Screen!=Screen.Play) return;
            foreach(var d in after.Troubles.OfType<DishTrouble>())
            {
                var old=before.Troubles.OfType<DishTrouble>().FirstOrDefault(t=>t.Id==d.Id);
                foreach(var p in d.Plates)
                    if(p.Status==PlateStatus.Broken && old?.Plates.FirstOrDefault(o=>o.Id==p.Id)?.Status==PlateStatus.Flying)
                        Emit(new Point(p.X,Config.Layout.FloorY),after.WorldTime,true);
            }
            for(int i=0;i<after.Maids.Count;i++)
                if(after.Maids[i].Phase==MaidPhase.Spill && i<before.Maids.Count && before.Maids[i].Phase!=MaidPhase.Spill)
                    Emit(new Point(after.Maids[i].X,after.Maids[i].Y),after.WorldTime,false);
        }
    }
}
