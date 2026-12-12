#nullable enable
using System;
using System.Linq;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    // 表示専用の値。ゲームの判定・乱数・Config には触れない。
    public static class ActingSettings
    {
        public const double ContentMood=80, GrumpyMood=40;
        public const double Breath=.013, BreathPeriod=3.1, SwayDegrees=2, SwayPeriod=3.8;
        public const double TiltPeriod=5.6, TiltDuration=.8, TiltDegrees=3;
        public const double Puff=.035, TapPeriod=2, TapDuration=.32, TapHeight=2, TapCount=3;
        public const double Squash=.065, SquashDuration=.08, ShockAnticipation=.06, NodDuration=.24, NodDegrees=3;
        public const double HappyHeight=4, HappyHopDuration=.28, HappyHops=2;
        public const double LeanDegrees=4, Flutter=.012, FlutterSpeed=24, WarningDegrees=8, WarningSpeed=22;
        public const double FallDuration=.32, FallDegrees=32, FallHeight=6, SpillDegrees=5, SpillOffset=2, SpillSpeed=30;
        public const double PlateSpinPerPixel=.025;
        public const int SpinSamples=8, WorldParticleLimit=64, ShardCount=5, SauceCount=6, SparkleCount=5;
        public const double ParticleLife=1.3, ParticleGravity=360, ParticleUp=45, ParticleSpread=16;
        public const double ShardSize=3, SauceSize=2, ParticleSpin=9, Bounce=.3;
        public const double SparkleRadius=65, SparkleSize=2, SparkleSpeed=8;
        public const double ShadowWidth=13, ShadowHeight=3, ShadowAlpha=.24, ShadowHeightFade=600, ShadowMinScale=.3;
        public const double Degrees=Math.PI/180;
    }
    public readonly struct BoardMotion
    {
        public readonly double X,Y,Angle,ScaleX,ScaleY,Alpha;
        public BoardMotion(double x=0,double y=0,double angle=0,double scaleX=1,double scaleY=1,double alpha=1)
        { X=x;Y=y;Angle=angle;ScaleX=scaleX;ScaleY=scaleY;Alpha=alpha; }
    }
    public static class Acting
    {
        private static double Wave(double t,double period) => Math.Sin(t*Math.PI*2/period);
        private static double Pulse(double t,double duration) => t>=0 && t<duration?Math.Sin(t/duration*Math.PI):0;
        public static double StopRippleProgress(GameState state,double duration) => Math.Max(0,Math.Min(1,(state.StopElapsed-Config.Cutin.ExitTime)/duration));
        public static BoardMotion Mistress(GameState s)
        {
            double sx=1, sy=1+ActingSettings.Breath*Wave(s.WorldTime,ActingSettings.BreathPeriod), y=0, angle=0;
            string frame=Remilia.RemiliaExpression(s);
            if(frame=="shock")
            {
                double t=Config.Remilia.ShockTime-s.ShockRemaining;
                // 最初の .4 秒に予備動作と 12px の跳ねを収め、着地に伸縮を重ねる。
                double squash=ActingSettings.Squash*(Pulse(t,ActingSettings.ShockAnticipation)+Pulse(t-Config.Remilia.JumpTime,ActingSettings.SquashDuration));
                sx+=squash;sy-=squash;y=-Config.Remilia.JumpHeight*Pulse(t-ActingSettings.ShockAnticipation,Config.Remilia.JumpTime-ActingSettings.ShockAnticipation);
            }
            else if(frame=="happy")
            {
                double t=Config.Remilia.HappyTime-s.HappyRemaining;
                if(t<ActingSettings.HappyHopDuration*ActingSettings.HappyHops)
                    y=-ActingSettings.HappyHeight*Pulse(t%ActingSettings.HappyHopDuration,ActingSettings.HappyHopDuration);
            }
            else if(s.EatRemaining>0)
            {
                if(frame=="eat") angle=ActingSettings.NodDegrees*ActingSettings.Degrees*Pulse((Config.RemiliaEatTime-s.EatRemaining)%Config.Remilia.EatInterval,ActingSettings.NodDuration);
            }
            else if(s.Mood<ActingSettings.GrumpyMood)
            {
                sx+=ActingSettings.Puff*(1+Wave(s.WorldTime,ActingSettings.BreathPeriod))/2;
                double t=s.WorldTime%ActingSettings.TapPeriod;
                if(t<ActingSettings.TapDuration) y=-ActingSettings.TapHeight*Math.Abs(Math.Sin(t/ActingSettings.TapDuration*Math.PI*ActingSettings.TapCount));
            }
            else if(s.Mood>=ActingSettings.ContentMood) angle=ActingSettings.SwayDegrees*ActingSettings.Degrees*Wave(s.WorldTime,ActingSettings.SwayPeriod);
            else angle=ActingSettings.TiltDegrees*ActingSettings.Degrees*Pulse(s.WorldTime%ActingSettings.TiltPeriod,ActingSettings.TiltDuration);
            return new BoardMotion(y:y,angle:angle,scaleX:sx,scaleY:sy);
        }
        public static string MaidFrame(Maid m) => m.Phase==MaidPhase.Spill?"fairy-spill":m.Phase==MaidPhase.Leave?"fairy-walk":"fairy-carry";
        public static BoardMotion Fairy(GameState s,int index)
        {
            var m=s.Maids[index];double t=s.WorldTime, x=0, y=m.Phase==MaidPhase.Spill?0:Math.Sin(t*Config.Art.FairyBobSpeed)*Config.Art.FairyBob;
            double a=0, sx=1;
            var trouble=s.Troubles.OfType<DishTrouble>().LastOrDefault(d=>d.MaidIndex==index && (d.Status==TroubleStatus.Warning || d.Status==TroubleStatus.Active));
            if(trouble?.Status==TroubleStatus.Warning) a=Math.Sin(t*ActingSettings.WarningSpeed)*ActingSettings.WarningDegrees;
            else if(m.Phase==MaidPhase.Spill)
            {
                double elapsed=Config.MaidSpillTime-m.Remaining;
                if(elapsed<ActingSettings.FallDuration)
                { double p=elapsed/ActingSettings.FallDuration;a=m.Direction*ActingSettings.FallDegrees*Math.Sin(p*Math.PI/2);y=-ActingSettings.FallHeight*Math.Sin(p*Math.PI); }
                else { a=m.Direction*ActingSettings.FallDegrees+Math.Sin(t*ActingSettings.SpillSpeed)*ActingSettings.SpillDegrees;x=Math.Sin(t*ActingSettings.SpillSpeed)*ActingSettings.SpillOffset; }
            }
            else if(m.Phase==MaidPhase.Carry || m.Phase==MaidPhase.Leave)
            { a=m.Direction*ActingSettings.LeanDegrees;sx+=Math.Sin(t*ActingSettings.FlutterSpeed)*ActingSettings.Flutter; }
            return new BoardMotion(x,y,a*ActingSettings.Degrees,sx);
        }
        public static BoardMotion HappySparkle(GameState s,int index)
        {
            if(Remilia.RemiliaExpression(s)!="happy") return new BoardMotion(alpha:0);
            double angle=Config.FullCircle*index/ActingSettings.SparkleCount;
            double pulse=Math.Abs(Math.Sin((Config.Remilia.HappyTime-s.HappyRemaining)*ActingSettings.SparkleSpeed+index));
            return new BoardMotion(Config.Art.Mistress.X+Config.Art.Mistress.Width/2+Math.Cos(angle)*ActingSettings.SparkleRadius,
                Config.Art.Mistress.Y+Config.Art.Mistress.Height/2+Math.Sin(angle)*ActingSettings.SparkleRadius,scaleX:pulse,scaleY:pulse,alpha:pulse);
        }
        public static double PlateAngle(Plate p,double elapsed)
        {
            // 速度の積分。現在の速度から初速を復元するので、止めても角度は変わらない。
            double distance=0;
            for(int i=0;i<ActingSettings.SpinSamples;i++)
            { double vy=p.Vy-Config.Gravity*elapsed*(1-(i+.5)/ActingSettings.SpinSamples);distance+=Math.Sqrt(p.Vx*p.Vx+vy*vy)*elapsed/ActingSettings.SpinSamples; }
            return distance*ActingSettings.PlateSpinPerPixel;
        }
        public static BoardMotion PlateShadow(Plate p)
        {
            double scale=Math.Max(ActingSettings.ShadowMinScale,1-Math.Max(0,Config.Layout.FloorY-p.Y)/ActingSettings.ShadowHeightFade);
            return new BoardMotion(scaleX:scale,scaleY:scale,alpha:ActingSettings.ShadowAlpha*scale);
        }
    }
}
