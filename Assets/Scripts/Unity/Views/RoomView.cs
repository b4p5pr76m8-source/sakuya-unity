#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class RoomView : IDisposable
    {
        private readonly Transform root;
        private readonly ViewSpace space;
        private readonly Shader shader;
        private readonly Dictionary<string, Texture2D> art;
        private readonly List<CharacterView> boards = new List<CharacterView>();
        private readonly CharacterFrames frames;
        private int used;
        private readonly Effects effects;
        private double now;
        private readonly FxPrimitives actingFx;
        public RoomView(Transform root, ViewSpace space, Shader shader, Texture2D[] textures, Effects effects)
        { actingFx=new FxPrimitives(root,space,shader); this.effects=effects; this.root = root; this.space = space; this.shader = shader; art = textures.ToDictionary(t => t.name); frames=new CharacterFrames(art.Keys); effects.PunishmentDuration=UnityConfig.PunishmentTime; art["solid"] = Texture2D.whiteTexture; art["star"] = Texture2D.whiteTexture; }
        public static Rect Rect(double x, double y, double w, double h) => new Rect((float)x,(float)y,(float)w,(float)h);
        private void Image(string name, Rect rect, float depth, bool flip = false, double angle = Config.Zero,
            double alpha = Config.One, Rect? clip = null, bool fixable = false, Color? tint = null, bool foreground = false)
        {
            rect.x+=(float)effects.Offset(now);
            if (!art.TryGetValue(name, out var texture)) return;
            if (used == boards.Count) boards.Add(new CharacterView(root, shader));
            boards[used++].Show(space, texture, rect, depth, flip, angle, alpha, clip, fixable, tint, name == "star", UnityConfig.IllustrationOrder(depth,name == "candelabra"), foreground:foreground);
        }
        private void Figure(string name, double x, double y, double w, double h, float depth,
            bool flip = false, double angle = Config.Zero, double alpha = Config.One, bool fixable = false, Color? tint = null)
            => Image(name, Rect(x-w*Config.Half,y-h*Config.Half,w,h), depth, flip, angle, alpha, fixable: fixable, tint: tint);
        private void Actor(string name, Rect rect, float depth, BoardMotion motion, bool flip=false, Rect? clip=null)
        {
            float width=rect.width*(float)motion.ScaleX, height=rect.height*(float)motion.ScaleY;
            rect=Rect(rect.center.x-width/2+(float)motion.X,rect.yMax-height+(float)motion.Y,width,height);
            Image(name,rect,depth,flip,motion.Angle,motion.Alpha,clip);
        }
        private void Shadow(double x,double y,BoardMotion motion,int order)
        {
            actingFx.Dot(new Point(x,y),ActingSettings.ShadowWidth*motion.ScaleX,ActingSettings.ShadowHeight*motion.ScaleY,
                new Color(0,0,0,(float)motion.Alpha),light:false,fixable:false,order:order,soft:true);
        }
        private string Frame(string actor,string name,GameState state,double? elapsed=null)
            => frames.Select(name,elapsed??effects.CharacterClocks.Elapsed(actor,name,state.WorldTime),CharacterFrames.Loops(name),UnityConfig.CharacterFrameTime(name));
        private bool Retained(string id) => effects.Punishments.Actors.Any(a=>a.Id==id);
        public void Render(GameState state,double now)
        {
            this.now=now; used = Config.Zero; actingFx.Begin();
            if (state.Screen == Sakuya.Game.Screen.Play)
            {
                string mistress="remilia-"+Remilia.RemiliaExpression(state);
                double? bite=state.EatRemaining>0 && (mistress=="remilia-eat" || mistress=="remilia-idle")
                    ? (Config.RemiliaEatTime-state.EatRemaining)%Config.Remilia.EatInterval : (double?)null;
                Actor(Frame("remilia",mistress,state,bite),Rect(Config.Art.Mistress.X,Config.Art.Mistress.Y,Config.Art.Mistress.Width,Config.Art.Mistress.Height),
                    UnityConfig.MistressDepth,Acting.Mistress(state),clip:Rect(0,0,Config.VirtualWidth,Config.TableBackY));
                if(Remilia.RemiliaExpression(state)=="happy")
                    for(int i=0;i<ActingSettings.SparkleCount;i++)
                    {
                        var sparkle=Acting.HappySparkle(state,i);
                        Figure("star",sparkle.X,sparkle.Y,ActingSettings.SparkleSize*sparkle.ScaleX,ActingSettings.SparkleSize*sparkle.ScaleY,
                            UnityConfig.MistressDepth,alpha:sparkle.Alpha,tint:ColorFrom(Config.Fx.Gold));
                    }
                var sun = state.Troubles.OfType<SunTrouble>().FirstOrDefault(t => t.Status == TroubleStatus.Warning || t.Status == TroubleStatus.Active);
                if (sun != null || (state.AyaExit != null && state.AyaExit.Kind!=AyaExitKind.Resolved))
                {
                    double alpha = sun != null ? sun.Status == TroubleStatus.Warning ? Config.One-sun.WarningRemaining/Config.SunWarning : Config.One
                        : Math.Min(Config.One, state.AyaExit!.Remaining/Config.SunDraw.FadeTime);
                    Image(state.AyaExit?.Kind == AyaExitKind.Failed ? "aya-flash" : "aya-peek",
                        Rect(Config.SunDraw.Aya.X,Config.SunDraw.Aya.Y,Config.SunDraw.Aya.Width,Config.SunDraw.Aya.Height),UnityConfig.AyaDepth,alpha:alpha,
                        clip:Rect(Config.SunDraw.Glass.X,Config.SunDraw.Glass.Y,Config.SunDraw.Glass.Width,Config.SunDraw.Glass.Height));
                }
                double progress = sun?.Status == TroubleStatus.Active ? sun.Progress : Config.Zero;
                double wobble = sun?.Status == TroubleStatus.Warning ? Math.Sin(state.WorldTime*Config.SunDraw.WobbleSpeed)*Config.SunDraw.Wobble : Config.Zero;
                double width = Math.Max(Config.Art.Curtain.MinWidth,Config.Art.Curtain.Width*(Config.One-progress));
                Image("curtain",Rect(Config.Art.Curtain.Right-width+wobble,Config.Art.Curtain.Y,width,Config.Art.Curtain.Height),UnityConfig.CurtainDepth,fixable: sun?.Status == TroubleStatus.Active);
                for (int i = Config.Zero; i < state.Maids.Count; i++)
                {
                    Maid m = state.Maids[i]; if (m.Phase == MaidPhase.Rest || effects.Punishments.Actors.Any(a=>a.Started && a.MaidIndex==i)) continue;
                    Shadow(m.X,Config.Layout.FloorY, new BoardMotion(alpha:ActingSettings.ShadowAlpha),UnityConfig.IllustrationOrder(UnityConfig.MaidDepth,false)-1);
                    Actor(Frame("maid-"+i,CharacterFrames.FairyArt(state,i),state),Rect(m.X-Config.Art.FairySize/2,m.Y-Config.Art.FairySize/2,Config.Art.FairySize,Config.Art.FairySize),
                        UnityConfig.MaidDepth,Acting.Fairy(state,i),m.Direction>0);
                }
                foreach (var t in state.Troubles.OfType<DishTrouble>())
                {
                    foreach (var p in t.Plates)
                    {
                        if (p.Status == PlateStatus.Saved && p.Slot != null && effects.GlidePosition(p.Id)==null)
                            Figure("plate",p.X,p.Y,Config.Art.ShelfPlateSize,Config.Art.ShelfPlateSize,UnityConfig.ShelfDepth);
                        if (p.Status == PlateStatus.Flying && t.Status == TroubleStatus.Active)
                        {
                            Shadow(p.X,Config.Layout.FloorY,Acting.PlateShadow(p),UnityConfig.ShadowOrder);
                            Figure("plate",p.X,p.Y,Config.Art.PlateSize,Config.Art.PlateSize,UnityConfig.DishDepth,angle:Acting.PlateAngle(p,t.SinceTrip),fixable:true);
                        }
                    }
                    if (t.Source == DishSource.Meiling && !effects.Punishments.Actors.Any(a=>a.Id==t.Id && a.Started))
                    {
                        bool walk = t.Status == TroubleStatus.Warning;
                        double alpha = walk ? Config.One : Math.Max(Config.Zero,Config.One-Math.Max(Config.Zero,t.SinceTrip-Config.Meiling.TripTime)/Config.Meiling.FadeTime);
                        double w = walk ? Config.Meiling.CarryWidth : Config.Meiling.TripSize, h = walk ? Config.Meiling.CarryHeight : Config.Meiling.TripSize;
                        Figure(Frame(t.Id,walk ? "meiling-carry" : "meiling-trip",state),Dish.MeilingX(t),Config.Meiling.FeetY-h*Config.Half,w,h,UnityConfig.VisitorDepth,alpha:alpha);
                    }
                    if (t.Status == TroubleStatus.Warning)
                        Warning((t.Source == DishSource.Meiling ? Dish.MeilingX(t) : state.Maids[t.MaidIndex!.Value].X)+Math.Sin(state.WorldTime*Config.Maid.WobbleSpeed)*Config.SunDraw.Wobble,
                            t.Source == DishSource.Meiling ? Config.Meiling.WarningY : state.Maids[t.MaidIndex!.Value].Y-Config.Art.DishWarningOffset);
                }
                foreach (var b in effects.Broken) Figure("plate-broken",b.X,b.Y,Config.Art.BrokenSize,Config.Art.BrokenSize,UnityConfig.DishDepth,alpha:b.Remaining/Config.Fx.BrokenTime);
                foreach (var b in effects.ChandelierBroken)
                    for(int i=0;i<Config.Chandelier.BrokenCount;i++)
                        Figure("plate-broken",b.X+(i-1)*Config.Chandelier.BrokenSpread,b.Y+Math.Abs(i-1)*Config.Chandelier.BrokenSpread,Config.Art.BrokenSize,Config.Art.BrokenSize,UnityConfig.DishDepth,alpha:b.Remaining/Config.Fx.BrokenTime);
                foreach (var g in effects.Glides)
                    Figure(effects.CaughtMarisas.Any(m=>g.PlateId==m.Id+"-1")?"teacup":"plate",g.Position.X,g.Position.Y,Config.Art.PlateSize,Config.Art.PlateSize,UnityConfig.DishDepth,fixable:true);
                foreach(var particle in effects.Accidents.Items)
                {
                    var pose=particle.Pose(state.WorldTime);
                    if(particle.Shard) Figure("solid",pose.X,pose.Y,particle.Size,particle.Size/2,UnityConfig.DishDepth,angle:pose.Angle,alpha:pose.Alpha,tint:UnityConfig.ShardColor);
                    else actingFx.Dot(new Point(pose.X,pose.Y),particle.Size,particle.Size,UnityConfig.SauceColor(pose.Alpha),light:false,fixable:false,order:UnityConfig.IllustrationOrder(UnityConfig.DishDepth,false));
                }
                RenderVisitors(state);
                RenderPunishments();
                // drawTroubles は dish 以外の warning も文の前兆位置に重ねる。
                foreach (var t in state.Troubles.Where(t => t.Kind != TroubleKind.Dish && t.Status == TroubleStatus.Warning))
                    Warning(Config.Art.SunWarning.X+Math.Sin(state.WorldTime*Config.Maid.WobbleSpeed)*Config.SunDraw.Wobble,Config.Art.SunWarning.Y);
                if (state.TableDish != null)
                {
                    string name = state.TableDish.Food == null ? "plate" : "food-"+state.TableDish.Food.Value.ToString().ToLowerInvariant();
                    double h = state.TableDish.Food == null ? Config.FoodDraw.PlateHeight : art.TryGetValue(name,out var food) ? Config.FoodDraw.Width*food.height/food.width : Config.FoodDraw.Width;
                    Figure(name,Config.HeadSeat.X,Config.HeadSeat.Y,Config.FoodDraw.Width,h,UnityConfig.FoodDepth);
                }
                foreach (var c in CandelabraPose.Rects())
                    Image("candelabra",Rect(c.X,c.Y,c.Width,c.Height),RoomSettings.TableDepth(c.Y+c.Height));
            }
            actingFx.End();
            for (int i = used; i < boards.Count; i++) boards[i].Hide();
        }
        private void Warning(double x,double y) => Figure("ui-warning",x,y,Config.Art.WarningSize,Config.Art.WarningSize,UnityConfig.WarningDepth);
        private void RenderVisitors(GameState state)
        {
            var returning=effects.ChandelierReturns.LastOrDefault();
            double returnRemaining=returning?.Remaining??0;
            double reimuFade=effects.ReimuFade?.Remaining??0;
            var latest = state.Troubles.OfType<ChandelierTrouble>().LastOrDefault();
            if (latest == null || latest.Status != TroubleStatus.Failed || latest.RehangRemaining == Config.Zero)
                Figure(latest?.Status == TroubleStatus.Active ? "chandelier-fall" : "chandelier",Config.Chandelier.X,
                    returnRemaining > Config.Zero ? Visuals.ChandelierReturnY(returning!) : latest?.Status == TroubleStatus.Active ? latest.Y : Config.Chandelier.Y,Config.Chandelier.Size,Config.Chandelier.Size,UnityConfig.VisitorDepth,fixable:latest?.Status == TroubleStatus.Active);
            if ((latest == null || latest.Status != TroubleStatus.Active) && returnRemaining == Config.Zero &&
                (latest == null || latest.Status != TroubleStatus.Failed || latest.RehangRemaining == Config.Zero))
            {
                double endY = Config.Chandelier.Y-Config.Chandelier.Size*Config.Half;
                Figure("solid",Config.Chandelier.X,(Config.Chandelier.ChainY+endY)*Config.Half,Config.Draw.LineWidth,
                    endY-Config.Chandelier.ChainY,UnityConfig.VisitorDepth,tint:ColorFrom(Config.Fx.Gold));
            }
            if (latest != null && !effects.Punishments.Actors.Any(a=>a.Id==latest.Id && a.Started) && (latest.Status == TroubleStatus.Warning || latest.FlightElapsed < Config.Flan.ExitTime))
            {
                double x = latest.Status == TroubleStatus.Warning ? Config.Flan.StartX+(Config.Flan.TargetX-Config.Flan.StartX)*(Config.One-latest.WarningRemaining/Config.FlanWarning)
                    : Config.Flan.TargetX+(Config.Flan.EndX-Config.Flan.TargetX)*latest.FlightElapsed/Config.Flan.ExitTime;
                Figure("flandre-fly",x,Config.Flan.Y,Config.Flan.Size,Config.Flan.Size,UnityConfig.VisitorDepth,true);
                if (latest.Status == TroubleStatus.Warning) Warning(Config.Chandelier.X,Config.Flan.WarningY);
            }
            foreach (var t in state.Troubles.OfType<MarisaTrouble>())
            {
                if (t.Status == TroubleStatus.Warning)
                    foreach (var star in Config.Marisa.Stars)
                        Figure("star",star.X,star.Y,Config.Marisa.StarSize,Config.Marisa.StarSize,UnityConfig.WarningDepth,
                            alpha:Config.Half+Config.Half*Math.Abs(Math.Sin(Config.FullCircle*t.WarningRemaining/Config.MarisaWarning)),tint:ColorFrom(Config.Fx.Gold));
                if (t.Status == TroubleStatus.Active) Figure("marisa-fly",t.X,t.Y,Config.Marisa.Size,Config.Marisa.Size,UnityConfig.VisitorDepth,true,fixable:true);
            }
            foreach (var c in effects.CaughtMarisas)
            {
                if(Retained(c.Id)) continue;
                var position=c.Position;
                Figure("marisa-caught",position.X,position.Y,Config.Marisa.Size,Config.Marisa.Size,UnityConfig.VisitorDepth,true);
            }
            if (state.ReimuRemaining > Config.Zero || reimuFade > Config.Zero)
            {
                double alpha = state.ReimuRemaining > Config.Zero ? state.ReimuRemaining > Config.ReimuTime
                    ? (Config.ReimuWarning-(state.ReimuRemaining-Config.ReimuTime))/Config.ReimuWarning : Config.One : reimuFade/Config.Reimu.FadeTime;
                Figure("reimu",Config.Reimu.X,Config.Reimu.FeetY-Config.Reimu.Height*Config.Half,Config.Reimu.Width,Config.Reimu.Height,UnityConfig.VisitorDepth,
                    alpha:state.ReimuRemaining > Config.Zero ? Config.One : alpha);
                foreach (var wall in state.ReimuRemaining > Config.Zero ? state.Barriers : effects.ReimuFade!.Barriers)
                {
                    double dx = wall.B.X-wall.A.X, dy = wall.B.Y-wall.A.Y, length = Math.Sqrt(dx*dx+dy*dy);
                    Figure("solid",(wall.A.X+wall.B.X)*Config.Half,(wall.A.Y+wall.B.Y)*Config.Half,length,Config.Reimu.LineWidth,UnityConfig.VisitorDepth,
                        angle:Math.Atan2(dy,dx),alpha:alpha*Config.Reimu.Alpha,tint:ColorFrom(Config.Reimu.Color));
                    for (double d = Config.Reimu.OfudaGap*Config.Half; d <= length; d += Config.Reimu.OfudaGap)
                        Figure("ofuda",wall.A.X+dx*d/length,wall.A.Y+dy*d/length,Config.Reimu.OfudaWidth,Config.Reimu.OfudaHeight,UnityConfig.WarningDepth,
                            angle:Math.Atan2(dy,dx)-Config.FullCircle*Config.Half*Config.Half,alpha:alpha);
                }
            }
        }
        private void RenderPunishments()
        {
            foreach(var a in effects.Punishments.Actors)
            {
                bool marisa=a.Art=="marisa-punished";
                if(!a.Started && !marisa) continue;
                double exit=a.ExitElapsed(UnityConfig.PunishmentTime);
                bool punished=a.IsPunished(UnityConfig.PunishmentTime);
                string name=punished?a.Art:marisa?"marisa-caught":a.Art=="fairy-punished"?"fairy-walk":a.Art=="flandre-punished"?"flandre-fly":"meiling-trip";
                var p=a.Position(UnityConfig.PunishmentTime);
                double alpha=a.Art=="meiling-punished" && exit>0?Math.Max(0,1-exit/Config.Meiling.FadeTime):1;
                if(a.Art=="fairy-punished" && exit>0) name=frames.Select(name,exit,true,UnityConfig.WalkFrameTime);
                if(a.Art=="meiling-punished" && exit>0) name=frames.Select(name,double.MaxValue,false,UnityConfig.MeilingTripFrameTime);
                if(a.Art=="aya-punished")
                    // sortingOrder はカメラをまたがない。操作対象のカーテンと同じ
                    // Overlay に置き、閉じた板・不透明な部屋のどちらよりも後に描く。
                    Image(name,Rect(p.X-a.Width/2,p.Y-a.Height/2,a.Width,a.Height),UnityConfig.PunishedAyaDepth,
                        clip:Rect(Config.SunDraw.Glass.X,Config.SunDraw.Glass.Y,Config.SunDraw.Glass.Width,Config.SunDraw.Glass.Height), foreground:true);
                else
                {
                    if(a.MaidIndex.HasValue) Shadow(p.X,Config.Layout.FloorY,new BoardMotion(alpha:ActingSettings.ShadowAlpha),UnityConfig.IllustrationOrder(UnityConfig.MaidDepth,false)-1);
                    bool flip=a.MaidIndex.HasValue && exit>0?a.ExitX>a.X:a.Flip;
                    Figure(name,p.X,p.Y,a.Width,a.Height,a.MaidIndex.HasValue?UnityConfig.MaidDepth:UnityConfig.VisitorDepth,flip,alpha:alpha);
                }
            }
        }
        private static Color ColorFrom(string hex) => ColorUtility.TryParseHtmlString(hex,out var color) ? color : Color.white;
        public void Dispose() { foreach (var b in boards) b.Dispose(); actingFx.Dispose(); }
    }
}
