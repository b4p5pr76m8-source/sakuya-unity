#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sakuya.Game
{
    public enum TimeMode { Normal, Stopped }
    public enum Screen { Title, Play, Result }
    public enum Judge { Perfect, Shosha, Normal }
    public enum TroubleKind { Dish, Sun, Marisa, Chandelier }
    public enum TroubleStatus { Warning, Active, Resolved, Failed }
    public enum MaidPhase { Rest, Carry, Serve, Leave, Spill }
    public enum EntrySide { Left, Right }
    public enum Visitor { Meiling, Flandre, Marisa }
    public enum FoodKind { Steak, Cake, Soup, Salad }
    public enum GameResult { Success, Failure }
    public enum AyaExitKind { Failed, Resolved }

    public readonly struct Point
    {
        public double X { get; }
        public double Y { get; }
        public Point(double x, double y) { X = x; Y = y; }
    }

    public readonly struct Barrier
    {
        public Point A { get; }
        public Point B { get; }
        public Barrier(Point a, Point b) { A = a; B = b; }
    }

    public abstract class TroubleBase
    {
        public string Id { get; set; } = string.Empty;
        public abstract TroubleKind Kind { get; }
        public double SpawnedAt { get; set; }
        public TroubleStatus Status { get; set; }
        public virtual TroubleBase Clone() => (TroubleBase)MemberwiseClone();
    }

    public sealed class ResolvedTrouble
    {
        public string TroubleId { get; set; } = string.Empty;
        public Judge Judge { get; set; }
        public ResolvedTrouble Clone() => (ResolvedTrouble)MemberwiseClone();
    }

    public sealed class StopSession
    {
        public double StartedAtWorldTime { get; set; }
        public List<ResolvedTrouble> Resolved { get; set; } = new List<ResolvedTrouble>();
        public Dictionary<string, double> TimeToImpacts { get; set; } = new Dictionary<string, double>();
        public double Points { get; set; }
        public StopSession Clone()
        {
            var next = (StopSession)MemberwiseClone();
            next.Resolved = Resolved.Select(item => item.Clone()).ToList();
            next.TimeToImpacts = new Dictionary<string, double>(TimeToImpacts);
            return next;
        }
    }

    public sealed class ResultLog
    {
        public Dictionary<Judge, int> Judges { get; set; } = new Dictionary<Judge, int>
        {
            [Judge.Perfect] = Config.Zero,
            [Judge.Shosha] = Config.Zero,
            [Judge.Normal] = Config.Zero,
        };
        public int ComboCount { get; set; }
        public int BrokenDishes { get; set; }
        public ResultLog Clone()
        {
            var next = (ResultLog)MemberwiseClone();
            next.Judges = new Dictionary<Judge, int>(Judges);
            return next;
        }
    }

    public sealed class Maid
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Direction { get; set; }
        public MaidPhase Phase { get; set; }
        public double Remaining { get; set; }
        public EntrySide EntrySide { get; set; }
        public Maid Clone() => (Maid)MemberwiseClone();
    }

    public sealed class TableDish
    {
        // null は食べ終わった空の皿。GameState.TableDish が null なら未配膳。
        public FoodKind? Food { get; set; }
        public TableDish Clone() => (TableDish)MemberwiseClone();
    }

    public sealed class AyaExit
    {
        public AyaExitKind Kind { get; set; }
        public double Remaining { get; set; }
        public AyaExit Clone() => (AyaExit)MemberwiseClone();
    }

    public sealed class Dash
    {
        public double Elapsed { get; set; }
        public double Duration { get; set; }
        public Dash Clone() => (Dash)MemberwiseClone();
    }

    public sealed class WindPress
    {
        public int PressId { get; set; }
        public double? Angle { get; set; }
        public double Degrees { get; set; }
        public WindPress Clone() => (WindPress)MemberwiseClone();
    }

    // reference/web/src/game/state.ts。数値計算は JavaScript と同じ double。
    public sealed class GameState
    {
        public Screen Screen { get; set; }
        public TimeMode Mode { get; set; }
        public double WorldTime { get; set; }
        public double Gauge { get; set; }
        public double Mood { get; set; }
        public double Score { get; set; }
        public List<TroubleBase> Troubles { get; set; } = new List<TroubleBase>();
        public StopSession? StopSession { get; set; }
        public ResultLog Log { get; set; } = new ResultLog();
        public uint RngSeed { get; set; }
        public List<Maid> Maids { get; set; } = new List<Maid>();
        // 表示用の残り実秒。EatRemaining だけは world 秒。
        public double ShockRemaining { get; set; }
        public double HappyRemaining { get; set; }
        public double EatRemaining { get; set; }
        public AyaExit? AyaExit { get; set; }
        public TableDish? TableDish { get; set; }
        public List<Visitor> VisitorOrder { get; set; } = new List<Visitor>();
        public List<Barrier> Barriers { get; set; } = new List<Barrier>();
        public double ReimuRemaining { get; set; }
        public bool StrokeBlocked { get; set; }
        public Point? BarrierHit { get; set; }
        public List<Point> Stroke { get; set; } = new List<Point>();
        public int? StrokePressId { get; set; }
        public Dash? Dash { get; set; }
        // カットインを含む停止の経過実秒（駆け抜けは Dash.Elapsed）。
        public double StopElapsed { get; set; }
        public int NextTroubleId { get; set; }
        public bool HasStopped { get; set; }
        public GameResult? Result { get; set; }
        public double? ResultShownAt { get; set; }
        public string? ScoreMessage { get; set; }
        public double ScoreMessageRemaining { get; set; }
        // 停止中に始めた押下は、再開後も巻けない。
        public TimeMode? WindPressMode { get; set; }
        public WindPress? Wind { get; set; }
        public double WindDegrees { get; set; }

        public static GameState CreateState(uint rngSeed = Config.DefaultRngSeed, Screen screen = Screen.Title)
        {
            // 他の数値は C# の既定値（0）、参照と nullable は null。state.ts と同じ。
            var state = new GameState
            {
                Screen = screen,
                Mode = TimeMode.Normal,
                Gauge = Config.GaugeStart,
                Mood = Config.MoodStart,
                RngSeed = rngSeed,
                Maids = Config.MaidStarts.Select(maid => new Maid
                {
                    X = maid.X, Y = maid.Y, Direction = maid.Direction,
                    Phase = maid.Phase,
                    Remaining = maid.Remaining,
                    EntrySide = maid.EntrySide,
                }).ToList(),
                VisitorOrder = Config.Visitors.ToList(),
            };
            for (int i = screen == Screen.Play ? state.VisitorOrder.Count - Config.One : Config.Zero;
                i > Config.Zero; i -= Config.One)
            {
                int j = (int)Math.Floor(SeededRandom.Next(state) * (i + Config.One));
                var visitor = state.VisitorOrder[i];
                state.VisitorOrder[i] = state.VisitorOrder[j];
                state.VisitorOrder[j] = visitor;
            }
            if (screen == Screen.Play)
            {
                var last = state.VisitorOrder[state.VisitorOrder.Count - Config.One];
                var candidates = Config.Visitors.Where(visitor => visitor != last).ToList();
                state.VisitorOrder.Add(candidates[(int)Math.Floor(SeededRandom.Next(state) * candidates.Count)]);
            }
            return state;
        }

        // 変更前の状態を保持して、ブラウザ版と同じく新しい状態を返すためのコピー。
        public GameState Clone()
        {
            var next = (GameState)MemberwiseClone();
            next.Troubles = Troubles.Select(trouble => trouble.Clone()).ToList();
            next.StopSession = StopSession?.Clone();
            next.Log = Log.Clone();
            next.Maids = Maids.Select(maid => maid.Clone()).ToList();
            next.AyaExit = AyaExit?.Clone();
            next.TableDish = TableDish?.Clone();
            next.VisitorOrder = new List<Visitor>(VisitorOrder);
            next.Barriers = new List<Barrier>(Barriers);
            next.Stroke = new List<Point>(Stroke);
            next.Dash = Dash?.Clone();
            next.Wind = Wind?.Clone();
            return next;
        }
    }
}
