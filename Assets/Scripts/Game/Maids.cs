#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
namespace Sakuya.Game
{
    // dish.ts が依存する maids.ts の純粋な更新関数。
    public static class Maids
    {
        public static Point MaidServePoint() => new Point(Config.HeadSeat.X, Config.HeadSeat.Y - Config.MaidServeOffset);
        public static int SelectSpillingMaid(GameState state, int preferred)
        {
            var used = new HashSet<int>(state.Troubles.OfType<DishTrouble>().Where(t => t.Source == DishSource.Fairy && t.SpawnedAt == state.WorldTime && t.MaidIndex != null).Select(t => t.MaidIndex!.Value));
            bool Carrying(Maid maid) => maid.Phase == MaidPhase.Carry && maid.X >= Config.MaidRoute.MinVisibleX && maid.X <= Config.MaidRoute.MaxVisibleX;
            if (!used.Contains(preferred) && Carrying(state.Maids[preferred])) return preferred;
            int alternative = state.Maids.FindIndex(maid => !used.Contains(state.Maids.IndexOf(maid)) && Carrying(maid));
            if (alternative >= Config.Zero) return alternative;
            int index = !used.Contains(preferred) ? preferred : state.Maids.FindIndex(maid => !used.Contains(state.Maids.IndexOf(maid)));
            var m = state.Maids[index];
            m.EntrySide = m.X <= (Config.MaidRoute.LeftX + Config.MaidRoute.RightX) * Config.Half ? EntrySide.Left : EntrySide.Right;
            m.X = m.EntrySide == EntrySide.Left ? Config.MaidRoute.MinVisibleX : Config.MaidRoute.MaxVisibleX;
            m.Y = Config.MaidRoute.MinY + SeededRandom.Next(state) * (Config.MaidRoute.MaxY - Config.MaidRoute.MinY);
            m.Phase = MaidPhase.Carry; m.Remaining = Config.Zero; m.Direction = m.EntrySide == EntrySide.Left ? Config.One : -Config.One;
            return index;
        }
        public static void AdvanceMaids(GameState state, double dt)
        {
            var warnings = state.Maids.Select((_, i) => state.Troubles.OfType<DishTrouble>().FirstOrDefault(t => t.MaidIndex == i && t.Status == TroubleStatus.Warning)?.WarningRemaining).ToArray();
            double elapsed = Config.Zero;
            while (elapsed < dt)
            {
                var targets = state.Maids.Select(m => m.Phase == MaidPhase.Carry ? MaidServePoint() : new Point(m.EntrySide == EntrySide.Left ? Config.MaidRoute.RightX : Config.MaidRoute.LeftX, m.Y)).ToArray();
                var durations = state.Maids.Select((m, i) => warnings[i] != null ? Math.Max(Config.Zero, warnings[i]!.Value - elapsed)
                    : m.Phase == MaidPhase.Rest || m.Phase == MaidPhase.Serve || m.Phase == MaidPhase.Spill ? m.Remaining
                    : Math.Max(Config.Zero, ViewMath.Distance(new Point(m.X, m.Y), targets[i]) - (m.Phase == MaidPhase.Carry ? Config.MaidTargetReach : Config.Zero)) / Config.MaidFlySpeed).ToArray();
                double spent = Math.Min(dt - elapsed, durations.Min());
                for (int i = Config.Zero; i < state.Maids.Count; i += Config.One)
                {
                    var m = state.Maids[i]; if (warnings[i] != null) continue;
                    if (m.Phase == MaidPhase.Rest || m.Phase == MaidPhase.Serve || m.Phase == MaidPhase.Spill) m.Remaining = Math.Max(Config.Zero, m.Remaining - spent);
                    else
                    {
                        double dx = targets[i].X - m.X, dy = targets[i].Y - m.Y, distance = JsMath.Hypot(dx, dy);
                        if (dx != Config.Zero) m.Direction = Math.Sign(dx);
                        if (distance > Config.Zero) { m.X += dx / distance * spent * Config.MaidFlySpeed; m.Y += dy / distance * spent * Config.MaidFlySpeed; }
                    }
                }
                elapsed += spent;
                state.EatRemaining = Math.Max(Config.Zero, state.EatRemaining - spent);
                if (state.TableDish != null && state.EatRemaining == Config.Zero) state.TableDish = new TableDish { Food = null };
                for (int i = Config.Zero; i < state.Maids.Count; i += Config.One)
                {
                    if (durations[i] != spent || warnings[i] != null || state.Maids[i].Phase != MaidPhase.Serve) continue;
                    state.TableDish = new TableDish { Food = Config.FoodKinds[(int)Math.Floor(SeededRandom.Next(state) * Config.FoodKinds.Count)] };
                    state.EatRemaining = Config.RemiliaEatTime;
                }
                for (int i = Config.Zero; i < state.Maids.Count; i += Config.One)
                {
                    if (durations[i] != spent) continue;
                    var m = state.Maids[i];
                    if (warnings[i] != null) { warnings[i] = null; m.Phase = MaidPhase.Spill; m.Remaining = Config.MaidSpillTime; }
                    else if (m.Phase == MaidPhase.Rest)
                    {
                        m.EntrySide = SeededRandom.Next(state) < Config.Half ? EntrySide.Left : EntrySide.Right;
                        m.X = m.EntrySide == EntrySide.Left ? Config.MaidRoute.LeftX : Config.MaidRoute.RightX;
                        m.Y = Config.MaidRoute.MinY + SeededRandom.Next(state) * (Config.MaidRoute.MaxY - Config.MaidRoute.MinY);
                        m.Direction = m.EntrySide == EntrySide.Left ? Config.One : -Config.One; m.Phase = MaidPhase.Carry;
                    }
                    else if (m.Phase == MaidPhase.Serve || m.Phase == MaidPhase.Spill) m.Phase = MaidPhase.Leave;
                    else
                    {
                        m.X = targets[i].X; m.Y = targets[i].Y;
                        if (m.Phase == MaidPhase.Carry) { m.Phase = MaidPhase.Serve; m.Remaining = Config.MaidServeTime; }
                        else { m.Phase = MaidPhase.Rest; m.Remaining = Config.MaidRestMin + SeededRandom.Next(state) * (Config.MaidRestMax - Config.MaidRestMin); }
                    }
                }
            }
        }
    }
}
