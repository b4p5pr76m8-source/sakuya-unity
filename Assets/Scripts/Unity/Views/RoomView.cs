#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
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
        private readonly List<(double x, double y, double remaining)> broken = new List<(double, double, double)>();
        private int used;
        private readonly List<(string id, string image, Point start, Point end, double remaining)> glides = new List<(string,string,Point,Point,double)>();
        private readonly List<(double x, double y, double elapsed)> caught = new List<(double,double,double)>();
        private double returnY, returnRemaining;
        private double reimuFade;
        private readonly List<Barrier> fadingBarriers = new List<Barrier>();
        public RoomView(Transform root, ViewSpace space, Shader shader, Texture2D[] textures)
        { this.root = root; this.space = space; this.shader = shader; art = textures.ToDictionary(t => t.name); art["solid"] = Texture2D.whiteTexture; art["star"] = Texture2D.whiteTexture; }
        public static Rect Rect(double x, double y, double w, double h) => new Rect((float)x,(float)y,(float)w,(float)h);
        private void Image(string name, Rect rect, float depth, bool flip = false, double angle = Config.Zero,
            double alpha = Config.One, Rect? clip = null, bool fixable = false, Color? tint = null)
        {
            if (!art.TryGetValue(name, out var texture)) return;
            if (used == boards.Count) boards.Add(new CharacterView(root, shader));
            boards[used++].Show(space, texture, rect, depth, flip, angle, alpha, clip, fixable, tint, name == "star");
        }
        private void Figure(string name, double x, double y, double w, double h, float depth,
            bool flip = false, double angle = Config.Zero, double alpha = Config.One, bool fixable = false, Color? tint = null)
            => Image(name, Rect(x-w*Config.Half,y-h*Config.Half,w,h), depth, flip, angle, alpha, fixable: fixable, tint: tint);
        public void Observe(GameState previous, GameState next, double dt)
        {
            for (int i = broken.Count-Config.One; i >= Config.Zero; i--)
            {
                var b = broken[i]; b.remaining -= dt;
                if (b.remaining <= Config.Zero) broken.RemoveAt(i); else broken[i] = b;
            }
            for (int i = glides.Count-Config.One; i >= Config.Zero; i--)
            {
                var g = glides[i]; g.remaining -= dt;
                if (g.remaining <= Config.Zero) glides.RemoveAt(i); else glides[i] = g;
            }
            for (int i = caught.Count-Config.One; i >= Config.Zero; i--)
            {
                var c = caught[i]; c.elapsed += dt;
                if (c.elapsed >= Config.Marisa.CaughtTime+(Config.Marisa.EndX-c.x)/Config.MarisaSpeed) caught.RemoveAt(i); else caught[i] = c;
            }
            returnRemaining = Math.Max(Config.Zero,returnRemaining-dt);
            reimuFade = Math.Max(Config.Zero,reimuFade-dt);
            if (previous.ReimuRemaining > Config.Zero && next.ReimuRemaining == Config.Zero)
            { reimuFade = Config.Reimu.FadeTime; fadingBarriers.Clear(); fadingBarriers.AddRange(previous.Barriers); }
            if (next.Screen != previous.Screen) { broken.Clear(); glides.Clear(); caught.Clear(); returnRemaining = reimuFade = Config.Zero; return; }
            var oldPlates = previous.Troubles.OfType<DishTrouble>().SelectMany(t => t.Plates).ToDictionary(p => p.Id);
            foreach (var p in next.Troubles.OfType<DishTrouble>().SelectMany(t => t.Plates))
                if (p.Status == PlateStatus.Broken && oldPlates.TryGetValue(p.Id, out var old) && old.Status != PlateStatus.Broken)
                    broken.Add((p.X, Config.Layout.FloorY, Config.Fx.BrokenTime));
            foreach (var p in next.Troubles.OfType<DishTrouble>().SelectMany(t => t.Plates))
                if (p.Status == PlateStatus.Saved && p.CaptureFrom.HasValue && oldPlates.TryGetValue(p.Id,out var old) && old.Status == PlateStatus.Flying)
                    glides.Add((p.Id,"plate",p.CaptureFrom.Value,new Point(p.X,p.Y),Config.FlickGlideTime));
            foreach (var t in next.Troubles.OfType<MarisaTrouble>())
                if (t.Status == TroubleStatus.Resolved && previous.Troubles.Any(old => old.Id == t.Id && old.Status == TroubleStatus.Active))
                {
                    caught.Add((t.X,t.Y,Config.Zero));
                    for (int i = Config.Zero; i < Config.Marisa.RecoveredCount; i++)
                        glides.Add(($"{t.Id}-{i}",i == Config.Zero ? "plate" : "teacup",new Point(t.X,t.Y),
                            new Point(Config.Layout.Slots[i].X,Config.Layout.Slots[i].Y),Config.FlickGlideTime));
                }
            foreach (var t in next.Troubles.OfType<ChandelierTrouble>())
                if (t.Status == TroubleStatus.Resolved && previous.Troubles.Any(old => old.Id == t.Id && old.Status != TroubleStatus.Resolved))
                { returnY = t.Y; returnRemaining = Config.Chandelier.ReturnTime; }
            foreach (var t in next.Troubles.OfType<ChandelierTrouble>())
                if (t.Status == TroubleStatus.Failed && previous.Troubles.Any(old => old.Id == t.Id && old.Status != TroubleStatus.Failed))
                    for (int i = Config.Zero; i < Config.Chandelier.BrokenCount; i++)
                        broken.Add((t.X+(i-Config.One)*Config.Chandelier.BrokenSpread,
                            t.Y+Math.Abs(i-Config.One)*Config.Chandelier.BrokenSpread,Config.Fx.BrokenTime));
        }
        public void Render(GameState state)
        {
            used = Config.Zero;
            if (state.Screen == Sakuya.Game.Screen.Play)
            {
                Image("room", Rect(Config.Art.Background.X,Config.Art.Background.Y,Config.Art.Background.Width,Config.Art.Background.Height), UnityConfig.WallDepth);
                Image("remilia-"+Remilia.RemiliaExpression(state), Rect(Config.Art.Mistress.X,Config.Art.Mistress.Y-Remilia.RemiliaJump(state),Config.Art.Mistress.Width,Config.Art.Mistress.Height),
                    UnityConfig.MistressDepth, clip: Rect(Config.Zero,Config.Zero,Config.VirtualWidth,Config.TableBackY));
                var sun = state.Troubles.OfType<SunTrouble>().FirstOrDefault(t => t.Status == TroubleStatus.Warning || t.Status == TroubleStatus.Active);
                if (sun != null || state.AyaExit != null)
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
                    Maid m = state.Maids[i]; if (m.Phase == MaidPhase.Rest) continue;
                    bool warning = state.Troubles.OfType<DishTrouble>().Any(t => t.MaidIndex == i && t.Status == TroubleStatus.Warning);
                    double bob = m.Phase == MaidPhase.Spill ? Config.Zero : Math.Sin(state.WorldTime*Config.Art.FairyBobSpeed)*Config.Art.FairyBob;
                    Figure(m.Phase == MaidPhase.Spill ? "fairy-spill" : m.Phase == MaidPhase.Leave ? "fairy-walk" : "fairy-carry",
                        m.X,m.Y+bob,Config.Art.FairySize,Config.Art.FairySize,UnityConfig.MaidDepth,m.Direction>Config.Zero,
                        warning ? Math.Sin(state.WorldTime*Config.Maid.WobbleSpeed)*Config.Maid.Wobble : Config.Zero);
                }
                foreach (var t in state.Troubles.OfType<DishTrouble>())
                {
                    foreach (var p in t.Plates)
                    {
                        if (p.Status == PlateStatus.Saved && p.Slot != null && !glides.Any(g => g.id == p.Id))
                            Figure("plate",p.X,p.Y,Config.Art.ShelfPlateSize,Config.Art.ShelfPlateSize,UnityConfig.ShelfDepth);
                        if (p.Status == PlateStatus.Flying && t.Status == TroubleStatus.Active)
                            Figure("plate",p.X,p.Y,Config.Art.PlateSize,Config.Art.PlateSize,UnityConfig.DishDepth,fixable:true);
                    }
                    if (t.Source == DishSource.Meiling)
                    {
                        bool walk = t.Status == TroubleStatus.Warning;
                        double alpha = walk ? Config.One : Math.Max(Config.Zero,Config.One-Math.Max(Config.Zero,t.SinceTrip-Config.Meiling.TripTime)/Config.Meiling.FadeTime);
                        double w = walk ? Config.Meiling.CarryWidth : Config.Meiling.TripSize, h = walk ? Config.Meiling.CarryHeight : Config.Meiling.TripSize;
                        Figure(walk ? "meiling-carry" : "meiling-trip",Dish.MeilingX(t),Config.Meiling.FeetY-h*Config.Half,w,h,UnityConfig.VisitorDepth,alpha:alpha);
                    }
                    if (t.Status == TroubleStatus.Warning)
                        Warning((t.Source == DishSource.Meiling ? Dish.MeilingX(t) : state.Maids[t.MaidIndex!.Value].X)+Math.Sin(state.WorldTime*Config.Maid.WobbleSpeed)*Config.SunDraw.Wobble,
                            t.Source == DishSource.Meiling ? Config.Meiling.WarningY : state.Maids[t.MaidIndex!.Value].Y-Config.Art.DishWarningOffset);
                }
                foreach (var b in broken) Figure("plate-broken",b.x,b.y,Config.Art.BrokenSize,Config.Art.BrokenSize,UnityConfig.DishDepth,alpha:b.remaining/Config.Fx.BrokenTime);
                foreach (var g in glides)
                {
                    double progressGlide = Config.One-g.remaining/Config.FlickGlideTime;
                    Figure(g.image,g.start.X+(g.end.X-g.start.X)*progressGlide,g.start.Y+(g.end.Y-g.start.Y)*progressGlide,
                        Config.Art.PlateSize,Config.Art.PlateSize,UnityConfig.DishDepth,fixable:true);
                }
                RenderVisitors(state);
                // drawTroubles は dish 以外の warning も文の前兆位置に重ねる。
                foreach (var t in state.Troubles.Where(t => t.Kind != TroubleKind.Dish && t.Status == TroubleStatus.Warning))
                    Warning(Config.Art.SunWarning.X+Math.Sin(state.WorldTime*Config.Maid.WobbleSpeed)*Config.SunDraw.Wobble,Config.Art.SunWarning.Y);
                if (state.TableDish != null)
                {
                    string name = state.TableDish.Food == null ? "plate" : "food-"+state.TableDish.Food.Value.ToString().ToLowerInvariant();
                    double h = state.TableDish.Food == null ? Config.FoodDraw.PlateHeight : art.TryGetValue(name,out var food) ? Config.FoodDraw.Width*food.height/food.width : Config.FoodDraw.Width;
                    Figure(name,Config.HeadSeat.X,Config.HeadSeat.Y,Config.FoodDraw.Width,h,UnityConfig.FoodDepth);
                }
                foreach (var c in Config.Candelabra.Placements)
                    Image("candelabra",Rect(c.X-c.Height*Config.Candelabra.SourceWidth/Config.Candelabra.SourceHeight*Config.Half,c.Y-c.Height,c.Height*Config.Candelabra.SourceWidth/Config.Candelabra.SourceHeight,c.Height),UnityConfig.CandelabraDepth);
            }
            for (int i = used; i < boards.Count; i++) boards[i].Hide();
        }
        private void Warning(double x,double y) => Figure("ui-warning",x,y,Config.Art.WarningSize,Config.Art.WarningSize,UnityConfig.WarningDepth);
        private void RenderVisitors(GameState state)
        {
            var latest = state.Troubles.OfType<ChandelierTrouble>().LastOrDefault();
            if (latest == null || latest.Status != TroubleStatus.Failed || latest.RehangRemaining == Config.Zero)
                Figure(latest?.Status == TroubleStatus.Active ? "chandelier-fall" : "chandelier",Config.Chandelier.X,
                    returnRemaining > Config.Zero ? Config.Chandelier.Y+(returnY-Config.Chandelier.Y)*returnRemaining/Config.Chandelier.ReturnTime : latest?.Status == TroubleStatus.Active ? latest.Y : Config.Chandelier.Y,Config.Chandelier.Size,Config.Chandelier.Size,UnityConfig.VisitorDepth,fixable:latest?.Status == TroubleStatus.Active);
            if ((latest == null || latest.Status != TroubleStatus.Active) && returnRemaining == Config.Zero &&
                (latest == null || latest.Status != TroubleStatus.Failed || latest.RehangRemaining == Config.Zero))
            {
                double endY = Config.Chandelier.Y-Config.Chandelier.Size*Config.Half;
                Figure("solid",Config.Chandelier.X,(Config.Chandelier.ChainY+endY)*Config.Half,Config.Draw.LineWidth,
                    endY-Config.Chandelier.ChainY,UnityConfig.VisitorDepth,tint:ColorFrom(Config.Fx.Gold));
            }
            if (latest != null && (latest.Status == TroubleStatus.Warning || latest.FlightElapsed < Config.Flan.ExitTime))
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
            foreach (var c in caught)
            {
                double p = Math.Max(Config.Zero,c.elapsed-Config.Marisa.CaughtTime)*Config.MarisaSpeed/(Config.Marisa.EndX-c.x);
                Figure("marisa-caught",c.x+(Config.Marisa.EndX-c.x)*p,c.y+(Config.Marisa.EndY-c.y)*p,Config.Marisa.Size,Config.Marisa.Size,UnityConfig.VisitorDepth,true);
            }
            if (state.ReimuRemaining > Config.Zero || reimuFade > Config.Zero)
            {
                double alpha = state.ReimuRemaining > Config.Zero ? state.ReimuRemaining > Config.ReimuTime
                    ? (Config.ReimuWarning-(state.ReimuRemaining-Config.ReimuTime))/Config.ReimuWarning : Config.One : reimuFade/Config.Reimu.FadeTime;
                Figure("reimu",Config.Reimu.X,Config.Reimu.FeetY-Config.Reimu.Height*Config.Half,Config.Reimu.Width,Config.Reimu.Height,UnityConfig.VisitorDepth,
                    alpha:state.ReimuRemaining > Config.Zero ? Config.One : alpha);
                foreach (var wall in state.ReimuRemaining > Config.Zero ? state.Barriers : fadingBarriers)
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
        private static Color ColorFrom(string hex) => ColorUtility.TryParseHtmlString(hex,out var color) ? color : Color.white;
        public void Dispose() { foreach (var b in boards) b.Dispose(); }
    }
}
