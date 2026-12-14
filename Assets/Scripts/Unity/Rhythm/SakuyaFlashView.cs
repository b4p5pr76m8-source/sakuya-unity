#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using Motion = Sakuya.Rhythm.Motion;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class SakuyaFlashView
    {
        private sealed class Flash
        {
            public double Start;
            public Vector2 Position;
            public RhythmDisc Disc = null!;
            public RawImage Dash = null!;
            public RawImage? Punished;
            public Vector2 PunishedPosition;
            public bool IsCirno;
        }
        private readonly List<Flash> flashes = new List<Flash>();
        private readonly RectTransform root, outside;
        private readonly RhythmArt art;
        private readonly Material material;
        public SakuyaFlashView(Transform parent, RectTransform outside, RhythmArt art, Material material)
        { root = RhythmVisualUi.Layer(parent,"SakuyaFlashes"); this.outside = outside; this.art = art; this.material = material; }
        public void Clear()
        {
            foreach (var f in flashes) Remove(f);
            flashes.Clear();
        }
        private static void Remove(Flash f)
        {
            UnityEngine.Object.Destroy(f.Disc.gameObject); UnityEngine.Object.Destroy(f.Dash.gameObject);
            if (f.Punished != null) UnityEngine.Object.Destroy(f.Punished.gameObject);
        }
        public void Judge(RhythmSession session, JudgeEvent e, double time)
        {
            Note n = session.Notes[e.NoteId];
            if (n.TroubleId < 0 || e.Result == Judgement.Miss) return;
            var f = new Flash { Start = session.WorldTime(time), Position = new Vector2((float)e.X,(float)e.Y) };
            f.Disc = RhythmVisualUi.Disc(root,"LocalMonochrome",f.Position,RhythmUnityConfig.FlashRadius,Color.white,material);
            f.Dash = RhythmVisualUi.Raw(root,"SakuyaDash",art.SakuyaDash,material);
            Trouble trouble = session.Troubles[n.TroubleId];
            f.IsCirno = trouble.Kind == "cirno";
            if (f.IsCirno)
            {
                f.PunishedPosition = new Vector2((float)RhythmConfig.WindowX-RhythmUnityConfig.WindowGlass.x,
                    (float)RhythmConfig.WindowY-RhythmUnityConfig.WindowGlass.y);
                f.Punished = RhythmVisualUi.Raw(outside,"Punished",art.PunishedCirno,material);
            }
            flashes.Add(f);
        }
        public void Present(double world)
        {
            for (int i = flashes.Count-1; i >= 0; i--)
            {
                Flash f = flashes[i]; float elapsed = (float)Math.Max(0,world-f.Start);
                if (elapsed >= RhythmUnityConfig.PunishedSeconds) { Remove(f); flashes.RemoveAt(i); continue; }
                RhythmVisualUi.Alpha(f.Disc,elapsed < RhythmUnityConfig.FlashSeconds ? RhythmUnityConfig.FlashAlpha : 0);
                float dash = Mathf.Clamp01(elapsed/RhythmUnityConfig.DashSeconds);
                float side = f.Position.x < RhythmUnityConfig.ScreenSize.x/2 ? 1 : -1;
                RhythmVisualUi.Place(f.Dash,dash < RhythmUnityConfig.DashCatchFraction ? art.SakuyaDash : art.SakuyaCatch,f.Position.x+side*(RhythmUnityConfig.DashOffsetX+dash*RhythmUnityConfig.DashTravel),f.Position.y,RhythmUnityConfig.DashHeight,1-dash);
                if (f.Punished != null)
                {
                    float progress = elapsed/RhythmUnityConfig.PunishedSeconds;
                    RhythmVisualUi.Place(f.Punished,art.PunishedCirno,f.PunishedPosition.x,f.PunishedPosition.y-(float)Motion.Pulse(progress)*RhythmUnityConfig.PunishedHop,RhythmUnityConfig.PunishedHeight,1-progress);
                }
            }
        }
    }
}
