#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class EpisodeCardView
    {
        private readonly RectTransform root, design, left, selection, story, storyHeading, sakuya, speech;
        private readonly RectTransform popup, popupDesign, popupShade;
        private readonly RhythmMenuBackdrop backdrop;
        private readonly CanvasGroup controls;
        private readonly TextMeshProUGUI nightLabel, storyLast, achievementHeading;
        private readonly TextMeshProUGUI[] storyLines;
        private readonly TextMeshProUGUI[][] stars;
        private readonly TextMeshProUGUI[] achievementRows;
        private readonly MenuTileGlowGraphic[] tiles;
        private readonly RectTransform[] tileRoots, nameRoots;
        private readonly NightSelectionRow[] rows;
        private readonly RectTransform chapter, titleButton;
        private readonly MenuNightNeedleGraphic needle;
        private NightDefinition achievementNight;
        private double selectionElapsed;
        private bool fromTitle;
        private float safeInset;
        private readonly RhythmText text;
        private NightDefinition selected;
        private bool showingStory, animateSakuya, freezeSelection;
        private double storyElapsed;
        private readonly CanvasGroup storyButtons, storyHeadingAlpha;
        internal bool StoryHasAppeared => showingStory && storyElapsed >= RhythmConfig.MenuStoryRowAt;
        internal RectTransform Selection => selection;
        internal RectTransform Design => design;
        public EpisodeCardView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,
            Action howTo,Action<NightDefinition> select,Action toTitle,Action start,Action backToEpisode)
        {
            this.text = text; selected = achievementNight = NightCatalog.All[0];
            root = RhythmVisualUi.Layer(parent,"NightSelectionAndStory");
            controls = root.gameObject.AddComponent<CanvasGroup>();
            backdrop = new RhythmMenuBackdrop(root,ui,text,art);
            design = backdrop.Design;
            needle = RhythmMenuUi.Graphic<MenuNightNeedleGraphic>(design,"NightNeedle",new Rect(Vector2.zero,RhythmUnityConfig.MenuSize));
            sakuya = RhythmMenuUi.Group(design,"SakuyaEntrance");
            var shadowRect = RhythmUnityConfig.MenuSakuya; shadowRect.position += RhythmUnityConfig.MenuSakuyaShadow;
            var shadow = RhythmVisualUi.RawRect(sakuya,"Shadow",art.SakuyaWink,shadowRect); shadow.color = RhythmUnityConfig.MenuSakuyaShadowColor;
            RhythmVisualUi.RawRect(sakuya,"Sakuya",art.SakuyaWink,RhythmUnityConfig.MenuSakuya);
            left = RhythmMenuUi.Group(design,"Left");
            selection = RhythmMenuUi.Group(left,"Selection");
            var halos=RhythmMenuUi.Group(selection,"Halos");
            var playable=new bool[NightCatalog.All.Count];
            for(int i=0;i<playable.Length;i++) playable[i]=NightCatalog.All[i].Playable;
            rows=NightSelectionLayout.Rows(playable);
            var dial=RhythmUnityConfig.MenuDial.center;
            chapter=ui.Label(selection,"Chapter",new Rect((float)NightSelectionLayout.ArcX(RhythmConfig.MenuNightTop,dial.x,dial.y)-RhythmUnityConfig.NightChapterLeft,
                RhythmUnityConfig.NightChapterCenterY-RhythmUnityConfig.NightChapterHeight/2,RhythmUnityConfig.NightChapterWidth,RhythmUnityConfig.NightChapterHeight),
                text.Get("chapter1"),RhythmUnityConfig.NightChapterSize,RhythmUnityConfig.MenuGold,false,TextAlignmentOptions.Left).rectTransform;
            tiles=new MenuTileGlowGraphic[rows.Length]; tileRoots=new RectTransform[rows.Length];
            nameRoots=new RectTransform[rows.Length];
            stars=new TextMeshProUGUI[rows.Length][];
            achievementRows=new TextMeshProUGUI[RhythmAchievements.All.Count];
            for(int i=0;i<rows.Length;i++)
            {
                var night=NightCatalog.All[i]; var row=rows[i];
                var tile=RhythmUiFactory.Rect(selection,"Night"+night.Number,new Rect(0,(float)row.Top,(float)RhythmConfig.MenuCutWidth,(float)row.Height));
                tileRoots[i]=tile;
                var hit=RhythmMenuUi.Graphic<MenuTileGlowGraphic>(tile,"Hit",new Rect(0,0,(float)RhythmConfig.MenuCutWidth,(float)row.Height));
                hit.Halo=RhythmMenuUi.Graphic<MenuTileGlowGraphic>(halos,"NightGlow"+night.Number,
                    new Rect(0,(float)row.Top,(float)RhythmConfig.MenuCutWidth,(float)row.Height));
                hit.Halo.GlowOnly=true;
                tiles[i]=hit; hit.Row=row; hit.Playable=night.Playable; hit.raycastTarget=true;
                var button=hit.gameObject.AddComponent<MenuNightButton>(); button.targetGraphic=hit; button.interactable=night.Playable;
                button.transition=Selectable.Transition.None;
                button.onClick.AddListener(() => ui.Invoke(hit.rectTransform,() => select(night),MenuSound.None,() => night.Playable));
                float l=(float)NightSelectionLayout.LeftX(row.Center,dial.x,dial.y,0);
                float r=(float)NightSelectionLayout.ArcX(row.Center,dial.x,dial.y);
                nameRoots[i]=RhythmMenuUi.Group(tile,"Name");
                float nameX=l+(night.Playable ? RhythmUnityConfig.NightNameLeft : RhythmUnityConfig.NightLockedNameLeft);
                var nameRect=new Rect(nameX,0,RhythmUnityConfig.NightNameWidth,(float)row.Height);
                float size=night.Playable ? RhythmUnityConfig.NightNameSize*(float)row.LargeScale : RhythmUnityConfig.NightLockedNameSize;
                if(night.Playable)
                {
                    var nameShadow=nameRect; nameShadow.position+=RhythmUnityConfig.NightNameShadow;
                    ui.Label(nameRoots[i],"Shadow",nameShadow,text.Get(night.NumberKey),size,RhythmUnityConfig.NightShadowColor,false,TextAlignmentOptions.Left);
                }
                ui.Label(nameRoots[i],"Label",nameRect,text.Get(night.NumberKey),size,night.Playable ? RhythmUnityConfig.MenuCream : RhythmUnityConfig.NightLockedText,false,TextAlignmentOptions.Left);
                stars[i]=new TextMeshProUGUI[RhythmAchievements.All.Count];
                if(night.Playable)
                {
                    float rowScale=(float)row.LargeScale;
                    var bounds=RhythmUnityConfig.MenuStars; bounds.x=r-RhythmUnityConfig.NightAchievementRight*rowScale; bounds.y=((float)row.Height-bounds.height*rowScale)/2;
                    var achievements=ui.Button(tile,"Achievements",bounds,"",() => OpenAchievements(night),
                        border:RhythmUnityConfig.MenuGold,fill:RhythmUnityConfig.MenuRed,borderWidth:RhythmUnityConfig.NightLockedBorder);
                    achievements.transform.parent.localScale=Vector3.one*rowScale;
                    ui.Label(achievements.transform,"Label",RhythmUnityConfig.MenuStarsLabel,text.Get("achievements"),RhythmUnityConfig.MenuStarsLabelSize,RhythmUnityConfig.MenuGold);
                    for(int j=0;j<stars[i].Length;j++)
                    {
                        var rect=RhythmUnityConfig.MenuStarCell; rect.x+=j*RhythmUnityConfig.MenuStarStep;
                        stars[i][j]=ui.Label(achievements.transform,"Star"+j,rect,"",RhythmUnityConfig.MenuStarSize,RhythmUnityConfig.MenuGold);
                    }
                }
                else
                {
                    var locked=RhythmMenuUi.Group(tile,"Locked");
                    ui.Label(locked,"Unknown",new Rect(r-RhythmUnityConfig.NightUnknownRight-RhythmUnityConfig.NightUnknownWidth,0,RhythmUnityConfig.NightUnknownWidth,(float)row.Height),
                        text.Get("nightLocked"),RhythmUnityConfig.NightUnknownSize,RhythmUnityConfig.NightLockedText,false,TextAlignmentOptions.Right);
                }
            }
            titleButton=(RectTransform)ui.Button(selection,"Title",new Rect((float)NightSelectionLayout.LeftX(RhythmUnityConfig.NightTitleTop,dial.x,dial.y,0),RhythmUnityConfig.NightTitleTop,
                RhythmUnityConfig.NightTitleWidth,RhythmUnityConfig.NightTitleHeight),text.Get("toTitle"),toTitle,size:RhythmUnityConfig.NightTitleSize,borderWidth:RhythmUnityConfig.NightTitleBorder,sound:MenuSound.None).transform.parent;
            story = RhythmMenuUi.Group(left,"Story");
            storyHeading=RhythmMenuUi.Group(story,"Heading");
            storyHeadingAlpha=storyHeading.gameObject.AddComponent<CanvasGroup>();
            ui.Label(storyHeading,"Chapter",RhythmUnityConfig.MenuChapter,text.Get("chapter1"),RhythmUnityConfig.MenuChapterSize,RhythmUnityConfig.MenuGold);
            nightLabel=ui.Label(storyHeading,"Night",RhythmUnityConfig.MenuNight,"",RhythmUnityConfig.MenuNightSize,RhythmUnityConfig.MenuGold);
            storyLines = new TextMeshProUGUI[RhythmUnityConfig.MenuStoryLineCount];
            for (int i = 0; i < storyLines.Length; i++)
            {
                var lineRect = RhythmUnityConfig.MenuStoryBody;
                lineRect.y += i*RhythmUnityConfig.MenuStoryLineHeight; lineRect.height = RhythmUnityConfig.MenuStoryLineHeight;
                storyLines[i] = ui.Label(story,"Line"+i,lineRect,"",RhythmUnityConfig.MenuBodySize,null,true,TextAlignmentOptions.Left);
            }
            storyLast = ui.Label(story,"LastLine",RhythmUnityConfig.MenuStoryLast,"",RhythmUnityConfig.MenuStoryLastSize,RhythmUnityConfig.MenuGold,false,TextAlignmentOptions.TopLeft);
            var buttonRoot = RhythmMenuUi.Group(story,"Buttons");
            storyButtons = buttonRoot.gameObject.AddComponent<CanvasGroup>();
            ui.Button(buttonRoot,"Start",RhythmUnityConfig.MenuStoryStart,text.Get("nightStart"),start,true,RhythmUnityConfig.MenuPrimaryTextSize,sound: MenuSound.None);
            ui.Button(buttonRoot,"HowTo",RhythmUnityConfig.MenuStoryHelp,text.Get("howTo"),howTo,sound: MenuSound.None);
            ui.Button(buttonRoot,"Back",RhythmUnityConfig.MenuStoryBack,text.Get("storyBack"),backToEpisode,sound: MenuSound.None);
            speech = RhythmMenuUi.Group(design,"RemiliaSpeech");
            var bubble = ui.Fill(speech,"Speech",RhythmUnityConfig.MenuSpeech,RhythmUnityConfig.MenuCream);
            ui.Label(bubble.transform,"Line",RhythmUnityConfig.MenuSpeechBody,text.Get("episodeLine"),RhythmUnityConfig.MenuSpeechSize,RhythmUnityConfig.MenuInk,false,TextAlignmentOptions.Left);
            var face = RhythmVisualUi.Disc(speech,"RemiliaMask",RhythmUnityConfig.MenuFaceCenter,RhythmUnityConfig.MenuFaceRadius,RhythmUnityConfig.MenuCream);
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            float diameter = RhythmUnityConfig.MenuFaceRadius*2;
            RhythmVisualUi.RawRect(face.transform,"Remilia",art.RemiliaFaceNormal,new Rect(0,0,diameter,diameter));
            RhythmVisualUi.Disc(speech,"GoldFrame",RhythmUnityConfig.MenuFaceCenter,RhythmUnityConfig.MenuFaceRadius,RhythmUnityConfig.MenuGold,null,RhythmUnityConfig.MenuFaceBorder);
            popup = RhythmVisualUi.Layer(root,"AchievementsModal");
            var shade = ui.Fill(popup,"Outside",new Rect(),RhythmUnityConfig.MenuModalDim); popupShade = shade.rectTransform; shade.raycastTarget = true;
            var outside = shade.gameObject.AddComponent<UnityEngine.UI.Button>(); outside.transition = UnityEngine.UI.Selectable.Transition.None; outside.onClick.AddListener(() => ui.Invoke(shade.rectTransform,CloseAchievements,MenuSound.Back,() => popup.gameObject.activeSelf));
            popupDesign = RhythmMenuUi.Group(popup,"Design");
            var panel = ui.Box(popupDesign,"Panel",RhythmUnityConfig.MenuAchievements,RhythmUnityConfig.MenuPanelRed,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuPanelBorder);
            var blocker = ui.Fill(panel,"Block",new Rect(Vector2.zero,RhythmUnityConfig.MenuAchievements.size),Color.clear); blocker.raycastTarget = true;
            achievementHeading=ui.Label(panel,"Heading",RhythmUnityConfig.MenuAchievementsHeading,text.Get("achievements"),RhythmUnityConfig.MenuHowToHeadingSize);
            for (int i = 0; i < achievementRows.Length; i++)
            {
                var rect = RhythmUnityConfig.MenuAchievementRow; rect.y += i*RhythmUnityConfig.MenuAchievementRowStep;
                achievementRows[i] = ui.Label(panel,"Achievement"+i,rect,"",RhythmUnityConfig.MenuAchievementTextSize,null,true,TextAlignmentOptions.Left);
            }
            ui.Button(panel,"Close",RhythmUnityConfig.MenuAchievementsClose,text.Get("close"),CloseAchievements,sound: MenuSound.Back);
            left.SetAsLastSibling(); needle.rectTransform.SetAsLastSibling();
            sakuya.SetAsLastSibling(); speech.SetAsLastSibling();
            Select(selected); CloseAchievements(); Show(false);
        }
        public void Select(NightDefinition night)
        {
            selected = night; nightLabel.text = text.Get(night.NumberKey);
            string[] lines = text.Get(night.StoryKey).Split('\n');
            for (int i = 0; i < storyLines.Length; i++)
            {
                storyLines[i].text = i < lines.Length ? lines[i] : string.Empty;
                storyLines[i].fontSize = RhythmUnityConfig.MenuBodySize;
                storyLines[i].enableAutoSizing = night == NightCatalog.All[1];
                storyLines[i].fontSizeMax = RhythmUnityConfig.MenuBodySize;
                storyLines[i].fontSizeMin = RhythmUnityConfig.MenuHowToLongBodySize;
            }
            storyLast.text = text.Get(night.StoryLastLineKey);
            RefreshAchievements();
        }
        private void RefreshAchievements()
        {
            for(int n=0;n<stars.Length;n++)
            {
                if(!NightCatalog.All[n].Playable) continue;
                var saved=NightAchievementStore.Load(NightCatalog.All[n].Id);
                for(int i=0;i<stars[n].Length;i++)
                {
                    bool earned=(saved & RhythmAchievements.All[i].Flag)!=0;
                    stars[n][i].text=text.Get(earned ? "starEarned" : "starUnearned");
                    stars[n][i].color=earned ? RhythmUnityConfig.MenuGold : RhythmUnityConfig.MenuLocked;
                }
            }
            achievementHeading.text=string.Format(text.Get("achievementNightHeading"),text.Get(achievementNight.NumberKey));
            var modalSaved=NightAchievementStore.Load(achievementNight.Id);
            for(int i=0;i<achievementRows.Length;i++)
            {
                var definition=RhythmAchievements.All[i]; bool earned=(modalSaved & definition.Flag)!=0;
                achievementRows[i].text=string.Format(text.Get("achievementDetails"),text.Get(earned ? "starEarned" : "starUnearned"),text.Get(definition.TextKey),text.Get(definition.TextKey+"Condition"));
                achievementRows[i].color=earned ? RhythmUnityConfig.MenuGold : RhythmUnityConfig.MenuLocked;
            }
        }
        private void OpenAchievements(NightDefinition night) { achievementNight=night; RefreshAchievements(); popup.gameObject.SetActive(true); popup.SetAsLastSibling(); }
        private void CloseAchievements() => popup.gameObject.SetActive(false);
        public void Show(bool value)
        {
            root.gameObject.SetActive(value);
            if (!value) return;
            root.SetAsLastSibling(); SetStory(false); animateSakuya = true;
            selectionElapsed=0; fromTitle=false; needle.gameObject.SetActive(true); PresentSelection();
            Select(selected); SetHowToOpen(false); CloseAchievements();
        }
        public void SetStory(bool value)
        {
            bool returning = showingStory && !value;
            if (!value) freezeSelection = false;
            showingStory = value; selection.gameObject.SetActive(!value); story.gameObject.SetActive(value);
            speech.gameObject.SetActive(!value);
            if (value)
            {
                storyElapsed = RhythmConfig.MenuKnifeSwapAt;
                PresentStory();
                // Keep the shared artwork still, even if the tile was pressed during its entrance.
                animateSakuya = false;

            }
            else if (returning)
            {
                animateSakuya = false;
                selectionElapsed=0; fromTitle=false; needle.gameObject.SetActive(true); PresentSelection();
            }
        }
        public void SetHowToOpen(bool value) { controls.interactable = controls.blocksRaycasts = !value; }
        public void Fit(RhythmScreenSpace space)
        {
            if (!root.gameObject.activeSelf) return;
            backdrop.Fit(space);
            space.FitViewport(popupShade);
            RhythmMenuUi.Fit(space,popupDesign);
            var layout = space.MenuLayout;
            // Selection's right arc stays concentric with the dial. Only its left edge and names move.
            left.anchoredPosition=Vector2.zero;
            story.anchoredPosition=new Vector2((float)layout.LeftShift(RhythmUnityConfig.MenuLeftEdge),0);
            var c=RhythmUnityConfig.MenuDial.center;
            float inset=(float)layout.LeftShift(c.x-(float)RhythmConfig.MenuNightRadius-(float)RhythmConfig.MenuNightWidth);
            if(!Mathf.Approximately(inset,safeInset))
            {
                float change=inset-safeInset; safeInset=inset;
                foreach(var tile in tiles) { tile.Inset=safeInset; tile.SetVerticesDirty(); tile.SyncHalo(); }
                for(int i=0;i<nameRoots.Length;i++)
                {
                    var name=nameRoots[i]; name.anchoredPosition=new Vector2(safeInset,0);
                    // Preserve the reference size normally; narrower safe areas can reduce only the left text.
                    float namePadding=tiles[i].Playable ? RhythmUnityConfig.NightNameLeft : RhythmUnityConfig.NightLockedNameLeft;
                    float rightReserve=tiles[i].Playable ? RhythmUnityConfig.NightAchievementRight : RhythmUnityConfig.NightUnknownRight+RhythmUnityConfig.NightUnknownWidth;
                    float width=Mathf.Min(RhythmUnityConfig.NightNameWidth,(float)RhythmConfig.MenuNightWidth-safeInset-namePadding-rightReserve-RhythmUnityConfig.NightNameRightGap);
                    foreach(var label in name.GetComponentsInChildren<TextMeshProUGUI>())
                    {
                        var size=label.rectTransform.sizeDelta; size.x=Mathf.Max(1,width); label.rectTransform.sizeDelta=size;
                        label.enableAutoSizing=true; label.fontSizeMax=tiles[i].Playable ? RhythmUnityConfig.NightNameSize*(float)rows[i].LargeScale : RhythmUnityConfig.NightLockedNameSize;
                        label.fontSizeMin=RhythmUnityConfig.NightUnknownSize;
                    }
                }
                chapter.anchoredPosition+=new Vector2(change,0); titleButton.anchoredPosition+=new Vector2(change,0);
            }
            speech.anchoredPosition = new Vector2((float)layout.RightShift(RhythmUnityConfig.MenuRightEdge),0);
        }
        internal void FreezeSelection() { animateSakuya = false; freezeSelection = true; }
        internal void PresentClockEntrance(double elapsed)
        {
            fromTitle=true; selectionElapsed=elapsed; PresentSelection();
            float t=(float)MenuTransition.ClockEntrance(elapsed);
            sakuya.anchoredPosition=new Vector2((1-t)*RhythmUnityConfig.MenuEnterRightTravel,0);
        }
        internal double KnifeCenterY => rows[selected.Number-1].Center;
        internal double KnifeCenterX
        {
            get
            {
                var c=RhythmUnityConfig.MenuDial.center;
                return NightSelectionLayout.CenterX(rows[selected.Number-1],c.x,c.y,safeInset,tileRoots[selected.Number-1].anchoredPosition.x);
            }
        }
        internal void ArrangeCutLayers(Transform upper,Transform lower,Transform trail,Transform knife)
        {
            left.SetAsLastSibling(); upper.SetAsLastSibling(); lower.SetAsLastSibling();
            trail.SetAsLastSibling(); knife.SetAsLastSibling(); needle.rectTransform.SetAsLastSibling();
            sakuya.SetAsLastSibling(); speech.SetAsLastSibling();
        }
        internal void PrepareCut()
        {
            FreezeSelection(); tiles[selected.Number-1].Flash=1; tiles[selected.Number-1].SetVerticesDirty(); tiles[selected.Number-1].SyncHalo();
        }
        internal void PresentNeedleCut(double elapsed)
        {
            needle.canvasRenderer.SetAlpha((float)MenuTransition.CutOpacity(elapsed));
            tiles[selected.Number-1].Flash=(float)MenuTransition.FlashOpacity(MenuTransitionKind.KnifeCut,elapsed);
            tiles[selected.Number-1].SetVerticesDirty(); tiles[selected.Number-1].SyncHalo();
        }
        private void PresentSelection()
        {
            var c=RhythmUnityConfig.MenuDial.center;
            for(int i=0;i<tiles.Length;i++)
            {
                float t=(float)NightSelectionLayout.RowEntrance(selectionElapsed,i,fromTitle);
                tileRoots[i].anchoredPosition=new Vector2(-(1-t)*RhythmUnityConfig.MenuEnterLeftTravel,-(float)rows[i].Top);
                var tile=tiles[i];
                float pulse=(1-Mathf.Cos(Time.unscaledTime*Mathf.PI*2/RhythmUnityConfig.MenuTileGlowPeriodSeconds))/2;
                tile.Flash=i==selected.Number-1 ? (float)NightSelectionLayout.ArrivalFlash(selectionElapsed,fromTitle) : 0;
                tile.Glow=Mathf.Lerp(RhythmUnityConfig.MenuTileGlowMinAlpha,1,pulse)*RhythmUnityConfig.MenuTileGlowAlpha;
                tile.SetVerticesDirty(); tile.SyncHalo();
                if(tile.Halo!=null) tile.Halo.rectTransform.anchoredPosition=tileRoots[i].anchoredPosition;
            }
            needle.Angle=(float)NightSelectionLayout.NeedleAngle(selectionElapsed,NightSelectionLayout.TargetAngle(KnifeCenterY,c.x,c.y),fromTitle);
            needle.canvasRenderer.SetAlpha(1); needle.SetVerticesDirty();
        }
        private void PresentStory()
        {
            float headingProgress=(float)MenuTransition.RowProgress(storyElapsed,0);
            storyHeading.anchoredPosition=new Vector2(-(float)RhythmConfig.MenuStoryTravel*(1-headingProgress),0);
            storyHeadingAlpha.alpha=headingProgress;
            for (int i = 0; i <= storyLines.Length; i++)
            {
                var label = i == storyLines.Length ? storyLast : storyLines[i];
                float t = (float)MenuTransition.RowProgress(storyElapsed,i);
                var rect = i == storyLines.Length ? RhythmUnityConfig.MenuStoryLast : RhythmUnityConfig.MenuStoryBody;
                if (i < storyLines.Length) rect.y += i*RhythmUnityConfig.MenuStoryLineHeight;
                label.rectTransform.anchoredPosition = new Vector2(rect.x-(float)RhythmConfig.MenuStoryTravel*(1-t),-rect.y);
                var c = label.color; c.a = t; label.color = c;
            }
            storyButtons.alpha = (float)MenuTransition.StoryButtons(storyElapsed);
        }
        public void Present(double delta = 0)
        {
            if (!root.gameObject.activeSelf) return;
            if (showingStory)
            {
                storyElapsed = MenuTransition.AdvanceTime(storyElapsed,delta); PresentStory(); return;
            }
            if (freezeSelection) return;
            selectionElapsed=MenuTransition.AdvanceTime(selectionElapsed,delta); PresentSelection();
            float t=(float)MenuTransition.Smooth(MenuTransition.Progress(selectionElapsed,fromTitle ? RhythmConfig.MenuClockEnterAt : 0,
                (fromTitle ? RhythmConfig.MenuClockEnterAt : 0)+RhythmConfig.MenuNightEnterSeconds));
            if (animateSakuya) sakuya.anchoredPosition = new Vector2((1-t)*RhythmUnityConfig.MenuEnterRightTravel,0);
        }
    }
}
