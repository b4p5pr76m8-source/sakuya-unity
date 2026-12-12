#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    // 純粋に表示を作る。Button / GraphicRaycaster を作らず、ポインターは Screens だけに渡す。
    internal sealed class UiFactory : IDisposable
    {
        private readonly Dictionary<string, Texture2D> art;
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly TMP_FontAsset heading, body;
        private readonly Material gold, button;
        public readonly Sprite Disc, Ring, GearRing, Triangle, RoundedBubble, GrayWatch, BlueWatch;
        public UiFactory(Texture2D[] textures, TMP_FontAsset heading, TMP_FontAsset body)
        {
            art = textures.ToDictionary(t => t.name); this.heading = heading; this.body = body;
            gold = StyledMaterial(heading,Config.TextStyle.Gold.Outline,(float)Config.TextStyle.Gold.OutlineRatio,true);
            gold.SetTexture(ShaderUtilities.ID_FaceTex,GoldTexture());
            button = StyledMaterial(heading,Config.TextStyle.Button.Outline,(float)Config.TextStyle.Button.OutlineRatio,false);
            Disc = Shape("Disc",(x,y) => x*x+y*y <= Config.One);
            double inner = Config.One-Config.Draw.LineWidth/Config.Layout.Clock.GaugeRadius;
            Ring = Shape("GaugeRing",(x,y) => x*x+y*y <= Config.One && x*x+y*y >= inner*inner);
            double gearInner=Config.One-Config.WindDraw.LineWidth/Config.WindDraw.Radius;
            GearRing=Shape("GearRing",(x,y) => x*x+y*y <= Config.One && x*x+y*y >= gearInner*gearInner);
            Triangle = Shape("VisitorMarker",(x,y) => y <= Config.One && y >= -Config.One && Math.Abs(x) <= (Config.One-y)*Config.Half);
            RoundedBubble = Bubble();
            (GrayWatch,BlueWatch)=WatchVariants();
        }
        private (Sprite gray,Sprite blue) WatchVariants()
        {
            // 元画像は Read/Write 不要。小さな時計だけを一度読み、ブラウザ版と同じ灰色・青を作る。
            int width=(int)Config.Art.Watch.Width*UnityConfig.WatchRasterScale;
            int height=(int)Config.Art.Watch.Height*UnityConfig.WatchRasterScale;
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            var copy=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                Graphics.Blit(Texture("watch"),target); RenderTexture.active=target;
                copy.ReadPixels(new Rect(0,0,width,height),0,0); copy.Apply();
            }
            finally { RenderTexture.active=previous; RenderTexture.ReleaseTemporary(target); }
            var pixels=copy.GetPixels();
            for(int i=0;i<pixels.Length;i++)
            {
                var c=pixels[i]; float gray=(float)(c.r*Config.Fx.GrayWeights[0]+c.g*Config.Fx.GrayWeights[1]+c.b*Config.Fx.GrayWeights[2]);
                pixels[i]=new Color(gray,gray,gray,c.a);
            }
            copy.name="Gray Watch"; copy.SetPixels(pixels); copy.Apply(); owned.Add(copy);
            var graySprite=UnityEngine.Sprite.Create(copy,new Rect(0,0,width,height),Vector2.one*(float)Config.Half,UnityConfig.UiPixelsPerUnit); owned.Add(graySprite);
            for(int i=0;i<pixels.Length;i++)
            {
                var c=pixels[i]; pixels[i]=new Color(c.r*(float)Config.Fx.BlueTint[0],c.g*(float)Config.Fx.BlueTint[1],c.b*(float)Config.Fx.BlueTint[2],c.a);
            }
            var blue=new Texture2D(width,height,TextureFormat.RGBA32,false); blue.name="Blue Watch"; blue.SetPixels(pixels); blue.Apply(); owned.Add(blue);
            var blueSprite=UnityEngine.Sprite.Create(blue,new Rect(0,0,width,height),Vector2.one*(float)Config.Half,UnityConfig.UiPixelsPerUnit); owned.Add(blueSprite);
            return (graySprite,blueSprite);
        }
        private Texture2D GoldTexture()
        {
            int size=UnityConfig.UiTextureSize;
            var texture=new Texture2D(1,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size]; var stops=Config.TextStyle.Gold.Stops;
            for(int i=0;i<size;i++)
            {
                double t=Config.One-(double)i/(size-Config.One);
                int segment=t<=stops[1].Offset?0:1;
                var a=stops[segment]; var b=stops[segment+Config.One];
                pixels[i]=UnityEngine.Color.Lerp(Color(a.Color),Color(b.Color),(float)((t-a.Offset)/(b.Offset-a.Offset)));
            }
            texture.name="Gold text gradient"; texture.SetPixels(pixels); texture.Apply(); texture.wrapMode=TextureWrapMode.Clamp;
            owned.Add(texture); return texture;
        }
        private Material StyledMaterial(TMP_FontAsset font,string outline,float width,bool shadow)
        {
            var m = new Material(font.material); owned.Add(m);
            m.SetColor(ShaderUtilities.ID_OutlineColor,Color(outline)); m.SetFloat(ShaderUtilities.ID_OutlineWidth,width);
            m.EnableKeyword("OUTLINE_ON");
            if (shadow)
            {
                m.EnableKeyword("UNDERLAY_ON"); m.SetColor(ShaderUtilities.ID_UnderlayColor,UiColor.DarkOverlay(UnityConfig.GoldShadow));
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY,UnityConfig.UnderlayOffsetY);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness,UnityConfig.UnderlaySoftness);
            }
            return m;
        }
        public static Color Color(string hex) => ColorUtility.TryParseHtmlString(hex,out var c) ? c : UnityEngine.Color.white;
        public RectTransform Group(Transform parent,string name,Rect rect)
        {
            var go = new GameObject(name,typeof(RectTransform)) { layer = UnityConfig.UiLayer };
            var rt = (RectTransform)go.transform; rt.SetParent(parent,false); Place(rt,rect); return rt;
        }
        public static void Place(RectTransform rt,Rect rect)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = UnityConfig.TopLeft;
            rt.anchoredPosition = new Vector2(rect.x,-rect.y); rt.sizeDelta = rect.size;
        }
        public static Rect R(double x,double y,double w,double h) => UnityConfig.UiRect(x,y,w,h);
        public static Rect Center(double x,double y,double w,double h) => R(x-w*Config.Half,y-h*Config.Half,w,h);
        public Sprite Sprite(string name)
        {
            if (sprites.TryGetValue(name,out var s)) return s;
            Texture2D t = art[name];
            s = UnityEngine.Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*(float)Config.Half,UnityConfig.UiPixelsPerUnit);
            sprites[name] = s; owned.Add(s); return s;
        }
        public bool HasArt(string name) => art.ContainsKey(name);
        public Sprite Polygon(string name,IReadOnlyList<Vector2> points,int samples=1) => Shape(name,(x,y)=> {
            bool inside=false;
            for(int i=0,j=points.Count-1;i<points.Count;j=i++)
            {
                var a=points[i];var b=points[j];
                if((a.y>y)!=(b.y>y) && x<(b.x-a.x)*(y-a.y)/(b.y-a.y)+a.x) inside=!inside;
            }
            return inside;
        },samples);
        public Sprite Capsule(string name,Vector2 size,int samples) => Shape(name,(x,y)=> {
            double radius=Math.Min(size.x,size.y)*Config.Half;
            double dx=Math.Max(0,Math.Abs(x)*size.x*Config.Half-(size.x*Config.Half-radius));
            double dy=Math.Max(0,Math.Abs(y)*size.y*Config.Half-(size.y*Config.Half-radius));
            return dx*dx+dy*dy<=radius*radius;
        },samples);
        public Texture2D Texture(string name) => art[name];
        public UnityEngine.UI.Image Image(Transform parent,string name,Rect r,Sprite? sprite = null,Color? color = null)
        {
            var image = Group(parent,name,r).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite; image.color = color ?? UnityEngine.Color.white; image.raycastTarget = false;
            return image;
        }
        public UnityEngine.UI.Image Art(Transform parent,string name,Rect r) => Image(parent,name,r,Sprite(name));
        public RawImage Raw(Transform parent,string name,Rect r)
        {
            var image = Group(parent,name,r).gameObject.AddComponent<RawImage>(); image.texture = Texture(name); image.raycastTarget = false; return image;
        }
        public TextMeshProUGUI Text(Transform parent,string name,string value,double x,double y,double size,
            bool isHeading = false,string? color = null,double width = Config.VirtualWidth,bool isGold = false,bool isButton = false,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var text = Group(parent,name,Center(x,y,width,size*UnityConfig.TextBoxHeightFactor)).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = isHeading || isGold || isButton ? heading : body;
            text.fontSize = (float)size; text.text = value; text.alignment = align;
            text.color = Color(color ?? Config.Colors.Text); text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Overflow;
            text.richText = false;
            if (isGold)
            {
                text.fontSharedMaterial = gold; text.color = UnityEngine.Color.white;
                text.verticalMapping = TextureMappingOptions.Line;
            }
            if (isButton) { text.fontSharedMaterial = button; text.color = Color(Config.TextStyle.Button.Fill); }
            return text;
        }
        public CanvasGroup Button(Transform parent,string name,Rect r,string label)
        {
            var root = Group(parent,name,r); var cg = root.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            Art(root,"ui-button-red",R(0,0,r.width,r.height));
            Text(root,"Label",label,r.width*Config.Half,r.height*Config.Half,Config.ScreenDraw.ButtonFont,true,isButton:true,width:r.width);
            return cg;
        }
        // canvas の縦グラデーションと円弧用のマスク。生成物は実行時のみ所有し、終了時に破棄する。
        private Sprite Shape(string name,Func<double,double,bool> contains,int samples=1)
        {
            int size = UnityConfig.UiTextureSize; var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels = new Color[size*size];
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
            {
                int coverage=0;
                for(int sy=0;sy<samples;sy++) for(int sx=0;sx<samples;sx++)
                {
                    double px=(x+(sx+Config.Half)/samples)/size*(Config.One+Config.One)-Config.One;
                    double py=(y+(sy+Config.Half)/samples)/size*(Config.One+Config.One)-Config.One;
                    if(contains(px,py)) coverage++;
                }
                pixels[y*size+x] = samples==1
                    ? (coverage>0?UnityEngine.Color.white:UnityEngine.Color.clear)
                    : new Color(1,1,1,(float)coverage/(samples*samples));
            }
            texture.name=name;
            if(samples>1) { texture.wrapMode=TextureWrapMode.Clamp; texture.filterMode=FilterMode.Bilinear; }
            texture.SetPixels(pixels); texture.Apply(); owned.Add(texture);
            var sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*(float)Config.Half,UnityConfig.UiPixelsPerUnit); owned.Add(sprite); return sprite;
        }
        private Sprite Bubble()
        {
            double w=Config.Art.ResultLine.Width,h=Config.Art.ResultLine.Height,r=Config.Art.ResultLine.Radius;
            return Shape("SpeechBubble",(x,y) => {
                double dx=Math.Max(0,Math.Abs(x)*w*Config.Half-(w*Config.Half-r));
                double dy=Math.Max(0,Math.Abs(y)*h*Config.Half-(h*Config.Half-r));
                return dx*dx+dy*dy<=r*r;
            });
        }
        public RawImage Gradient(Transform parent,string name,Rect r,Color start,Color end,bool vertical = false,bool symmetric = false,bool darkOverlay = false)
        {
            int size = UnityConfig.UiTextureSize; var texture=new Texture2D(vertical?1:size,vertical?size:1,TextureFormat.RGBA32,false);
            var pixels=new Color[size];
            for(int i=0;i<size;i++)
            {
                float t=(float)i/(size-Config.One);
                if(symmetric) t=Config.One-Mathf.Abs(t*(Config.One+Config.One)-Config.One);
                var color=UnityEngine.Color.Lerp(start,end,t);
                // 端点だけでなく、ブラウザ側で補間した alpha を画素ごとに変換する。
                pixels[i]=darkOverlay?UiColor.DarkOverlay(color):color;
            }
            texture.SetPixels(pixels); texture.Apply(); texture.wrapMode=TextureWrapMode.Clamp; owned.Add(texture);
            var image=Group(parent,name,r).gameObject.AddComponent<RawImage>(); image.texture=texture; image.raycastTarget=false; return image;
        }
        public void Dispose() { foreach(var item in owned) UnityEngine.Object.Destroy(item); }
    }
}
