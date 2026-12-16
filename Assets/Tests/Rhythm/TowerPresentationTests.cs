#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class TowerPresentationTests
    {
        [TestCase(600.0)]
        [TestCase(672.0)]
        public void Character_sole_stays_on_the_floor_at_both_sizes(double height)
        {
            double center=TowerPresentation.CenterY(967,height,1024,960);
            var sole=TowerPresentation.ImagePoint(500,center,height,1024,512,960,false);
            Assert.That(sole.y,Is.EqualTo(967).Within(0.000001));
        }
        [Test]
        public void Palm_mirrors_about_the_character_center()
        {
            var a=TowerPresentation.ImagePoint(500,700,600,1024,660,645,false);
            var b=TowerPresentation.ImagePoint(500,700,600,1024,660,645,true);
            Assert.That(a.x+b.x,Is.EqualTo(1000)); Assert.That(a.y,Is.EqualTo(b.y));
        }
        [TestCase(false,30)]
        [TestCase(true,-30)]
        public void Plate_base_moves_thirty_screen_pixels_forward_from_the_palm(bool flip,double offset)
        {
            var palm=TowerPresentation.ImagePoint(500,700,600,1024,660,645,flip);
            var plate=TowerPresentation.PlateBase(500,700,600,1024,660,645,30,flip);
            Assert.That(plate.x-palm.x,Is.EqualTo(offset).Within(1e-8));
            Assert.That(plate.y,Is.EqualTo(palm.y));
            var mirrored=TowerPresentation.PlateBase(500,700,600,1024,660,645,30,!flip);
            Assert.That(plate.x+mirrored.x,Is.EqualTo(1000).Within(1e-8));
        }
        [Test]
        public void Twelve_plates_bend_from_a_fixed_base_and_limit_the_top_shift()
        {
            var bottom=TowerPresentation.PlateOffset(0,12,1.5,150,RhythmConfig.TowerGap(12));
            var middle=TowerPresentation.PlateOffset(5,12,1.5,150,RhythmConfig.TowerGap(12));
            var top=TowerPresentation.PlateOffset(11,12,1.5,150,RhythmConfig.TowerGap(12));
            Assert.That(bottom,Is.EqualTo((0.0,0.0)));
            Assert.That(middle.x,Is.GreaterThan(0).And.LessThan(top.x/2));
            Assert.That(top,Is.EqualTo((150.0,-360.0)));
            Assert.That(TowerPresentation.PlateOffset(11,12,-2,150,RhythmConfig.TowerGap(12)).x,Is.EqualTo(-150));
            Assert.That(TowerPresentation.PlateOffset(11,12,0,150,RhythmConfig.TowerGap(12)).x,Is.Zero);
        }
        [TestCase(-300,330)]
        [TestCase(900,900)]
        [TestCase(2000,1590)]
        public void Rubble_fits_inside_the_screen(double x,double expected) =>
            Assert.That(TowerPresentation.CollapseCenter(x,330,1590),Is.EqualTo(expected));
        [TestCase(true,400)] [TestCase(false,1520)]
        public void Serving_center_matches_the_spec(bool left,double x) =>
            Assert.That(TowerPresentation.ServeCenter(left),Is.EqualTo((x,620.0)));
        [TestCase(true)]
        [TestCase(false)]
        public void Calls_stay_behind_or_above_the_entire_character_and_inside_the_screen(bool fromLeft)
        {
            // Sweep both directions, including judgement-window travel and both hop extremes.
            for (double x=330;x<=1590;x+=5)
            for (double floor=949;floor<=967;floor+=18)
            {
                double y=TowerPresentation.CenterY(floor,600,1024,960);
                var p=TowerPresentation.CallPosition(x,y,600,fromLeft,620,110,16);
                Inside(p.x,p.y,620,110);
                Assert.That(Overlaps(p.x,p.y,620,110,x-300,y-300,600,600),Is.False,$"x={x}, left={fromLeft}");
                Assert.That(fromLeft ? p.x+310<x : p.x+310>x,Is.True);

            }
        }
        [TestCase(true)]
        [TestCase(false)]
        public void Crash_calls_avoid_the_embedded_tower_and_start_feedback(bool fromLeft)
        {
            for (double x=330;x<=1590;x+=5)
            {
                var p=TowerPresentation.CrashCallPosition(x,640,1024,fromLeft,620,110,16);
                Inside(p.x,p.y,620,110);
                double towerLeft=x+(294.0-512)*640/1024;
                double towerRight=x+(754.0-512)*640/1024;
                Assert.That(Overlaps(p.x,p.y,620,110,towerLeft,370,towerRight-towerLeft,640),Is.False);
                var note=RhythmConfig.TowerPathPosition(5,0,true);
                double nx=fromLeft ? note.x : 1920-note.x;
                // Only the starting tap has an expanding feedback ring.
                const double radius=72+110+3;
                Assert.That(Overlaps(p.x,p.y,620,110,nx-radius,note.y-radius,radius*2,radius*2),Is.False);
            }
        }
        [Test]
        public void Rotated_shards_never_cover_the_face_or_leave_the_screen_at_any_collapse_x()
        {
            for (double x=330;x<=1590;x+=5)
            for (int i=0;i<3;i++)
            {
                double angle=(i-1)*28;
                var p=TowerPresentation.ShardPosition(x,i,150,angle,16,690,640,1024);
                double radians=angle*System.Math.PI/180;
                double extent=75*(System.Math.Abs(System.Math.Cos(radians))+System.Math.Abs(System.Math.Sin(radians)));
                Inside(p.x-extent,p.y-extent,extent*2,extent*2);
                double faceX=x+(80.0-512)*640/1024;
                double faceY=690+(620.0-512)*640/1024;
                Assert.That(Overlaps(p.x-extent,p.y-extent,extent*2,extent*2,faceX,faceY,
                    (460.0-80)*640/1024,(950.0-620)*640/1024),Is.False,$"x={x}, shard={i}");
            }
        }
        private static void Inside(double x,double y,double width,double height)
        {
            Assert.That(x,Is.GreaterThanOrEqualTo(16));
            Assert.That(y,Is.GreaterThanOrEqualTo(16));
            Assert.That(x+width,Is.LessThanOrEqualTo(1904.000001));
            Assert.That(y+height,Is.LessThanOrEqualTo(1064.000001));
        }
        private static bool Overlaps(double x,double y,double w,double h,double ox,double oy,double ow,double oh) =>
            x<ox+ow && x+w>ox && y<oy+oh && y+h>oy;
    }
}
