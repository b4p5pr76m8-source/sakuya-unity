#nullable enable
using System;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MotionTests
    {
        [TestCase(0,FoodKind.Salad)]
        [TestCase(16,FoodKind.Salad)]
        [TestCase(63.5,FoodKind.Salad)]
        [TestCase(64,FoodKind.Soup)]
        [TestCase(127.5,FoodKind.Soup)]
        [TestCase(128,FoodKind.Steak)]
        [TestCase(399.5,FoodKind.Steak)]
        [TestCase(400,FoodKind.Pudding)]
        [TestCase(412,FoodKind.Pudding)]
        public void Food_follows_the_judgement_beat(double beat, FoodKind expected) =>
            Assert.That(FoodCourse.AtJudgementBeat(beat),Is.EqualTo(expected));

        [TestCase(64,FoodKind.Soup)]
        [TestCase(128,FoodKind.Steak)]
        [TestCase(400,FoodKind.Pudding)]
        public void Course_boundaries_survive_song_time_conversion(double beat, FoodKind expected)
        {
            var chart = new ChartData { offsetSeconds = RhythmConfig.DefaultOffsetSeconds,
                tempos = new[] { new TempoPoint { beat = 0, bpm = RhythmConfig.DefaultBpm } } };
            double converted = BeatMath.SecondsToBeat(chart,BeatMath.BeatToSeconds(chart,beat));
            Assert.That(FoodCourse.AtJudgementBeat(converted),Is.EqualTo(expected));
        }

        [TestCase(-0.5,1)]
        [TestCase(0,0)]
        [TestCase(0.499,0)]
        [TestCase(0.5,1)]
        [TestCase(0.999,1)]
        [TestCase(1,0)]
        public void Walk_changes_frame_twice_per_beat(double beat, int expected) =>
            Assert.That(Motion.WalkFrame(beat),Is.EqualTo(expected));

        [Test]
        public void Delivery_arc_clamps_to_endpoints_and_rises_at_midpoint()
        {
            Assert.That(Motion.Arc((100,200),(900,700),-1,100),Is.EqualTo((100.0,200.0)));
            Assert.That(Motion.Arc((100,200),(900,700),0.5,100),Is.EqualTo((500.0,350.0)));
            Assert.That(Motion.Arc((100,200),(900,700),2,100),Is.EqualTo((900.0,700.0)));
        }

        [TestCase(860,790,720,560,420)] // Left delivery.
        [TestCase(1060,790,304,560,420)] // Mirrored right delivery.
        [TestCase(960,785,512,730,560)] // Seated Remilia's hands.
        public void Character_anchor_lands_on_the_destination(double x, double y, double anchorX, double anchorY, double height)
        {
            var center = Motion.CenterForPalm(x,y,anchorX,anchorY,1024,height);
            Assert.That(center.x+(anchorX-512)*height/1024,Is.EqualTo(x).Within(1e-9));
            Assert.That(center.y+(anchorY-512)*height/1024,Is.EqualTo(y).Within(1e-9));
        }
        [TestCase(300,true)]
        [TestCase(960,true)]
        [TestCase(961,false)]
        [TestCase(1620,false)]
        public void Fairy_faces_its_direction_of_travel(double targetX, bool right)
        {
            var chart = new ChartData
            {
                tempos = new[] { new TempoPoint { beat = 0, bpm = 120 } }, lengthBeats = 32,
                events = new[] { new ChartEvent { beat = 8, kind = "dish", x = targetX, y = 420 } }
            };
            var t = new RhythmSession(chart,42).Troubles[0];
            Assert.That(t.FacesRight,Is.EqualTo(right));
            double start = t.FairyAt(t.StartTime).x, later = t.FairyAt(t.StartTime+t.BeatSeconds).x;
            Assert.That(later > start,Is.EqualTo(t.FacesRight));
            var hand = t.PlateAt(t.StartTime+t.BeatSeconds);
            Assert.That(hand.x,Is.EqualTo(later+(right ? 1 : -1)*55.078125).Within(1e-9));
            Assert.That(hand.y,Is.EqualTo(831.09375));
            double launch = t.CloseTime-RhythmConfig.StumbleLeadBeats*t.BeatSeconds;
            Assert.That(t.PlateAt(launch-1e-8).x,Is.EqualTo(t.PlateAt(launch).x).Within(1e-5));
            Assert.That(t.PlateAt(t.CloseTime),Is.EqualTo((targetX,420.0)));
        }
        [TestCase(0,0)]
        [TestCase(0.25,1)]
        [TestCase(0.5,0)]
        [TestCase(0.75,1)]
        [TestCase(1,0)]
        public void Hop_peaks_twice_per_beat(double beat, double expected) =>
            Assert.That(Motion.Hop(beat),Is.EqualTo(expected).Within(1e-10));
        [Test]
        public void Motion_is_periodic_bounded_and_supports_negative_intro_beats()
        {
            for (int i = -200; i < 200; i++)
            {
                double beat = i/37.0;
                Assert.That(Motion.Hop(beat),Is.InRange(0.0,1.0));
                Assert.That(Motion.Hop(beat+1),Is.EqualTo(Motion.Hop(beat)).Within(1e-10));
                Assert.That(Motion.Sway(beat),Is.InRange(-1.0,1.0));
                Assert.That(Motion.Sway(beat+1),Is.EqualTo(Motion.Sway(beat)).Within(1e-10));
                Assert.That(Motion.Float(beat,4),Is.EqualTo(Motion.Float(beat+4,4)).Within(1e-10));
            }
            Assert.That(Motion.Sway(0.25),Is.EqualTo(1).Within(1e-10));
            Assert.That(Motion.Sway(0.75),Is.EqualTo(-1).Within(1e-10));
        }
        [Test]
        public void Reaction_hops_once_and_stops()
        {
            Assert.That(Motion.Pulse(-1),Is.Zero); Assert.That(Motion.Pulse(0),Is.Zero);
            Assert.That(Motion.Pulse(0.5),Is.EqualTo(1));
            Assert.That(Motion.Pulse(1),Is.Zero); Assert.That(Motion.Pulse(2),Is.Zero);
            Assert.That(Motion.Clamp(-1),Is.Zero); Assert.That(Motion.Clamp(2),Is.EqualTo(1));
        }
        [Test]
        public void Carried_plate_offset_rotates_with_the_fairy()
        {
            var a = Motion.RotateOffset(60,-180,0);
            Assert.That(a,Is.EqualTo((60.0,-180.0)));
            var b = Motion.RotateOffset(60,-180,90);
            Assert.That(b.x,Is.EqualTo(180).Within(1e-9));
            Assert.That(b.y,Is.EqualTo(60).Within(1e-9));
            var mirrored = Motion.RotateOffset(-60,-180,-12);
            var right = Motion.RotateOffset(60,-180,12);
            Assert.That(mirrored.x,Is.EqualTo(-right.x).Within(1e-9));
            Assert.That(mirrored.y,Is.EqualTo(right.y).Within(1e-9));
        }
    }
}
