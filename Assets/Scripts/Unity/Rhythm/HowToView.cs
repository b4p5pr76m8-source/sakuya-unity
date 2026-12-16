#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class HowToView
    {
        private readonly RectTransform root, blocker, design;
        private readonly HowToPager pager = new HowToPager();
        private readonly TextMeshProUGUI heading, body, hint, nextLabel, dots;
        private readonly UnityEngine.UI.Button prev;
        private readonly CanvasGroup prevVisuals;
        private readonly RawImage picture, finger;
        private readonly RhythmText text;
        private readonly Texture[] pictures, fingers;
        private readonly GameObject outerRing, innerRing;
        private bool beforeSong;
        private IReadOnlyList<HowToPage> pages = Array.Empty<HowToPage>();
        private readonly RectTransform towerPicture;
        private static readonly string[] Headings = { "howToDish", "howToCirno", "howToWatch", "howToTower" };
        private static readonly string[] Bodies = { "howToDishBody", "howToCirnoBody", "howToWatchBody", "howToTowerBody" };
        private static readonly string[] Dots = { "howToDots1", "howToDots2", "howToDots3" };
        public HowToView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,Action close)
        {
            this.text = text;
            pictures = new Texture[] { art.FoodSalad,art.CirnoBlow,art.HowToWatch,art.MeilingCarry };
            fingers = new Texture[] { art.FingerTap,art.FingerHold,art.FingerTap,art.FingerTap };
            root = RhythmVisualUi.Layer(parent,"HowTo");
            var shade = ui.Fill(root,"InputBlocker",new Rect(),RhythmUnityConfig.MenuModalDim);
            shade.raycastTarget = true; blocker = shade.rectTransform;
            design = RhythmMenuUi.Group(root,"Design");
            var panel = ui.Box(design,"Pages",RhythmUnityConfig.MenuHowToPanel,RhythmUnityConfig.MenuPanelRed,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuPanelBorder);
            heading = ui.Label(panel,"Heading",RhythmUnityConfig.MenuHowToHeading,"",RhythmUnityConfig.MenuHowToHeadingSize);
            ui.Button(panel,"Close",RhythmUnityConfig.MenuHowToClose,text.Get("closeSymbol"),close,false,RhythmUnityConfig.MenuSmallTextSize,sound: MenuSound.Back);
            outerRing = RhythmVisualUi.Disc(panel,"ApproachRing",RhythmUnityConfig.MenuHowToRingCenter,RhythmUnityConfig.MenuHowToOuterRadius,
                RhythmUnityConfig.MenuGold,null,RhythmUnityConfig.MenuHowToOuterWidth).gameObject;
            innerRing = RhythmVisualUi.Disc(panel,"TargetRing",RhythmUnityConfig.MenuHowToRingCenter,RhythmUnityConfig.MenuHowToInnerRadius,
                RhythmUnityConfig.MenuCream,null,RhythmUnityConfig.MenuHowToInnerWidth).gameObject;
            picture = RhythmVisualUi.RawRect(panel,"Picture",pictures[0],RhythmUnityConfig.MenuHowToPicture);
            towerPicture = RhythmUiFactory.Rect(panel,"TowerPicture",RhythmUnityConfig.HowToTowerPicture);
            var meiling = RhythmVisualUi.Raw(towerPicture,"Meiling",art.MeilingCarry);
            RhythmVisualUi.Place(meiling,art.MeilingCarry,RhythmUnityConfig.HowToTowerX,RhythmUnityConfig.HowToTowerY,RhythmUnityConfig.HowToTowerCharacterSize);
            var palm=TowerPresentation.PlateBase(RhythmUnityConfig.HowToTowerX,RhythmUnityConfig.HowToTowerY,
                RhythmUnityConfig.HowToTowerCharacterSize,RhythmUnityConfig.CharacterCanvasSize,RhythmUnityConfig.TowerPalm.x,RhythmUnityConfig.TowerPalm.y,RhythmUnityConfig.HowToTowerForwardOffset,false);
            for (int i=0;i<RhythmUnityConfig.HowToTowerPlateCount;i++)
            {
                var plate=RhythmVisualUi.Raw(towerPicture,"Food"+i,MeilingTowerView.Food(art,i));
                MeilingTowerView.PlacePlate(plate,MeilingTowerView.Food(art,i),palm.x,palm.y,i,RhythmUnityConfig.HowToTowerPlateCount,0,
                    RhythmUnityConfig.HowToTowerPlateWidth,RhythmUnityConfig.HowToTowerPlateGap,0);
            }
            RhythmMenuUi.Graphic<TowerGuideGraphic>(towerPicture,"SlidePath",new Rect(Vector2.zero,RhythmUnityConfig.HowToTowerPicture.size));
            finger = RhythmVisualUi.RawRect(panel,"Finger",fingers[0],RhythmUnityConfig.MenuHowToFinger);
            body = ui.Label(panel,"Explanation",RhythmUnityConfig.MenuHowToBody,"",RhythmUnityConfig.MenuHowToBodySize,null,true);
            body.textWrappingMode = TextWrappingModes.Normal;
            hint = ui.Label(panel,"CalibrationHint",RhythmUnityConfig.MenuHowToHint,text.Get("howToCalibrationHint"),RhythmUnityConfig.MenuHowToHintSize,null,true);
            hint.textWrappingMode = TextWrappingModes.Normal;
            prev = ui.Button(panel,"Previous",RhythmUnityConfig.MenuHowToPrev,text.Get("previous"),() => { pager.Prev(); Present(); });
            prevVisuals = prev.gameObject.AddComponent<CanvasGroup>();
            dots = ui.Label(panel,"PageDots",RhythmUnityConfig.MenuHowToDots,"",RhythmUnityConfig.MenuDotsSize,RhythmUnityConfig.MenuGold,true);
            var next = ui.Button(panel,"Next",RhythmUnityConfig.MenuHowToNext,"",() =>
            {
                if (pager.IsLast) close(); else { pager.Next(); Present(); }
            },true,RhythmUnityConfig.MenuPrimaryTextSize,soundKind: () => pager.IsLast ? (beforeSong ? MenuSound.Forward : MenuSound.Back) : MenuSound.Normal);
            nextLabel = next.GetComponentInChildren<TextMeshProUGUI>();
            Hide();
        }
        public void Show(bool beforeSong,IReadOnlyList<HowToPage> pages)
        { this.beforeSong = beforeSong; this.pages = pages; pager.SetPageCount(pages.Count); Present(); root.gameObject.SetActive(true); root.SetAsLastSibling(); }
        public void Hide() => root.gameObject.SetActive(false);
        public void Fit(RhythmScreenSpace space)
        {
            if (!root.gameObject.activeSelf) return;
            space.FitViewport(blocker); RhythmMenuUi.Fit(space,design);
            var layout = space.MenuLayout;
            design.anchoredPosition += new Vector2((float)(layout.LeftShift(RhythmUnityConfig.MenuHowToPanel.x)+layout.RightShift(RhythmUnityConfig.MenuHowToPanel.xMax))*(float)layout.Scale,0);
        }
        private void Present()
        {
            int page=(int)pages[pager.Page];
            bool dish=pages[pager.Page]==HowToPage.Dish, tower=pages[pager.Page]==HowToPage.Tower;
            heading.text = text.Get(Headings[page]); body.text = text.Get(Bodies[page]); dots.text = text.Get(Dots[pager.Page]);
            dots.gameObject.SetActive(pager.PageCount>1);
            // Buttons have a containing frame. Hide the whole frame, including its border and shadow.
            prev.transform.parent.gameObject.SetActive(pager.PageCount>1);
            picture.gameObject.SetActive(!tower); towerPicture.gameObject.SetActive(tower);
            FitPicture(picture,pictures[page],dish ? RhythmUnityConfig.MenuHowToPicture : RhythmUnityConfig.MenuHowToLargePicture);
            FitPicture(finger,fingers[page],tower ? RhythmUnityConfig.HowToTowerFinger : RhythmUnityConfig.MenuHowToFinger);
            outerRing.SetActive(dish); innerRing.SetActive(dish);
            hint.gameObject.SetActive(pager.IsLast); prev.interactable = !pager.IsFirst;
            prevVisuals.alpha = pager.IsFirst ? RhythmUnityConfig.MenuHowToDisabledAlpha : 1;
            body.textWrappingMode = tower ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            Rect bounds = tower ? RhythmUnityConfig.HowToTowerBody : pager.IsLast ? RhythmUnityConfig.MenuHowToLongBody : RhythmUnityConfig.MenuHowToBody;
            body.rectTransform.anchoredPosition = new Vector2(bounds.x,-bounds.y); body.rectTransform.sizeDelta = bounds.size;
            body.fontSize = tower ? RhythmUnityConfig.HowToTowerBodySize : pager.IsLast ? RhythmUnityConfig.MenuHowToLongBodySize : RhythmUnityConfig.MenuHowToBodySize;
            nextLabel.text = text.Get(pager.IsLast ? (beforeSong ? "start" : "close") : "next");
        }
        private static void FitPicture(RawImage image,Texture texture,Rect bounds)
        {
            float height = Mathf.Min(bounds.height,bounds.width*texture.height/texture.width);
            float width = height*texture.width/texture.height;
            image.texture = texture;
            image.rectTransform.anchoredPosition = new Vector2(bounds.x+(bounds.width-width)/2,-bounds.y-(bounds.height-height)/2);
            image.rectTransform.sizeDelta = new Vector2(width,height);
        }
    }
    public sealed class TowerGuideGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); raycastTarget=false;
            var points=new (double x,double y)[RhythmUnityConfig.HowToPathSegments+1];
            for(int i=0;i<points.Length;i++)
            {
                double p=i/(double)RhythmUnityConfig.HowToPathSegments;
                points[i]=(RhythmUnityConfig.HowToPathX+p*RhythmUnityConfig.HowToPathWidth,
                    RhythmUnityConfig.HowToPathY-RhythmUnityConfig.HowToPathHeight*Math.Sin(p*Math.PI*2));
            }
            NoteView.Ribbon(vh,points,RhythmUnityConfig.HowToPathBorder,RhythmUnityConfig.TowerPathInk);
            NoteView.Ribbon(vh,points,RhythmUnityConfig.HowToPathCore,RhythmUnityConfig.TowerPathGold);
            var target=points[(int)(RhythmUnityConfig.HowToTowerTargetProgress*RhythmUnityConfig.HowToPathSegments)];
            NoteView.TowerTarget(vh,new Vector2((float)target.x,-(float)target.y),true,RhythmUnityConfig.HowToTowerTargetScale);
        }
    }

}
