#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Runtime-only geometry, using the same stencil-capable UI base as the existing rings.
    public sealed class EpisodeSpeechTail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            Triangle(vh,new Vector2(r.xMin,r.center.y),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin),RhythmUnityConfig.Ink);
            float inset = RhythmUnityConfig.PanelBorder*2;
            Triangle(vh,new Vector2(r.xMin+inset,r.center.y),new Vector2(r.xMax,r.yMax-inset),new Vector2(r.xMax,r.yMin+inset),RhythmUnityConfig.Cream);
        }
        private static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2);
        }
    }
    internal sealed class EpisodeCardView
    {
        private readonly RectTransform root, design, left, selection, story, headingMotion, sakuya, speech;
        private readonly RectTransform popup, popupDesign, popupShade;
        private readonly RhythmMenuBackdrop backdrop;
        private readonly CanvasGroup controls;
        private readonly TextMeshProUGUI nightLabel, storyLast;
        private readonly TextMeshProUGUI[] storyLines;
        private readonly TextMeshProUGUI[] stars, achievementRows;
        private readonly UnityEngine.UI.Image[][] tileBorders;
        private readonly UnityEngine.UI.Image[] tileFills;
        private readonly CanvasGroup[] tileGlows;
        private readonly TextMeshProUGUI[] tileLabels;
        private readonly RhythmText text;
        private NightDefinition selected;
        private float enteredAt;
        private bool showingStory, animateSakuya;
        public EpisodeCardView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,
            Action howTo,Action<NightDefinition> select,Action toTitle,Action start,Action backToEpisode)
        {
            this.text = text; selected = NightCatalog.All[0];
            root = RhythmVisualUi.Layer(parent,"NightSelectionAndStory");
            controls = root.gameObject.AddComponent<CanvasGroup>();
            backdrop = new RhythmMenuBackdrop(root,ui,text,art);
            design = backdrop.Design;
            sakuya = RhythmMenuUi.Group(design,"SakuyaEntrance");
            var shadowRect = RhythmUnityConfig.MenuSakuya; shadowRect.position += RhythmUnityConfig.MenuSakuyaShadow;
            var shadow = RhythmVisualUi.RawRect(sakuya,"Shadow",art.SakuyaWink,shadowRect); shadow.color = RhythmUnityConfig.MenuSakuyaShadowColor;
            RhythmVisualUi.RawRect(sakuya,"Sakuya",art.SakuyaWink,RhythmUnityConfig.MenuSakuya);
            left = RhythmMenuUi.Group(design,"Left");
            ui.Label(left,"Chapter",RhythmUnityConfig.MenuChapter,text.Get("chapter1"),RhythmUnityConfig.MenuChapterSize,RhythmUnityConfig.MenuGold);
            nightLabel = ui.Label(left,"Night",RhythmUnityConfig.MenuNight,"",RhythmUnityConfig.MenuNightSize,RhythmUnityConfig.MenuGold);
            selection = RhythmMenuUi.Group(left,"Selection");
            headingMotion = RhythmMenuUi.Group(selection,"HeadingEntrance");
            var heading = RhythmUiFactory.Rect(headingMotion,"Heading",RhythmUnityConfig.MenuNightHeading);
            heading.pivot = Vector2.zero; heading.anchoredPosition += new Vector2(0,-heading.sizeDelta.y);
            heading.localRotation = Quaternion.Euler(0,0,RhythmUnityConfig.MenuHeadingAngle);
            ui.Heading(heading,"FirstLine",RhythmUnityConfig.MenuNightFirstLine,text.Get("nightTitleFirst"),RhythmUnityConfig.MenuNightLargeSize,RhythmUnityConfig.MenuNightGoldWidth,RhythmUnityConfig.MenuNightRedWidth,0);
            ui.Heading(heading,"SecondLine",RhythmUnityConfig.MenuNightSecondLine,text.Get("nightTitleSecond"),RhythmUnityConfig.MenuNightSmallSize,RhythmUnityConfig.MenuNightGoldWidth,RhythmUnityConfig.MenuNightRedWidth,0,true);
            var achievements = ui.Button(selection,"Achievements",RhythmUnityConfig.MenuStars,"",OpenAchievements,
                border: RhythmUnityConfig.MenuMutedGold,fill: RhythmUnityConfig.MenuTileBack);
            var starRoot = achievements.transform;
            ui.Label(starRoot,"Label",RhythmUnityConfig.MenuStarsLabel,text.Get("achievements"),RhythmUnityConfig.MenuStarsLabelSize,RhythmUnityConfig.MenuGold);
            stars = new TextMeshProUGUI[RhythmAchievements.All.Count];
            achievementRows = new TextMeshProUGUI[stars.Length];
            for (int i = 0; i < stars.Length; i++)
            {
                var rect = RhythmUnityConfig.MenuStarCell; rect.x += i*RhythmUnityConfig.MenuStarStep;
                stars[i] = ui.Label(starRoot,"Star"+i,rect,"",RhythmUnityConfig.MenuStarSize,RhythmUnityConfig.MenuGold,true);
            }
            tileGlows = new CanvasGroup[NightCatalog.All.Count];
            tileBorders = new UnityEngine.UI.Image[NightCatalog.All.Count][]; tileFills = new UnityEngine.UI.Image[tileBorders.Length]; tileLabels = new TextMeshProUGUI[tileBorders.Length];
            for (int i = 0; i < tileBorders.Length; i++)
            {
                var night = NightCatalog.All[i]; var rect = RhythmUnityConfig.MenuNightTile; rect.x += i*RhythmUnityConfig.MenuNightTileStep;
                var tile = RhythmUiFactory.Rect(selection,"Night"+night.Number,rect);
                var glow = RhythmMenuUi.Graphic<MenuTileGlowGraphic>(tile,"Glow",new Rect(Vector2.zero,rect.size));
                tileGlows[i] = glow.gameObject.AddComponent<CanvasGroup>();
                tileBorders[i] = ui.Border(tile,rect.size,RhythmUnityConfig.MenuMutedGold,RhythmUnityConfig.MenuBorder);
                tileFills[i] = ui.Fill(tile,"Fill",new Rect(),RhythmUnityConfig.MenuTileBack);
                var hit = ui.Fill(tile,"Hit",new Rect(Vector2.zero,rect.size),Color.clear); hit.raycastTarget = true;
                var button = hit.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = tileFills[i]; button.interactable = night.Playable;
                button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.normalColor = colors.highlightedColor = colors.selectedColor = colors.disabledColor = RhythmUnityConfig.MenuTileBack;
                colors.pressedColor = RhythmUnityConfig.MenuSelected; colors.colorMultiplier = 1; colors.fadeDuration = 0;
                button.colors = colors;
                // Tint the white fill directly; the border stays gold while the tile is held.
                tileFills[i].color = Color.white;
                button.onClick.AddListener(() => select(night));
                tileLabels[i] = ui.Label(tile,"Name",RhythmUnityConfig.MenuNightTileText,text.Get(night.NumberKey),RhythmUnityConfig.MenuTileTextSize,RhythmUnityConfig.MenuLocked);
                if (!night.Playable) ui.Label(tile,"Locked",RhythmUnityConfig.MenuNightLockedText,text.Get("nightLocked"),RhythmUnityConfig.MenuLockedTextSize,RhythmUnityConfig.MenuLocked);
            }
            ui.Button(selection,"Title",RhythmUnityConfig.MenuNightTitle,text.Get("toTitle"),toTitle);
            story = RhythmMenuUi.Group(left,"Story");
            storyLines = new TextMeshProUGUI[RhythmUnityConfig.MenuStoryLineCount];
            for (int i = 0; i < storyLines.Length; i++)
            {
                var lineRect = RhythmUnityConfig.MenuStoryBody;
                lineRect.y += i*RhythmUnityConfig.MenuStoryLineHeight; lineRect.height = RhythmUnityConfig.MenuStoryLineHeight;
                storyLines[i] = ui.Label(story,"Line"+i,lineRect,"",RhythmUnityConfig.MenuBodySize,null,true,TextAlignmentOptions.Left);
            }
            storyLast = ui.Label(story,"LastLine",RhythmUnityConfig.MenuStoryLast,"",RhythmUnityConfig.MenuStoryLastSize,RhythmUnityConfig.MenuGold,false,TextAlignmentOptions.TopLeft);
            ui.Button(story,"Start",RhythmUnityConfig.MenuStoryStart,text.Get("nightStart"),start,true,RhythmUnityConfig.MenuPrimaryTextSize);
            ui.Button(story,"HowTo",RhythmUnityConfig.MenuStoryHelp,text.Get("howTo"),howTo);
            ui.Button(story,"Back",RhythmUnityConfig.MenuStoryBack,text.Get("storyBack"),backToEpisode);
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
            var outside = shade.gameObject.AddComponent<UnityEngine.UI.Button>(); outside.transition = UnityEngine.UI.Selectable.Transition.None; outside.onClick.AddListener(CloseAchievements);
            popupDesign = RhythmMenuUi.Group(popup,"Design");
            var panel = ui.Box(popupDesign,"Panel",RhythmUnityConfig.MenuAchievements,RhythmUnityConfig.MenuPanelRed,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuPanelBorder);
            var blocker = ui.Fill(panel,"Block",new Rect(Vector2.zero,RhythmUnityConfig.MenuAchievements.size),Color.clear); blocker.raycastTarget = true;
            ui.Label(panel,"Heading",RhythmUnityConfig.MenuAchievementsHeading,text.Get("achievements"),RhythmUnityConfig.MenuHowToHeadingSize);
            for (int i = 0; i < achievementRows.Length; i++)
            {
                var rect = RhythmUnityConfig.MenuAchievementRow; rect.y += i*RhythmUnityConfig.MenuAchievementRowStep;
                achievementRows[i] = ui.Label(panel,"Achievement"+i,rect,"",RhythmUnityConfig.MenuAchievementTextSize,null,true,TextAlignmentOptions.Left);
            }
            ui.Button(panel,"Close",RhythmUnityConfig.MenuAchievementsClose,text.Get("close"),CloseAchievements);
            CloseAchievements(); Show(false);
        }
        public void Select(NightDefinition night)
        {
            selected = night; nightLabel.text = text.Get(night.NumberKey);
            for (int i = 0; i < tileBorders.Length; i++)
            {
                bool playable = NightCatalog.All[i].Playable;
                tileGlows[i].gameObject.SetActive(playable);
                float border = playable ? RhythmUnityConfig.MenuSelectedBorder : RhythmUnityConfig.MenuBorder;
                RhythmMenuUi.SetBorder(tileBorders[i],RhythmUnityConfig.MenuNightTile.size,playable ? RhythmUnityConfig.MenuGold : RhythmUnityConfig.MenuMutedGold,border);
                var r = tileFills[i].rectTransform;
                r.anchoredPosition = new Vector2(border,-border); r.sizeDelta = RhythmUnityConfig.MenuNightTile.size-Vector2.one*border*2;
                tileLabels[i].color = playable ? RhythmUnityConfig.MenuCream : RhythmUnityConfig.MenuLocked;
                tileLabels[i].fontSize = playable ? RhythmUnityConfig.MenuSelectedTextSize : RhythmUnityConfig.MenuTileTextSize;
                var rect = RhythmUnityConfig.MenuNightTileText;
                if (playable) rect.height = RhythmUnityConfig.MenuNightTile.height;
                tileLabels[i].rectTransform.sizeDelta = rect.size;
            }
            string[] lines = text.Get(night.SynopsisKey).Split('\n');
            for (int i = 0; i < storyLines.Length; i++) storyLines[i].text = i < lines.Length ? lines[i] : string.Empty;
            storyLast.text = text.Get(night.Id+"StoryLast");
            RefreshAchievements();
        }
        private void RefreshAchievements()
        {
            var saved = NightAchievementStore.Load(selected.Id);
            for (int i = 0; i < stars.Length; i++)
            {
                var definition = RhythmAchievements.All[i]; bool earned = (saved & definition.Flag) != 0;
                stars[i].text = text.Get(earned ? "starEarned" : "starUnearned");
                stars[i].color = earned ? RhythmUnityConfig.MenuGold : RhythmUnityConfig.MenuLocked;
                achievementRows[i].text = string.Format(text.Get("achievementDetails"),text.Get(earned ? "starEarned" : "starUnearned"),text.Get(definition.TextKey),text.Get(definition.TextKey+"Condition"));
                achievementRows[i].color = earned ? RhythmUnityConfig.MenuGold : RhythmUnityConfig.MenuLocked;
            }
        }
        private void OpenAchievements() { RefreshAchievements(); popup.gameObject.SetActive(true); popup.SetAsLastSibling(); }
        private void CloseAchievements() => popup.gameObject.SetActive(false);
        public void Show(bool value)
        {
            root.gameObject.SetActive(value);
            if (!value) return;
            root.SetAsLastSibling(); SetStory(false); enteredAt = Time.unscaledTime; animateSakuya = true;
            Select(selected); SetHowToOpen(false); CloseAchievements();
        }
        public void SetStory(bool value)
        {
            bool returning = showingStory && !value;
            showingStory = value; selection.gameObject.SetActive(!value); story.gameObject.SetActive(value);
            speech.gameObject.SetActive(!value);
            if (value)
            {
                // Keep the shared artwork still, even if the tile was pressed during its entrance.
                animateSakuya = false;
                headingMotion.anchoredPosition = Vector2.zero;
            }
            else if (returning)
            {
                enteredAt = Time.unscaledTime; animateSakuya = false;
                headingMotion.anchoredPosition = new Vector2(-RhythmUnityConfig.MenuEnterLeftTravel,0);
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
            left.anchoredPosition = new Vector2((float)layout.LeftShift(RhythmUnityConfig.MenuLeftEdge),0);
            speech.anchoredPosition = new Vector2((float)layout.RightShift(RhythmUnityConfig.MenuRightEdge),0);
        }
        public void Present()
        {
            if (!root.gameObject.activeSelf || showingStory) return;
            float t = Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-enteredAt)/RhythmUnityConfig.MenuEnterSeconds));
            headingMotion.anchoredPosition = new Vector2(-(1-t)*RhythmUnityConfig.MenuEnterLeftTravel,0);
            if (animateSakuya) sakuya.anchoredPosition = new Vector2((1-t)*RhythmUnityConfig.MenuEnterRightTravel,0);
            float pulse = (1-Mathf.Cos(Time.unscaledTime*Mathf.PI*2/RhythmUnityConfig.MenuTileGlowPeriodSeconds))/2;
            float alpha = Mathf.Lerp(RhythmUnityConfig.MenuTileGlowMinAlpha,1,pulse);
            // CanvasGroup alpha leaves the glow's cached mesh intact.
            foreach (var glow in tileGlows) if (glow.gameObject.activeSelf) glow.alpha = alpha;
        }
    }
}
