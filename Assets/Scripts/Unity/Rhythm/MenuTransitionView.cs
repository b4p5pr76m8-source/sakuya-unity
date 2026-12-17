#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class MenuTransitionView
    {
        private readonly MenuTransition transition = new MenuTransition();
        private readonly RectTransform root, blocker, titleRoot;
        private readonly Transform titleParent;
        private readonly int titleIndex;
        private readonly RhythmMenuUi ui;
        private readonly EpisodeCardView episode;
        private readonly MenuTransitionGraphic sector, edges, trail, rim, curtainLeft, curtainRight, flash;
        private readonly UnityEngine.UI.Image fade;
        private readonly LoadingView loading;
        private readonly RawImage knife;
        private readonly CutCopy upper, lower;
        private readonly Vector3[] corners = new Vector3[4];
        private Action? swap;
        public bool BlocksInput => transition.BlocksInput;
        public MenuTransitionView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,TitleView title,EpisodeCardView episode)
        {
            this.ui=ui; this.episode=episode; titleRoot=title.Root; titleParent=titleRoot.parent; titleIndex=titleRoot.GetSiblingIndex();
            root=RhythmVisualUi.Layer(parent,"MenuTransition");
            var hit=ui.Fill(root,"BlockInput",new Rect(),Color.clear); hit.raycastTarget=true; blocker=hit.rectTransform;
            sector=Make(root,"OldTitleSector",MenuTransitionShape.Sector);
            sector.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            loading=new LoadingView(sector.transform,ui,text);
            upper=new CutCopy(episode.Selection,true); lower=new CutCopy(episode.Selection,false);
            rim=Make(episode.Design,"RimLight",MenuTransitionShape.Rim);
            rim.rectTransform.SetSiblingIndex(1); // In front of the dial, behind Sakuya.
            trail=Make(episode.Design,"KnifeTrail",MenuTransitionShape.Trail);
            knife=RhythmVisualUi.RawRect(episode.Design,"MenuKnife",art.KnifeFly,new Rect());
            // Back to front: dial, rim, Left, cut copies, trail, knife, needle, Sakuya, speech.
            episode.ArrangeCutLayers(upper.Root,lower.Root,trail.transform,knife.transform);
            knife.rectTransform.pivot=RhythmUnityConfig.Center;
            knife.rectTransform.sizeDelta=Vector2.one*RhythmUnityConfig.TransitionKnifeSize;
            knife.rectTransform.localRotation=Quaternion.Euler(0,0,-(float)MenuTransition.KnifeAngle);
            edges=Make(root,"SweepEdges",MenuTransitionShape.Edges);
            curtainLeft=Make(root,"CurtainLeft",MenuTransitionShape.CurtainLeft);
            curtainRight=Make(root,"CurtainRight",MenuTransitionShape.CurtainRight);
            fade=ui.Fill(root,"Fade",new Rect(),RhythmUnityConfig.TransitionDark);
            flash=Make(root,"ButtonFlash",MenuTransitionShape.Flash);
            blocker.SetAsLastSibling();
            Hide();
        }
        private static MenuTransitionGraphic Make(Transform parent,string name,MenuTransitionShape shape)
        {
            var graphic=RhythmMenuUi.Graphic<MenuTransitionGraphic>(parent,name,new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            graphic.Shape=shape; return graphic;
        }
        public bool Begin(MenuTransitionKind kind,Action exchange)
        {
            if (!transition.Begin(kind)) return false;
            swap=exchange; root.gameObject.SetActive(true); root.SetAsLastSibling();
            if (kind==MenuTransitionKind.ClockSweep)
            {
                titleRoot.SetParent(sector.transform,false); titleRoot.SetAsFirstSibling(); loading.BringToFront();
            }
            if (kind==MenuTransitionKind.KnifeCut) { episode.PrepareCut(); upper.Capture(episode.KnifeCenterX,episode.KnifeCenterY); lower.Capture(episode.KnifeCenterX,episode.KnifeCenterY);
                trail.CutCenterX=episode.KnifeCenterX; trail.CutCenterY=episode.KnifeCenterY; }
            flash.Kind=kind;
            var pressed=ui.LastPressed;
            flash.FlashBounds=new Rect();
            if (pressed!=null && pressed.gameObject.activeInHierarchy)
            {
                pressed.GetWorldCorners(corners);
                Vector3 a=root.InverseTransformPoint(corners[1]), b=root.InverseTransformPoint(corners[3]);
                flash.FlashBounds=new Rect(a.x,-a.y,b.x-a.x,a.y-b.y);
            }
            Present(); return true;
        }
        public void Advance(double seconds,bool applicationPaused)
        {
            if (!transition.IsRunning) return;
            if (!applicationPaused) transition.Advance(seconds);
            if (transition.TakeSwap())
            {
                // The loading screen is opaque at the swap, so the title can simply go.
                var exchange=swap; swap=null; exchange?.Invoke();
            }
            Present();
            if (transition.Finished) Hide();
        }
        public void Fit(RhythmScreenSpace space)
        {
            space.FitViewport(blocker); loading.Fit(space); space.FitViewport(fade.rectTransform);
            space.FitViewport(curtainLeft.rectTransform); space.FitViewport(curtainRight.rectTransform);
            var v=space.Viewport; edges.Radius=sector.Radius=v.size.magnitude;
            edges.Center=sector.Center=loading.WatchCenter(root);
            if (transition.IsRunning) { sector.SetVerticesDirty(); edges.SetVerticesDirty(); }
        }
        public void KeepInFront() { if (transition.IsRunning) root.SetAsLastSibling(); }
        private void Present()
        {
            double t=transition.Elapsed; var kind=transition.Kind;
            bool clock=kind==MenuTransitionKind.ClockSweep, cut=kind==MenuTransitionKind.KnifeCut;
            sector.gameObject.SetActive(clock); edges.gameObject.SetActive(clock);
            curtainLeft.gameObject.SetActive(kind==MenuTransitionKind.Curtain); curtainRight.gameObject.SetActive(kind==MenuTransitionKind.Curtain);
            fade.gameObject.SetActive(kind==MenuTransitionKind.Fade);
            flash.gameObject.SetActive(kind!=MenuTransitionKind.Fade && kind!=MenuTransitionKind.KnifeCut);
            flash.Present(t);
            if (clock)
            {
                sector.Present(t); edges.Present(t); loading.Present(t);
                if (t>=RhythmConfig.MenuClockSwapAt) episode.PresentClockEntrance(t);
            }
            upper.Present(cut,t); lower.Present(cut,t);
            bool flying=cut && t>=RhythmConfig.MenuKnifeStart && t<RhythmConfig.MenuKnifeSwapAt;
            knife.gameObject.SetActive(flying); trail.gameObject.SetActive(flying); rim.gameObject.SetActive(cut);
            if (cut)
            {
                float x=(float)MenuTransition.KnifeX(t); knife.rectTransform.anchoredPosition=new Vector2(x,-(float)NightSelectionLayout.CutY(x,episode.KnifeCenterX,episode.KnifeCenterY));
                trail.Present(t); rim.Present(t); episode.PresentNeedleCut(t);
            }
            curtainLeft.Present(t); curtainRight.Present(t);
            RhythmVisualUi.Alpha(fade,(float)MenuTransition.FadeOpacity(t));
        }
        private void Hide()
        {
            if (titleRoot.parent==sector.transform)
            {
                titleRoot.gameObject.SetActive(false); titleRoot.SetParent(titleParent,false); titleRoot.SetSiblingIndex(titleIndex);
            }
            upper.Present(false,0); lower.Present(false,0);
            knife.gameObject.SetActive(false); trail.gameObject.SetActive(false); rim.gameObject.SetActive(false);
            root.gameObject.SetActive(false); swap=null;
        }
        private sealed class CutCopy
        {
            private readonly MenuTransitionGraphic mask;
            private readonly CanvasGroup alpha;
            private readonly RectTransform copy;
            private readonly RectTransform[] sources, copies;
            private readonly CanvasGroup[] sourceGroups, copyGroups;
            private readonly Graphic[] sourceGraphics, copyGraphics;
            private readonly bool upper;
            public CutCopy(RectTransform source,bool upper)
            {
                this.upper=upper;
                mask=Make(source.parent.parent,upper ? "UpperCut" : "LowerCut",upper ? MenuTransitionShape.UpperCut : MenuTransitionShape.LowerCut);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                alpha=mask.gameObject.AddComponent<CanvasGroup>(); alpha.interactable=alpha.blocksRaycasts=false;
                // Warm TMP while loading the menu, before the first tile can be pressed.
                foreach(var label in source.GetComponentsInChildren<TextMeshProUGUI>(true)) label.ForceMeshUpdate(true);
                copy=UnityEngine.Object.Instantiate(source,mask.transform,false); copy.gameObject.SetActive(true);
                foreach(var label in copy.GetComponentsInChildren<TextMeshProUGUI>(true)) label.ForceMeshUpdate(true);
                sources=source.GetComponentsInChildren<RectTransform>(true); copies=copy.GetComponentsInChildren<RectTransform>(true);
                sourceGroups=source.GetComponentsInChildren<CanvasGroup>(true); copyGroups=copy.GetComponentsInChildren<CanvasGroup>(true);
                sourceGraphics=source.GetComponentsInChildren<Graphic>(true); copyGraphics=copy.GetComponentsInChildren<Graphic>(true);
                foreach(var button in copy.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    // Disabling a ColorTint selectable otherwise resets its renderer to white.
                    button.transition=Selectable.Transition.None;
                    button.enabled=false;
                }
                mask.gameObject.SetActive(false);
            }
            public RectTransform Root => mask.rectTransform;
            public void Capture(double centerX,double centerY)
            {
                mask.CutCenterX=centerX; mask.CutCenterY=centerY;
                for(int i=0;i<sources.Length;i++)
                {
                    copies[i].anchoredPosition=sources[i].anchoredPosition; copies[i].localRotation=sources[i].localRotation;
                    copies[i].localScale=sources[i].localScale; copies[i].sizeDelta=sources[i].sizeDelta;
                    copies[i].gameObject.SetActive(sources[i].gameObject.activeSelf);
                }
                for(int i=0;i<sourceGroups.Length;i++) copyGroups[i].alpha=sourceGroups[i].alpha;
                copy.gameObject.SetActive(true);
                for(int i=0;i<sourceGraphics.Length;i++)
                {
                    // Bake the displayed tint into vertex colour so reactivation cannot erase it.
                    copyGraphics[i].CrossFadeColor(Color.white,0,true,true);
                    copyGraphics[i].color=sourceGraphics[i].color*sourceGraphics[i].canvasRenderer.GetColor();
                    if(sourceGraphics[i] is MenuTileGlowGraphic tile && copyGraphics[i] is MenuTileGlowGraphic clone)
                    {
                        clone.Row=tile.Row; clone.Playable=tile.Playable; clone.Inset=tile.Inset; clone.Glow=tile.Glow; clone.GlowOnly=tile.GlowOnly; clone.Flash=0; clone.Pressed=false; clone.Halo=null; clone.SetVerticesDirty();
                    }
                    if(sourceGraphics[i] is TextMeshProUGUI a && copyGraphics[i] is TextMeshProUGUI b)
                    {
                        b.text=a.text; b.enableAutoSizing=a.enableAutoSizing; b.fontSize=a.fontSize;
                        b.fontSizeMin=a.fontSizeMin; b.fontSizeMax=a.fontSizeMax;
                    }
                }
            }
            public void Present(bool active,double time)
            {
                mask.gameObject.SetActive(active && time>=RhythmConfig.MenuKnifeSwapAt && time<RhythmConfig.MenuKnifeExitAt);
                mask.rectTransform.anchoredPosition=new Vector2((float)MenuTransition.CutX(time,upper),-(float)MenuTransition.CutOffsetY(time,upper));
                alpha.alpha=(float)MenuTransition.CutOpacity(time);
            }
        }
    }
}
