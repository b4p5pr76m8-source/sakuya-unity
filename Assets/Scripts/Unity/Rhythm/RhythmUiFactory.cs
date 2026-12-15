#nullable enable
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class RhythmUiFactory : IDisposable
    {
        internal Action<MenuSound>? PlaySound { get; set; }
        internal Func<bool>? CanInvoke { get; set; }
        internal RectTransform? LastPressed { get; private set; }
        internal void Invoke(RectTransform pressed,Action action,MenuSound sound,Func<bool>? accepts = null)
        {
            if (CanInvoke != null && !CanInvoke() || accepts != null && !accepts()) return;
            LastPressed = pressed;
            if (sound != MenuSound.None) PlaySound?.Invoke(sound);
            action();
        }
        private readonly TMP_FontAsset font;
        private readonly Texture2D texture;
        private readonly Sprite rounded;
        public RhythmUiFactory(TMP_FontAsset font)
        {
            this.font = font;
            int size = RhythmUnityConfig.PanelTextureSize;
            texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels = new Color[size*size];
            float radius = RhythmUnityConfig.PanelRadius;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0,Mathf.Abs(x + 0.5f - size/2f) - (size/2f-radius));
                float dy = Mathf.Max(0,Mathf.Abs(y + 0.5f - size/2f) - (size/2f-radius));
                pixels[y*size+x] = new Color(1,1,1,Mathf.Clamp01(radius - Mathf.Sqrt(dx*dx+dy*dy)));
            }
            texture.SetPixels(pixels); texture.Apply(); texture.wrapMode = TextureWrapMode.Clamp;
            float b = RhythmUnityConfig.PanelSpriteBorder;
            rounded = Sprite.Create(texture,new Rect(0,0,size,size),RhythmUnityConfig.Center,100,0,SpriteMeshType.FullRect,new Vector4(b,b,b,b));
        }
        public static RectTransform Rect(Transform parent, string name, Rect rect)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(parent,false);
            rt.anchorMin = rt.anchorMax = rt.pivot = RhythmUnityConfig.TopLeft;
            rt.anchoredPosition = new Vector2(rect.x,-rect.y); rt.sizeDelta = rect.size; return rt;
        }
        public UnityEngine.UI.Image Image(Transform parent, string name, Rect rect, Color color, bool round = false)
        {
            var image = Rect(parent,name,rect).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color; image.raycastTarget = false;
            if (round) { image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; }
            return image;
        }
        public RectTransform Panel(Transform parent, string name, Rect rect)
        {
            var root = Rect(parent,name,rect);
            Image(root,"Shadow",new Rect(RhythmUnityConfig.ShadowOffset.x,-RhythmUnityConfig.ShadowOffset.y,rect.width,rect.height),RhythmUnityConfig.Shadow,true);
            Image(root,"Border",new Rect(0,0,rect.width,rect.height),RhythmUnityConfig.Ink,true);
            float b = RhythmUnityConfig.PanelBorder;
            Image(root,"Cream",new Rect(b,b,rect.width-2*b,rect.height-2*b),RhythmUnityConfig.Cream,true);
            return root;
        }
        public TextMeshProUGUI Text(Transform parent, string name, Rect rect, string value, float size, Color? color = null)
        {
            var t = Rect(parent,name,rect).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font; t.fontSize = size; t.text = value; t.color = color ?? RhythmUnityConfig.Ink;
            t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; t.richText = false;
            t.textWrappingMode = TextWrappingModes.NoWrap; return t;
        }
        public UnityEngine.UI.Button Button(Transform parent, string name, Rect rect, string label, Action action,MenuSound sound = MenuSound.Normal,Func<bool>? accepts = null)
        {
            var root = Panel(parent,name,rect);
            var hit = Image(root,"Button",new Rect(0,0,rect.width,rect.height),Color.white,true);
            hit.raycastTarget = true; hit.color = RhythmUnityConfig.Cream;
            var button = hit.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = hit;
            var colors = button.colors; colors.highlightedColor = RhythmUnityConfig.Gold; colors.pressedColor = RhythmUnityConfig.Bonus; button.colors = colors;
            Text(hit.transform,"Label",new Rect(0,0,rect.width,rect.height),label,RhythmUnityConfig.ValueSize);
            button.onClick.AddListener(() => Invoke(hit.rectTransform,action,sound,accepts)); return button;
        }
        public void Dispose() { UnityEngine.Object.Destroy(rounded); UnityEngine.Object.Destroy(texture); }
    }
}
