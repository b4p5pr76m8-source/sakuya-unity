#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MenuLayoutTests
    {
        [TestCase(2340,1080,1,0,0)]
        [TestCase(1920,1080,1920.0/2340,0,1080-1080.0*1920/2340)]
        [TestCase(1440,1080,1440.0/2340,0,1080-1080.0*1440/2340)]
        [TestCase(2800,1080,1,230,0)]
        public void Scales_and_aligns_to_top_or_bottom(double w,double h,double scale,double x,double bottom)
        {
            var l = new RhythmMenuLayout(w,h,0,w);
            Assert.That(l.Scale,Is.EqualTo(scale).Within(1e-9));
            Assert.That(l.OriginX,Is.EqualTo(x).Within(1e-9));
            Assert.That(l.TopY,Is.EqualTo(0)); Assert.That(l.BottomY,Is.EqualTo(bottom).Within(1e-9));
            Assert.That(l.LeftShift(100),Is.EqualTo(0)); Assert.That(l.RightShift(2280),Is.EqualTo(0));
        }
        [TestCase(2340,160,170)] [TestCase(1920,130,140)] [TestCase(1440,100,105)]
        public void Notches_move_only_the_overflow(double width,double left,double right)
        {
            var l = new RhythmMenuLayout(width,1080,left,width-right);
            double dx = l.LeftShift(100), rx = l.RightShift(2280);
            Assert.That(l.OriginX+(100+dx)*l.Scale,Is.EqualTo(left+RhythmConfig.MenuSafePadding*l.Scale).Within(1e-8));
            Assert.That(l.OriginX+(2280+rx)*l.Scale,Is.EqualTo(width-right-RhythmConfig.MenuSafePadding*l.Scale).Within(1e-8));
            Assert.That(l.LeftShift(400),Is.EqualTo(0)); Assert.That(l.RightShift(1800),Is.EqualTo(0));
        }
        [Test] public void Wide_screen_gutters_absorb_notches_without_moving_text()
        {
            var l = new RhythmMenuLayout(2800,1080,150,2650);
            Assert.That(l.LeftShift(100),Is.EqualTo(0)); Assert.That(l.RightShift(2280),Is.EqualTo(0));
        }
    }
}
