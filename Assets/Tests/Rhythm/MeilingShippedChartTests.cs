#nullable enable
#if !UNITY_5_3_OR_NEWER
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MeilingShippedChartTests
    {
        private static string Root()
        {
            var dir=new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while(dir!=null && !File.Exists(Path.Combine(dir.FullName,"Assets/Rhythm/Charts/meiling-theme-game.json"))) dir=dir.Parent;
            Assert.That(dir,Is.Not.Null); return dir!.FullName;
        }
        private static ChartDraftPlan Plan()
        {
        return new ChartDraftPlan { Bpm = 143, OffsetSeconds = 0.119, LengthBeats = 284,
            Sections = new[] {
                Section(16,24,0.4), Section(24,32,0.4), Section(32,36,0.4),
                Section(58,66,0.5), Section(66,74,0.5), Section(74,82,0.5),
                Section(82,90,0.5), Section(90,98,0.5), Section(98,104,0.5),
                Section(126,134,0.55), Section(134,142,0.55), Section(142,150,0.55), Section(150,156,0.55),
                Section(192,200,0.6), Section(200,208,0.6), Section(208,217,0.6) },
            CirnoBeats = new[] {84.0}, Towers = new[] {
                new TowerSection {beat=40,plates=5,fromLeft=true},
                new TowerSection {beat=108,plates=8,fromLeft=false},
                new TowerSection {beat=160,plates=12,fromLeft=true} },
            MeilingFinale = new MeilingFinaleSection {beat=234} };
        }
        private static ChartDraftSection Section(double start,double end,double density) =>
            new ChartDraftSection { StartBeat=start, EndBeat=end, Density=density, OnBeatOnly=true, MaxOneBeatRun=4 };
        private static int FinaleBonus(RhythmSession s) => s.KungFu!.Bonus;
        internal static ChartData Load() => JsonSerializer.Deserialize<ChartData>(File.ReadAllText(Path.Combine(Root(),
            "Assets/Rhythm/Charts/meiling-theme-game.json")),new JsonSerializerOptions{IncludeFields=true})!;
        [Test]
        public void Shipped_chart_preserves_the_plan_and_drafting_uses_the_slide_path()
        {
            var strength=JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(),"docs/charts/meiling-theme-game-accents.json"))).RootElement
                .GetProperty("strength").EnumerateArray().Select(v => v.GetDouble()).ToArray();
            var actual=Load(); var expected=ChartDrafter.Draft(strength,Plan());
            var options=new JsonSerializerOptions{IncludeFields=true};
            Assert.That(expected.events.Select(e=>(e.beat,e.kind)),Is.EqualTo(actual.events.Select(e=>(e.beat,e.kind))));
            Assert.That(ChartValidator.Validate(expected),Is.Empty);
            Assert.That(JsonSerializer.Serialize(expected,options),Is.EqualTo(JsonSerializer.Serialize(ChartDrafter.Draft(strength,Plan()),options)));
            Assert.That(ChartValidator.Validate(actual),Is.Empty);
            Assert.That(actual.tempos.Single().bpm,Is.EqualTo(143)); Assert.That(actual.offsetSeconds,Is.EqualTo(0.119));
            Assert.That(actual.lengthBeats,Is.EqualTo(284)); Assert.That(actual.fevers,Is.Empty);
            Assert.That(actual.events.Length+12,Is.InRange(70,78)); Assert.That(actual.events.Length+12,Is.EqualTo(73));
            Assert.That(actual.events.All(e => e.beat%1==0 && (e.kind=="dish" || e.kind=="cirno")),Is.True);
            Assert.That(actual.events.Where(e => e.kind=="cirno").Select(e => e.beat),Is.EqualTo(new[]{84.0}));
            Assert.That(actual.events.First().beat,Is.InRange(16.0,20.0));
            int run=1;
            for(int i=1;i<actual.events.Length;i++)
            {
                run=actual.events[i].beat-actual.events[i-1].beat==1 ? run+1 : 1;
                Assert.That(run,Is.LessThanOrEqualTo(4));
            }
            foreach(var section in Plan().Sections)
                Assert.That(actual.events.Count(e => e.beat>=section.StartBeat && e.beat<section.EndBeat),
                    Is.EqualTo((int)Math.Round((section.EndBeat-section.StartBeat)*section.Density,MidpointRounding.AwayFromZero)));
            Assert.That(actual.events.All(e => Plan().Sections.Any(s => e.beat>=s.StartBeat && e.beat<s.EndBeat)),Is.True);
            Assert.That(actual.towers!.Select(t => (t.beat,t.plates,t.fromLeft)),Is.EqualTo(new[]{(40.0,5,true),(108.0,8,false),(160.0,12,true)}));
            Assert.That(actual.meilingFinale!.beat,Is.EqualTo(234));
            Assert.That(actual.events.All(e=>e.beat+RhythmConfig.HoldBeats<218 || e.kind=="dish" && e.beat<218),Is.True);
            var session=new RhythmSession(actual,42,NightCatalog.All[1]);
            for(int i=1;i<session.Notes.Count;i++)
            {
                var a=session.Notes[i-1]; var b=session.Notes[i];
                Assert.That(b.CloseTime-a.CloseTime,Is.GreaterThanOrEqualTo(60.0/143-1e-8));
                if(a.Tower!=null || b.Tower!=null) continue;
                Assert.That(Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Y-b.Y,2)),Is.InRange(300.0,700.0));
            }
        }
        [Test]
        public void Playing_every_shipped_note_gets_full_combo_and_three_automatic_stops()
        {
            var chart=Load(); var a=new RhythmSession(chart,42,NightCatalog.All[1]); var b=new RhythmSession(chart,42,NightCatalog.All[1]);
            var inputs=a.Notes.Where(n=>n.Tower==null || n.TowerIndex==0).Select(n => new PointerEvent(n.Id,PointerPhase.Down,n.X,n.Y,n.CloseTime))
                .Concat(a.Notes.Where(n => n.Kind==NoteKind.Hold).Select(n => new PointerEvent(n.Id,PointerPhase.Up,n.X,n.Y,n.CloseTime+n.HoldSeconds)))
                .Concat(a.Towers.SelectMany(t=>Enumerable.Range(1,32).Select(i=> {
                    double time=BeatMath.BeatToSeconds(chart,t.Beat+2+i/8.0); var p=t.TargetAt(time);
                    return new PointerEvent(t.Notes[0].Id,PointerPhase.Move,p.x,p.y,time);
                })))
                .OrderBy(e => e.Time).ToArray();
            double end=BeatMath.BeatToSeconds(chart,chart.lengthBeats); a.Step(end,inputs);
            foreach(var e in inputs) b.Step(e.Time,new[]{e}); b.Step(end,Array.Empty<PointerEvent>());
            Assert.That(a.Failed,Is.False); Assert.That(a.Finished,Is.True); Assert.That(a.MissCount,Is.Zero);
            Assert.That(a.Combo,Is.EqualTo(73)); Assert.That(a.MaxCombo,Is.EqualTo(73)); Assert.That(a.PerfectCount,Is.EqualTo(73));
            Assert.That(a.Accuracy,Is.EqualTo(1)); Assert.That(FinaleBonus(a),Is.EqualTo(3200));
            Assert.That(a.Score,Is.EqualTo(73*300+25*100+a.KungFu!.SupportedCount*200+(16-a.KungFu.SupportedCount)*50+3200));
            Assert.That(a.TimeStopCount,Is.EqualTo(3)); Assert.That(a.TimeStops.All(t => t.Kind==TimeStopKind.Tower),Is.True);
            Assert.That(a.Towers.All(t => t.State==MeilingTowerState.Supported),Is.True);
            Assert.That(a.ChargeEarnedCount,Is.Zero); Assert.That(a.Notes.Any(n => n.Status==NoteStatus.Removed),Is.False);
            Assert.That(a.BowStartTime,Is.EqualTo(BeatMath.BeatToSeconds(chart,272)));
            Assert.That(a.Score,Is.EqualTo(b.Score)); Assert.That(a.Mood,Is.EqualTo(b.Mood));
            Assert.That(a.TimeStops.Select(t => (t.StartTime,t.EndTime)),Is.EqualTo(b.TimeStops.Select(t => (t.StartTime,t.EndTime))));
            var achievements=RhythmAchievements.Evaluate(a);
            Assert.That((achievements & NightAchievement.FullCombo)!=0,Is.True);
            Assert.That((achievements & NightAchievement.TwoTimeStops)!=0,Is.True);
        }
    }
}
#endif
