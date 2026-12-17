#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        private readonly RectTransform[] tileRoots, nameRoots, sideRoots;
        private readonly float[] nameWidths;
        private readonly CanvasGroup?[] achievementAlphas;
        private readonly NightDial dial;
        private readonly NightDialDrag drag;
        private readonly RhythmMenuUi ui;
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
            this.text = text; this.ui = ui; selected = achievementNight = NightCatalog.All[0];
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
            dial=new NightDial(playable);
            // Empty space between the cards slides the needle too.
            ui.Fill(selection,"DialSurface",RhythmUnityConfig.DialSurface,Color.clear).raycastTarget=true;
            drag=selection.gameObject.AddComponent<NightDialDrag>();
            drag.Moved=y => { if(!freezeSelection && !showingStory) dial.DragTo(y); }; drag.Released=dial.Release;
            var center=RhythmUnityConfig.MenuDial.center; int count=playable.Length;
            chapter=ui.Label(selection,"Chapter",new Rect((float)NightSelectionLayout.ArcX(RhythmConfig.MenuNightTop,center.x,center.y)-RhythmUnityConfig.NightChapterLeft,
                RhythmUnityConfig.NightChapterCenterY-RhythmUnityConfig.NightChapterHeight/2,RhythmUnityConfig.NightChapterWidth,RhythmUnityConfig.NightChapterHeight),
                text.Get("chapter1"),RhythmUnityConfig.NightChapterSize,RhythmUnityConfig.MenuGold,false,TextAlignmentOptions.Left).rectTransform;
            tiles=new MenuTileGlowGraphic[count]; tileRoots=new RectTransform[count];
            nameRoots=new RectTransform[count]; sideRoots=new RectTransform[count]; nameWidths=new float[count];
            achievementAlphas=new CanvasGroup?[count]; stars=new TextMeshProUGUI[count][];
            achievementRows=new TextMeshProUGUI[RhythmAchievements.All.Count];
            // Cards are built once around their left and right anchors. LayoutRows moves and scales them.
            float labelHeight=RhythmUnityConfig.NightLabelHeight;
            for(int i=0;i<count;i++)
            {
                var night=NightCatalog.All[i]; var bounds=new Rect(0,0,(float)RhythmConfig.MenuCutWidth,0);
                var tile=RhythmUiFactory.Rect(selection,"Night"+night.Number,bounds);
                tileRoots[i]=tile;
                var hit=RhythmMenuUi.Graphic<MenuTileGlowGraphic>(tile,"Hit",bounds);
                hit.Halo=RhythmMenuUi.Graphic<MenuTileGlowGraphic>(halos,"NightGlow"+night.Number,bounds);
                hit.Halo.GlowOnly=true;
                tiles[i]=hit; hit.Playable=night.Playable; hit.raycastTarget=true;
                var button=hit.gameObject.AddComponent<MenuNightButton>(); button.targetGraphic=hit; button.interactable=night.Playable;
                button.transition=Selectable.Transition.None;
                button.onClick.AddListener(() => ui.Invoke(hit.rectTransform,() => select(night),MenuSound.None,() => night.Playable));
                nameRoots[i]=RhythmMenuUi.Group(tile,"Name");
                var nameRect=new Rect(0,-labelHeight/2,RhythmUnityConfig.NightNameWidth,labelHeight);
                float size=night.Playable ? RhythmUnityConfig.NightNameSize : RhythmUnityConfig.NightLockedNameSize;
                if(night.Playable)
                {
                    var nameShadow=nameRect; nameShadow.position+=RhythmUnityConfig.NightNameShadow;
                    ui.Label(nameRoots[i],"Shadow",nameShadow,text.Get(night.NumberKey),size,RhythmUnityConfig.NightShadowColor,false,TextAlignmentOptions.Left);
                }
                var name=ui.Label(nameRoots[i],"Label",nameRect,text.Get(night.NumberKey),size,night.Playable ? RhythmUnityConfig.MenuCream : RhythmUnityConfig.NightLockedText,false,TextAlignmentOptions.Left);
                nameWidths[i]=name.GetPreferredValues(name.text).x;
                stars[i]=new TextMeshProUGUI[RhythmAchievements.All.Count];
                if(night.Playable)
                {
                    var achievements=ui.Button(tile,"Achievements",RhythmUnityConfig.MenuStars,"",() => OpenAchievements(night),
                        border:RhythmUnityConfig.MenuGold,fill:RhythmUnityConfig.MenuRed,borderWidth:RhythmUnityConfig.NightLockedBorder);
                    sideRoots[i]=(RectTransform)achievements.transform.parent;
                    achievementAlphas[i]=sideRoots[i].gameObject.AddComponent<CanvasGroup>();
                    ui.Label(achievements.transform,"Label",RhythmUnityConfig.MenuStarsLabel,text.Get("achievements"),RhythmUnityConfig.MenuStarsLabelSize,RhythmUnityConfig.MenuGold);
                    for(int j=0;j<stars[i].Length;j++)
                    {
                        var rect=RhythmUnityConfig.MenuStarCell; rect.x+=j*RhythmUnityConfig.MenuStarStep;
                        stars[i][j]=ui.Label(achievements.transform,"Star"+j,rect,"",RhythmUnityConfig.MenuStarSize,RhythmUnityConfig.MenuGold);
                    }
                }
                else
                {
                    sideRoots[i]=RhythmMenuUi.Group(tile,"Locked");
                    ui.Label(sideRoots[i],"Unknown",new Rect(-RhythmUnityConfig.NightUnknownWidth,-labelHeight/2,RhythmUnityConfig.NightUnknownWidth,labelHeight),
                        text.Get("nightLocked"),RhythmUnityConfig.NightUnknownSize,RhythmUnityConfig.NightLockedText,false,TextAlignmentOptions.Right);
                }
            }
            titleButton=(RectTransform)ui.Button(selection,"Title",new Rect((float)NightSelectionLayout.LeftX(RhythmUnityConfig.NightTitleTop,center.x,center.y,0),RhythmUnityConfig.NightTitleTop,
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
            selectionElapsed=0; fromTitle=false; drag.Cancel(); dial.Reset(selected.Number-1); needle.gameObject.SetActive(true); PresentSelection();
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
                selectionElapsed=0; fromTitle=false; dial.Reset(selected.Number-1); needle.gameObject.SetActive(true); PresentSelection();
            }
        }
        public void SetHowToOpen(bool value) { controls.interactable = controls.blocksRaycasts = !value; }
        public void Fit(RhythmScreenSpace space)
        {
            if (!root.gameObject.activeSelf) return;
            // The default 10 px is under a millimetre on a phone; a tap must not turn into a slide.
            if(EventSystem.current!=null) EventSystem.current.pixelDragThreshold=Mathf.RoundToInt(RhythmUnityConfig.DialDragPixels*Screen.height/RhythmUnityConfig.MenuSize.y);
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
                float change=inset-safeInset; safeInset=inset; LayoutRows();
                chapter.anchoredPosition+=new Vector2(change,0); titleButton.anchoredPosition+=new Vector2(change,0);
            }
            speech.anchoredPosition = new Vector2((float)layout.RightShift(RhythmUnityConfig.MenuRightEdge),0);
        }
        internal void FreezeSelection() { animateSakuya = false; freezeSelection = true; drag.Cancel(); dial.Release(); }
        internal void PresentClockEntrance(double elapsed)
        {
            fromTitle=true; selectionElapsed=elapsed; PresentSelection();
            float t=(float)MenuTransition.ClockEntrance(elapsed);
            sakuya.anchoredPosition=new Vector2((1-t)*RhythmUnityConfig.MenuEnterRightTravel,0);
        }
        internal double KnifeCenterY => dial.Rows[selected.Number-1].Center;
        internal double KnifeCenterX
        {
            get
            {
                var c=RhythmUnityConfig.MenuDial.center;
                return NightSelectionLayout.CenterX(dial.Rows[selected.Number-1],c.x,c.y,safeInset,tileRoots[selected.Number-1].anchoredPosition.x);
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
        private void LayoutRows()
        {
            var c=RhythmUnityConfig.MenuDial.center;
            for(int i=0;i<tiles.Length;i++)
            {
                var row=dial.Rows[i]; float weight=(float)row.Weight, height=(float)row.Height; var tile=tiles[i]; bool playable=tile.Playable;
                tile.Row=row; tile.Inset=safeInset;
                var size=new Vector2((float)RhythmConfig.MenuCutWidth,height);
                tileRoots[i].sizeDelta=size; tile.rectTransform.sizeDelta=size; if(tile.Halo!=null) tile.Halo.rectTransform.sizeDelta=size;
                float left=(float)NightSelectionLayout.LeftX(row.Center,c.x,c.y,safeInset)+RhythmUnityConfig.NightNameLeft;
                float right=(float)NightSelectionLayout.ArcX(row.Center,c.x,c.y);
                float side=1;
                if(playable)
                {
                    side=Mathf.Lerp(RhythmUnityConfig.NightAchievementIdleScale,1,weight); right-=RhythmUnityConfig.NightAchievementRight;
                    var stars=RhythmUnityConfig.MenuStars.size*side;
                    sideRoots[i].anchoredPosition=new Vector2(right-stars.x,-(height-stars.y)/2); right-=stars.x;
                    achievementAlphas[i]!.alpha=Mathf.Lerp(RhythmUnityConfig.NightAchievementIdleAlpha,1,weight);
                }
                else
                {
                    right-=RhythmUnityConfig.NightUnknownRight; sideRoots[i].anchoredPosition=new Vector2(right,-height/2); right-=RhythmUnityConfig.NightUnknownWidth;
                }
                sideRoots[i].localScale=Vector3.one*side;
                float scale=playable ? Mathf.Lerp(RhythmUnityConfig.NightNameIdleSize/RhythmUnityConfig.NightNameSize,1,weight) : 1;
                // A narrow safe area shrinks only the name.
                scale=Mathf.Min(scale,Mathf.Max(0,right-RhythmUnityConfig.NightNameRightGap-left)/nameWidths[i]);
                nameRoots[i].anchoredPosition=new Vector2(left,-height/2); nameRoots[i].localScale=Vector3.one*scale;
            }
        }
        private void PresentSelection()
        {
            LayoutRows();
            for(int i=0;i<tiles.Length;i++)
            {
                float t=(float)NightSelectionLayout.RowEntrance(selectionElapsed,i,fromTitle);
                tileRoots[i].anchoredPosition=new Vector2(-(1-t)*RhythmUnityConfig.MenuEnterLeftTravel+(float)dial.ShakeX(i),-(float)dial.Rows[i].Top);
                var tile=tiles[i];
                float pulse=(1-Mathf.Cos(Time.unscaledTime*Mathf.PI*2/RhythmUnityConfig.MenuTileGlowPeriodSeconds))/2;
                tile.Flash=i!=dial.Pointed ? 0 : Mathf.Max((float)NightSelectionLayout.ArrivalFlash(selectionElapsed,fromTitle),
                    1-(float)MenuTransition.Progress(dial.SinceChange,0,RhythmConfig.MenuNightArrivalSeconds));
                tile.Glow=Mathf.Lerp(RhythmUnityConfig.MenuTileGlowMinAlpha,1,pulse)*RhythmUnityConfig.MenuTileGlowAlpha;
                tile.SetVerticesDirty(); tile.SyncHalo();
                if(tile.Halo!=null) tile.Halo.rectTransform.anchoredPosition=tileRoots[i].anchoredPosition;
            }
            needle.Angle=(float)NightSelectionLayout.NeedleAngle(selectionElapsed,Angle(dial.NeedleY),fromTitle);
            bool arrived=selectionElapsed>=NightSelectionLayout.NeedleStart(fromTitle)+RhythmConfig.MenuNightNeedleSeconds;
            needle.GhostNear=(float)Angle(dial.GhostNearY); needle.GhostFar=(float)Angle(dial.GhostFarY);
            needle.GhostNearAlpha=arrived ? RhythmUnityConfig.NeedleGhostNearAlpha*GhostStrength(dial.GhostNearY) : 0;
            needle.GhostFarAlpha=arrived ? RhythmUnityConfig.NeedleGhostFarAlpha*GhostStrength(dial.GhostFarY) : 0;
            needle.canvasRenderer.SetAlpha(1); needle.SetVerticesDirty();
        }
        private static double Angle(double y) { var c=RhythmUnityConfig.MenuDial.center; return NightSelectionLayout.TargetAngle(y,c.x,c.y); }
        private float GhostStrength(double y) => Mathf.Clamp01(Mathf.Abs((float)(y-dial.NeedleY))/RhythmUnityConfig.NeedleGhostFullAt);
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
            selectionElapsed=MenuTransition.AdvanceTime(selectionElapsed,delta);
            dial.Advance(delta); if(dial.TakeChanged()) ui.PlaySound(MenuSound.Dial);
            PresentSelection();
            float t=(float)MenuTransition.Smooth(MenuTransition.Progress(selectionElapsed,fromTitle ? RhythmConfig.MenuClockEnterAt : 0,
                (fromTitle ? RhythmConfig.MenuClockEnterAt : 0)+RhythmConfig.MenuNightEnterSeconds));
            if (animateSakuya) sakuya.anchoredPosition = new Vector2((1-t)*RhythmUnityConfig.MenuEnterRightTravel,0);
        }
    }
}
