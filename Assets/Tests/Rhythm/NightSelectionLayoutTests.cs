#nullable enable
using System;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class NightSelectionLayoutTests
    {
        private const double Cx=1824,Cy=516;
        [Test]
        public void SelectedPlayableRowIsLargeAndTheRestStaySmall()
        {
            foreach(int selected in new[]{0,1})
            {
                var rows=NightSelectionLayout.Rows(new[]{true,true,false,false,false},selected);
                double[] heights={132,132,100,100,100}; heights[selected]=236;
                for(int i=0;i<5;i++) { Assert.That(rows[i].Height,Is.EqualTo(heights[i])); Assert.That(rows[i].Weight,Is.EqualTo(i==selected ? 1 : 0)); }
                Assert.That(rows[0].Top,Is.EqualTo(160)); Assert.That(rows[4].Top+rows[4].Height,Is.EqualTo(890).Within(1e-8));
            }
            var half=NightSelectionLayout.Rows(new[]{true,true,false,false,false},0.5);
            Assert.That(half[0].Height,Is.EqualTo(184)); Assert.That(half[1].Height,Is.EqualTo(184));
        }
        [Test]
        public void AllPlayableCombinationsFitWithoutOverlap()
        {
            for(int bits=1;bits<32;bits++) for(double p=0;p<=4;p+=0.25)
            {
                var playable=new bool[5]; for(int i=0;i<5;i++) playable[i]=(bits & (1<<i))!=0;
                var rows=NightSelectionLayout.Rows(playable,p);
                Assert.That(rows[0].Top,Is.EqualTo(160)); Assert.That(rows[4].Top+rows[4].Height,Is.LessThanOrEqualTo(890.000001));
                for(int i=0;i<5;i++)
                {
                    Assert.That(rows[i].Height,Is.GreaterThan(0));
                    if(i>0) Assert.That(rows[i].Top-(rows[i-1].Top+rows[i-1].Height),Is.InRange(14-1e-8,22+1e-8));
                }
            }
        }
        [Test]
        public void ArcAndStrokeRemainConcentricAtEveryHeight()
        {
            const double dialRim=1344*484.0/1000;
            for(double y=160;y<=890;y++)
            {
                double x=NightSelectionLayout.ArcX(y,Cx,Cy);
                double radius=Math.Sqrt((x-Cx)*(x-Cx)+(y-Cy)*(y-Cy));
                Assert.That(radius-dialRim,Is.EqualTo(724-dialRim).Within(1e-8));
                Assert.That(x-NightSelectionLayout.LeftX(y,Cx,Cy,0),Is.EqualTo(925).Within(1e-8));
                foreach(bool left in new[]{false,true}) foreach(double offset in new[]{-4.0,4.0,20.0})
                {
                    double px=NightSelectionLayout.ContourX(y,Cx,Cy,0,offset,left), cx=Cx-(left ? 925 : 0);
                    Assert.That(Math.Sqrt((px-cx)*(px-cx)+(y-Cy)*(y-Cy)),Is.EqualTo(724+(left ? offset : -offset)).Within(1e-8));
                }
            }
        }
        [TestCase(2340,1080,300)]
        [TestCase(1440,1080,200)]
        [TestCase(2800,1080,300)]
        public void SafeAreaMovesOnlyLeftEdge(double width,double height,double safeLeft)
        {
            var layout=new RhythmMenuLayout(width,height,safeLeft,width);
            double inset=layout.LeftShift(Cx-724-925);
            for(double y=160;y<=890;y++)
            {
                double left=NightSelectionLayout.LeftX(y,Cx,Cy,inset), right=NightSelectionLayout.ContourX(y,Cx,Cy,inset,0,false);
                Assert.That(layout.OriginX+left*layout.Scale,Is.GreaterThanOrEqualTo(safeLeft+24*layout.Scale-1e-8));
                Assert.That(right,Is.EqualTo(NightSelectionLayout.ArcX(y,Cx,Cy)).Within(1e-8));
                Assert.That(left,Is.LessThan(right));
            }
        }
        [TestCase(false)] [TestCase(true)]
        public void NeedleStartsAtTwelveAndOnlyTurnsClockwise(bool title)
        {
            var rows=NightSelectionLayout.Rows(new[]{true,true,true,true,true},2);
            foreach(var row in rows)
            {
                double target=NightSelectionLayout.TargetAngle(row.Center,Cx,Cy), start=NightSelectionLayout.NeedleStart(title);
                Assert.That(NightSelectionLayout.NeedleAngle(start,target,title),Is.Zero);
                Assert.That(NightSelectionLayout.NeedleAngle(start+0.5,target,title),Is.EqualTo(target).Within(1e-8));
                double rad=target*Math.PI/180;
                Assert.That(Cy-Math.Cos(rad)*724,Is.EqualTo(row.Center).Within(1e-8));
                Assert.That(Cx+Math.Sin(rad)*724,Is.EqualTo(NightSelectionLayout.ArcX(row.Center,Cx,Cy)).Within(1e-8));
                double previous=0;
                for(int i=0;i<=2000;i++)
                {
                    double angle=NightSelectionLayout.NeedleAngle(i/1000.0,target,title);
                    Assert.That(angle,Is.GreaterThanOrEqualTo(previous)); Assert.That(angle,Is.LessThanOrEqualTo(target)); previous=angle;
                }
                Assert.That(NightSelectionLayout.ArrivalFlash(start+0.499,title),Is.Zero);
                Assert.That(NightSelectionLayout.ArrivalFlash(start+0.5,title),Is.EqualTo(1).Within(1e-8));
                Assert.That(NightSelectionLayout.ArrivalFlash(start+0.75,title),Is.Zero.Within(1e-8));
            }
        }
        [TestCase(false,0)] [TestCase(true,1.1)]
        public void RowsStaggerAndAllSettleTogether(bool title,double start)
        {
            for(int i=0;i<5;i++)
            {
                Assert.That(NightSelectionLayout.RowEntrance(start+i*0.04,i,title),Is.Zero.Within(1e-8));
                Assert.That(NightSelectionLayout.RowEntrance(start+0.4,i,title),Is.EqualTo(1).Within(1e-8));
            }
            Assert.That(NightSelectionLayout.RowEntrance(start+0.2,0,title),Is.GreaterThan(NightSelectionLayout.RowEntrance(start+0.2,4,title)));
        }
        [TestCase(0,0)] [TestCase(150,-200)]
        public void KnifeCenterFollowsTheVisibleTile(double inset,double travel)
        {
            var row=new NightSelectionRow(160,216);
            double left=NightSelectionLayout.LeftX(row.Center,Cx,Cy,inset)+travel;
            double right=NightSelectionLayout.ArcX(row.Center,Cx,Cy)+travel;
            double x=NightSelectionLayout.CenterX(row,Cx,Cy,inset,travel);
            Assert.That(x,Is.EqualTo((left+right)/2).Within(1e-8));
            Assert.That(NightSelectionLayout.CutY(x,x,row.Center),Is.EqualTo(268));
        }
        [TestCase(160,216,0)] [TestCase(526,104,150)] [TestCase(774,104,0)]
        public void HaloCornersAreCirclesAndSidesFollowArcNormals(double top,double height,double inset)
        {
            var row=new NightSelectionRow(top,height);
            const int arcs=64, corners=12;
            var source=NightSelectionLayout.GlowContour(row,Cx,Cy,inset,0,arcs,corners);
            foreach(double distance in new[]{4.0,16.0,44.0})
            {
                var expanded=NightSelectionLayout.GlowContour(row,Cx,Cy,inset,distance,arcs,corners);
                Assert.That(expanded.Length,Is.EqualTo(source.Length));
                for(int i=0;i<expanded.Length;i++)
                {
                    double dx=expanded[i].x-source[i].x, dy=expanded[i].y-source[i].y;
                    Assert.That(Math.Sqrt(dx*dx+dy*dy),Is.EqualTo(distance).Within(1e-8));
                }
                int[] starts={0,corners+arcs,2*(corners+1)+arcs-1,3*(corners+1)+2*(arcs-1)};
                foreach(int start in starts)
                    for(int i=start;i<=start+corners;i++)
                    {
                        Assert.That(source[i].x,Is.EqualTo(source[start].x).Within(1e-8));
                        Assert.That(source[i].y,Is.EqualTo(source[start].y).Within(1e-8));
                    }
                // The right and translated left arcs remain concentric with their original circles.
                for(int i=corners+1;i<corners+arcs;i++)
                {
                    double dx=expanded[i].x-Cx, dy=expanded[i].y-Cy;
                    Assert.That(Math.Sqrt(dx*dx+dy*dy),Is.EqualTo(724-distance).Within(1e-8));
                }
            }
        }
        [Test]
        public void HaloFalloffDecreasesSmoothlyToZeroAtItsExtent()
        {
            Assert.That(NightSelectionLayout.GlowFalloff(0,40,12),Is.EqualTo(1).Within(1e-8));
            Assert.That(NightSelectionLayout.GlowFalloff(12,40,12),Is.EqualTo(Math.Exp(-0.5)).Within(1e-8));
            double previous=1;
            for(int i=1;i<=400;i++)
            {
                double value=NightSelectionLayout.GlowFalloff(i/10.0,40,12);
                Assert.That(value,Is.InRange(0.0,previous)); previous=value;
            }
            Assert.That(previous,Is.Zero);
            Assert.That(NightSelectionLayout.GlowFalloff(40.1,40,12),Is.Zero);
            Assert.That(NightSelectionLayout.GlowFalloff(39.99,40,12),Is.LessThan(0.000001));
        }
        [Test]
        public void KnifeLineCrossesEverySelectedTileCenterAndKeepsItsSlope()
        {
            for(int count=1;count<=5;count++)
            {
                var p=new bool[5]; for(int i=0;i<count;i++) p[i]=true;
                foreach(var row in NightSelectionLayout.Rows(p,count-1))
                {
                    double x=NightSelectionLayout.CenterX(row,Cx,Cy,0);
                    Assert.That(NightSelectionLayout.CutY(x,x,row.Center),Is.EqualTo(row.Center));
                    Assert.That(NightSelectionLayout.CutY(-60,x,row.Center)-NightSelectionLayout.CutY(1250,x,row.Center),Is.EqualTo(155).Within(1e-8));
                    Assert.That(NightSelectionLayout.Contains(x,row.Center,row,Cx,Cy,0),Is.True);
                    Assert.That(NightSelectionLayout.Contains(NightSelectionLayout.ArcX(row.Center,Cx,Cy)+1,row.Center,row,Cx,Cy,0),Is.False);
                }
            }
        }
    }
}
