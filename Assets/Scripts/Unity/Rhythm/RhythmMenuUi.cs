#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Dedicated menu styling; gameplay and calibration keep RhythmUiFactory unchanged.
    internal sealed class RhythmMenuUi : IDisposable
    {
        private readonly RhythmUiFactory ui;
        private readonly TMP_FontAsset headingFont, largeHeadingFont;
        private readonly List<Material> materials = new List<Material>();
        public RhythmMenuUi(RhythmUiFactory ui,TMP_FontAsset headingFont,TMP_FontAsset largeHeadingFont)
        { this.ui = ui; this.headingFont = headingFont; this.largeHeadingFont = largeHeadingFont; }
        internal RectTransform? LastPressed => ui.LastPressed;
        internal void Invoke(RectTransform pressed,Action action,MenuSound sound,Func<bool>? accepts = null) => ui.Invoke(pressed,action,sound,accepts);
        public void WarmGameplayText(RhythmText text)
        {
            string glyphs = text.Get("hudDigits")+text.Get("combo")+text.Get("chargeComplete")+text.Get("pauseHeading")+
                text.Get("finaleTitle")+text.Get("finaleBonus")+text.Get("timeStopNow")+text.Get("pauseCount3")+text.Get("pauseCount2")+text.Get("pauseCount1");
            headingFont.TryAddCharacters(glyphs); largeHeadingFont.TryAddCharacters(glyphs);
        }
        public static RectTransform Group(Transform parent,string name) => RhythmUiFactory.Rect(parent,name,new Rect(Vector2.zero,RhythmUnityConfig.MenuSize));
        public static T Graphic<T>(Transform parent,string name,Rect bounds) where T : MaskableGraphic
        {
            var rt = RhythmUiFactory.Rect(parent,name,bounds);
            // Custom graphics need the renderer before Graphic.OnEnable runs.
            rt.gameObject.AddComponent<CanvasRenderer>();
            var graphic = rt.gameObject.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }
        public TextMeshProUGUI Label(Transform parent,string name,Rect bounds,string value,float size,Color? color = null,bool body = false,TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var label = ui.Text(parent,name,bounds,value,size,color ?? RhythmUnityConfig.MenuCream);
            if (!body) label.font = headingFont;
            label.alignment = alignment; return label;
        }
        public TextMeshProUGUI OutlinedLabel(Transform parent,string name,Rect bounds,string value,float size,Color color,float width,bool body = false)
        {
            var group = RhythmUiFactory.Rect(parent,name,bounds);
            var local = new Rect(Vector2.zero,bounds.size);
            if (body)
            {
                // The existing body atlas has small padding. Offset copies preserve it unchanged.
                for (int i = 0; i < RhythmUnityConfig.MenuBodyStrokeCopies; i++)
                {
                    float a = i*Mathf.PI*2/RhythmUnityConfig.MenuBodyStrokeCopies;
                    var offset = local; offset.position += new Vector2(Mathf.Cos(a),Mathf.Sin(a))*width;
                    Label(group,"Stroke"+i,offset,value,size,RhythmUnityConfig.MenuRed,true);
                }
            }
            else
            {
                var outline = Label(group,"Stroke",local,value,size,RhythmUnityConfig.MenuRed);
                Dilate(outline,width);
            }
            return Label(group,"Face",local,value,size,color,body);
        }
        private void Dilate(TextMeshProUGUI label,float width,bool clamp = false,float maxDilate = 1)
        {
            var font = label.font;
            var material = new Material(font.material); materials.Add(material);
            material.EnableKeyword(ShaderUtilities.Keyword_Ratios);
            material.SetFloat(ShaderUtilities.ID_ScaleRatio_A,1);
            material.SetFloat(ShaderUtilities.ID_WeightNormal,0);
            material.SetFloat(ShaderUtilities.ID_WeightBold,0);
            float dilate = width*font.faceInfo.pointSize/(label.fontSize*material.GetFloat(ShaderUtilities.ID_GradientScale));
            material.SetFloat(ShaderUtilities.ID_FaceDilate,clamp ? Mathf.Clamp(dilate,0,maxDilate) : dilate);
            label.fontSharedMaterial = material; label.extraPadding = false; label.UpdateMeshPadding();
        }
        public UnityEngine.UI.Image Fill(Transform parent,string name,Rect bounds,Color color) => ui.Image(parent,name,bounds,color);
        public UnityEngine.UI.Image[] Border(Transform parent,Vector2 size,Color color,float width)
        {
            var edges = new UnityEngine.UI.Image[4];
            edges[0] = Fill(parent,"Top",new Rect(),color);
            edges[1] = Fill(parent,"Bottom",new Rect(),color);
            edges[2] = Fill(parent,"Left",new Rect(),color);
            edges[3] = Fill(parent,"Right",new Rect(),color);
            SetBorder(edges,size,color,width);
            return edges;
        }
        public static void SetBorder(UnityEngine.UI.Image[] edges,Vector2 size,Color color,float width)
        {
            Rect[] bounds = { new Rect(0,0,size.x,width),new Rect(0,size.y-width,size.x,width),
                new Rect(0,width,width,size.y-2*width),new Rect(size.x-width,width,width,size.y-2*width) };
            for (int i = 0; i < edges.Length; i++)
            {
                edges[i].color = color;
                edges[i].rectTransform.anchoredPosition = new Vector2(bounds[i].x,-bounds[i].y);
                edges[i].rectTransform.sizeDelta = bounds[i].size;
            }
        }
        public RectTransform Box(Transform parent,string name,Rect bounds,Color fill,Color border,float width)
        {
            var rt = RhythmUiFactory.Rect(parent,name,bounds);
            Border(rt,bounds.size,border,width);
            Fill(rt,"Fill",new Rect(width,width,bounds.width-2*width,bounds.height-2*width),fill);
            return rt;
        }
        public UnityEngine.UI.Button Button(Transform parent,string name,Rect bounds,string label,Action action,bool primary = false,float size = RhythmUnityConfig.MenuSecondaryTextSize,Color? border = null,Color? fill = null,float borderWidth = RhythmUnityConfig.MenuBorder,float drop = RhythmUnityConfig.MenuButtonDrop,MenuSound? sound = null,Func<bool>? accepts = null,Func<MenuSound>? soundKind = null)
        {
            var rt = RhythmUiFactory.Rect(parent,name,bounds);
            if (primary) Fill(rt,"Drop",new Rect(0,drop,bounds.width,bounds.height),RhythmUnityConfig.MenuButtonEdge);
            var hit = Fill(rt,"Hit",new Rect(Vector2.zero,bounds.size),primary ? border ?? RhythmUnityConfig.MenuGold : Color.clear); hit.raycastTarget = true;
            if (!primary)
            {
                float b = borderWidth;
                Border(hit.transform,bounds.size,border ?? RhythmUnityConfig.MenuGold,b);
                Fill(hit.transform,"Red",new Rect(b,b,bounds.width-2*b,bounds.height-2*b),fill ?? RhythmUnityConfig.MenuRed);
            }
            var button = hit.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = hit;
            Label(hit.transform,"Label",new Rect(Vector2.zero,bounds.size),label,size,primary ? RhythmUnityConfig.MenuInk : RhythmUnityConfig.MenuCream);
            button.onClick.AddListener(() => ui.Invoke(hit.rectTransform,action,soundKind != null ? soundKind() : sound ?? (primary ? MenuSound.Forward : MenuSound.Normal),accepts)); return button;
        }
        public RectTransform Heading(Transform parent,string name,Rect bounds,string value,float size,float goldWidth,float redWidth,float angle,bool rich = false,bool centeredRotation = false,float shadowSize = 0,float shadowTopOffset = 0,bool largeFont = true,Vector2? shadowOffset = null,bool clampDilate = false,float maxDilate = 1)
        {
            var rt = RhythmUiFactory.Rect(parent,name,bounds);
            // CSS rotates around the bottom left. Moving the pivot must preserve the unrotated rect.
            rt.pivot = centeredRotation ? RhythmUnityConfig.Center : Vector2.zero;
            rt.anchoredPosition += centeredRotation ? new Vector2(bounds.width/2,-bounds.height/2) : new Vector2(0,-bounds.height);
            rt.localRotation = Quaternion.Euler(0,0,angle);
            Color[] colors = { RhythmUnityConfig.MenuShadow,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuStrokeRed,RhythmUnityConfig.MenuCream };
            float[] widths = { goldWidth,goldWidth,redWidth,0 };
            for (int i = 0; i < colors.Length; i++)
            {
                var rect = new Rect(Vector2.zero,bounds.size);
                float layerSize = i == 0 && shadowSize > 0 ? shadowSize : size;
                // CSS line-height:1 centers the font's ascent/descent in a one-em line box.
                // TMP TopLeft instead puts the full ascent below the top of the rect.
                var font = largeFont ? largeHeadingFont : headingFont;
                var face = font.faceInfo;
                rect.y += (layerSize-(face.ascentLine-face.descentLine)*layerSize/face.pointSize)/2;
                if (i == 0)
                {
                    var shadow = shadowOffset ?? RhythmUnityConfig.MenuHeadingShadow;
                    rect.position += new Vector2(shadow.x,-shadow.y+shadowTopOffset);
                }
                var t = Label(rt,"Layer"+i,rect,value,layerSize,colors[i],false,TextAlignmentOptions.TopLeft);
                t.font = font;
                t.richText = rich;
                // FaceDilate = stroke width * pointSize / (fontSize * GradientScale).
                Dilate(t,widths[i],clampDilate,maxDilate);
            }
            return rt;
        }
        public static void Fit(RhythmScreenSpace space,RectTransform rt,bool top = false)
        {
            var layout = space.MenuLayout;
            Rect viewport = space.Viewport;
            rt.localScale = Vector3.one*(float)layout.Scale;
            rt.anchoredPosition = new Vector2(viewport.x+(float)layout.OriginX,-viewport.y-(float)(top ? layout.TopY : layout.BottomY));
        }
        public void Dispose() { foreach (var material in materials) UnityEngine.Object.Destroy(material); materials.Clear(); }
    }
    public sealed class MenuGradientGraphic : MaskableGraphic
    {
        public bool TitleFade;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect;
            if (TitleFade)
            {
                float stop = r.yMax-r.height*RhythmUnityConfig.MenuTitleFadeSolid/RhythmUnityConfig.MenuTitleFadeEnd;
                Quad(vh,r.xMin,r.xMax,stop,r.yMax,RhythmUnityConfig.MenuRed,RhythmUnityConfig.MenuRed);
                Color clear = RhythmUnityConfig.MenuRed; clear.a = 0;
                Quad(vh,r.xMin,r.xMax,r.yMin,stop,clear,RhythmUnityConfig.MenuRed);
            }
            else
            {
                float middle = r.xMin+r.width*RhythmUnityConfig.MenuVeilMiddleStop;
                Horizontal(vh,r.xMin,middle,r.yMin,r.yMax,RhythmUnityConfig.MenuVeilLeft,RhythmUnityConfig.MenuVeilMiddle);
                float right = r.xMin+r.width*RhythmUnityConfig.MenuVeilRightStop;
                Horizontal(vh,middle,right,r.yMin,r.yMax,RhythmUnityConfig.MenuVeilMiddle,RhythmUnityConfig.MenuVeilRight);
                Horizontal(vh,right,r.xMax,r.yMin,r.yMax,RhythmUnityConfig.MenuVeilRight,RhythmUnityConfig.MenuVeilRight);
            }
        }
        private static void Quad(VertexHelper v,float x0,float x1,float y0,float y1,Color bottom,Color top) =>
            Add(v,new Vector2(x0,y0),new Vector2(x1,y0),new Vector2(x1,y1),new Vector2(x0,y1),bottom,bottom,top,top);
        private static void Horizontal(VertexHelper v,float x0,float x1,float y0,float y1,Color left,Color right) =>
            Add(v,new Vector2(x0,y0),new Vector2(x1,y0),new Vector2(x1,y1),new Vector2(x0,y1),left,right,right,left);
        private static void Add(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int i = v.currentVertCount; v.AddVert(a,ca,Vector2.zero); v.AddVert(b,cb,Vector2.zero); v.AddVert(c,cc,Vector2.zero); v.AddVert(d,cd,Vector2.zero);
            v.AddTriangle(i,i+1,i+2); v.AddTriangle(i,i+2,i+3);
        }
    }
}
