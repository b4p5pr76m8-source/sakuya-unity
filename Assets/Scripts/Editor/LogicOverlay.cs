#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Unity;
using UnityEditor;
using UnityEngine;
namespace Sakuya.Editor
{
    public static class LogicOverlay
    {
        private const string Menu = "Tools/Sakuya/Show Logic Overlay";
        private static bool visible;
        [MenuItem(Menu)]
        public static void Toggle() { visible = !visible; UnityEditor.Menu.SetChecked(Menu,visible); SceneView.RepaintAll(); }
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(Bootstrap bootstrap, GizmoType type)
        {
            if (!visible) return;
            ViewSpace? space = bootstrap.Space;
            if (space == null)
            {
                var rig = bootstrap.GetComponent<RoomCameraRig>();
                if (rig == null || rig.RoomCamera == null) return;
                rig.Refresh(); space = new ViewSpace(rig.RoomCamera);
            }
            Gizmos.color = Color.yellow;
            Box(space,Config.StrokeBounds.MinX,Config.StrokeBounds.MinY,Config.StrokeBounds.MaxX-Config.StrokeBounds.MinX,Config.StrokeBounds.MaxY-Config.StrokeBounds.MinY);
            Box(space,Config.StrokeCurtain.MinX,Config.StrokeCurtain.MinY,Config.StrokeCurtain.MaxX-Config.StrokeCurtain.MinX,Config.StrokeCurtain.MaxY-Config.StrokeCurtain.MinY);
            Box(space,Config.Layout.Cupboard.X,Config.Layout.Cupboard.Y,Config.Layout.Cupboard.Width,Config.Layout.Cupboard.Height);
            Line(space,new Point(Config.Zero,Config.TableBackY),new Point(Config.VirtualWidth,Config.TableBackY));
            Line(space,new Point(Config.Zero,Config.Layout.FloorY),new Point(Config.VirtualWidth,Config.Layout.FloorY));
            Box(space,RoomSettings.Window.x,RoomSettings.Window.y,RoomSettings.Window.width,RoomSettings.Window.height);
            Circle(space,Config.HeadSeat.X,Config.HeadSeat.Y,Config.Layout.SlotRadius);
            foreach (var candle in Config.Candelabra.Placements)
            {
                double width = candle.Height*Config.Candelabra.SourceWidth/Config.Candelabra.SourceHeight;
                Box(space,candle.X-width*Config.Half,candle.Y-candle.Height,width,candle.Height);
            }
            foreach (var slot in Config.Layout.Slots) Circle(space,slot.X,slot.Y,Config.Layout.SlotRadius);
            Circle(space,Config.Layout.Clock.X,Config.Layout.Clock.Y,Config.Layout.Clock.Radius);
            Circle(space,Config.Layout.Clock.X,Config.Layout.Clock.Y,Config.WindStartRadius);
            Box(space,Config.ScreenButtons.Start.X,Config.ScreenButtons.Start.Y,Config.ScreenButtons.Start.Width,Config.ScreenButtons.Start.Height);
            Box(space,Config.ScreenButtons.Retry.X,Config.ScreenButtons.Retry.Y,Config.ScreenButtons.Retry.Width,Config.ScreenButtons.Retry.Height);
            Box(space,Config.ScreenButtons.Title.X,Config.ScreenButtons.Title.Y,Config.ScreenButtons.Title.Width,Config.ScreenButtons.Title.Height);
            if (!Application.isPlaying || bootstrap.State == null) return;
            Gizmos.color = Color.cyan;
            foreach (var t in bootstrap.State.Troubles)
            {
                if (t is DishTrouble dish && t.Status == TroubleStatus.Active)
                    foreach (var p in dish.Plates) if (p.Status == PlateStatus.Flying) Circle(space,p.X,p.Y,Config.StrokeReach);
                if (t is MarisaTrouble marisa && t.Status == TroubleStatus.Active) Circle(space,marisa.X,marisa.Y,Config.MarisaReach);
                if (t is ChandelierTrouble chandelier && t.Status == TroubleStatus.Active) Circle(space,chandelier.X,chandelier.Y,Config.Chandelier.RingRadius);
            }
            foreach (var b in bootstrap.State.Barriers) Line(space,b.A,b.B);
        }
        private static void Line(ViewSpace s, Point a, Point b) => Gizmos.DrawLine(s.ToWorld(a.X,a.Y,UnityConfig.OverlayDepth),s.ToWorld(b.X,b.Y,UnityConfig.OverlayDepth));
        private static void Box(ViewSpace s,double x,double y,double w,double h)
        {
            Line(s,new Point(x,y),new Point(x+w,y)); Line(s,new Point(x+w,y),new Point(x+w,y+h));
            Line(s,new Point(x+w,y+h),new Point(x,y+h)); Line(s,new Point(x,y+h),new Point(x,y));
        }
        private static void Circle(ViewSpace s,double x,double y,double radius)
        {
            for (int i = Config.Zero; i < UnityConfig.CircleSegments; i++)
            {
                double a = Config.FullCircle*i/UnityConfig.CircleSegments, b = Config.FullCircle*(i+Config.One)/UnityConfig.CircleSegments;
                Line(s,new Point(x+Math.Cos(a)*radius,y+Math.Sin(a)*radius),new Point(x+Math.Cos(b)*radius,y+Math.Sin(b)*radius));
            }
        }
    }
}
