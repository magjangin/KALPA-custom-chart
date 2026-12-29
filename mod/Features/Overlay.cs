using System;
using System.Collections.Generic;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace KalpaCustomChartMod.Features
{
    public readonly record struct Box(float X, float Y, float W, float H)
    {
        public float XMax => X + W;
        public float YMax => Y + H;
    }

    /// <summary>
    /// Pooled uGUI ScreenSpaceOverlay canvas for JudgmentBar & KeyViewer (works on Unity 6 IL2CPP even when IMGUI is stripped).
    /// </summary>
    public static class Overlay
    {
        private sealed class Item
        {
            public readonly Graphic Graphic;
            public readonly GameObject Go;
            public readonly RectTransform Rt;
            public readonly Image Image;
            public readonly Text Text;
            public readonly Outline Outline;
            public bool Active;
            public long SiblingOrder;
            public Box Box;
            public int Layout = -1;
            public Color Color = Rgba(-1f, -1f, -1f, -1f);
            public Sprite Sprite;
            public string Label;
            public int FontSize;
            public TextAnchor Anchor = (TextAnchor)(-1);
            public bool? OutlineOn;
            public bool Korean;

            public Item(Graphic g, GameObject go, Image image, Text text, Outline outline, long siblingOrder)
            {
                Graphic = g;
                Go = go;
                Rt = g.rectTransform;
                Image = image;
                Text = text;
                Outline = outline;
                SiblingOrder = siblingOrder;
                Active = true;
            }
        }

        private static GameObject _root;
        private static RectTransform _rootRect;
        private static readonly List<Item> Images = new();
        private static readonly List<Item> Texts = new();
        private static readonly List<Item> Drawn = new();
        private static int _imageIndex, _textIndex, _layout;
        private static long _siblingSeq;
        private static float _scale = 1f, _screenH;
        private static Font _font, _koreanFont;
        private static bool _koreanFontTried;
        private static Sprite _whiteSprite;
        private static bool _failed;
        private static int _consecutiveFailures;
        private static bool _ready;
        private static bool _anyVisible;
        private const int RecheckFrames = 30;
        private static int _recheckCountdown;

        public static readonly Color White = Rgba(1f, 1f, 1f, 1f);
        public static float ScreenWidth { get; private set; }
        public static float ScreenHeight => _screenH;

        public static Color Rgba(float r, float g, float b, float a) => new() { r = r, g = g, b = b, a = a };
        public static Color FromConfig(RgbaColor c) => Rgba(c.R, c.G, c.B, c.A);
        public static Color WithAlpha(Color c, float a) => Rgba(c.r, c.g, c.b, a);
        public static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;

        public static bool Begin()
        {
            if (_failed) return false;
            try
            {
                if (!_ready || --_recheckCountdown <= 0)
                {
                    _recheckCountdown = RecheckFrames;
                    if (_root == null) Create();
                    else if (_font == null)
                    {
                        _font = ResolveFont();
                        if (_font != null)
                            for (int i = 0; i < Texts.Count; i++) { Texts[i].Text.font = _font; Texts[i].Korean = false; }
                    }
                    _ready = true;
                    float scale = _rootRect.localScale.x;
                    if (scale <= 0f) scale = 1f;
                    float w = Screen.width, h = Screen.height;
                    if (scale != _scale || h != _screenH || w != ScreenWidth)
                    {
                        _scale = scale;
                        _screenH = h;
                        ScreenWidth = w;
                        _layout++;
                    }
                }
                _imageIndex = _textIndex = 0;
                Drawn.Clear();
                _consecutiveFailures = 0;
                return true;
            }
            catch (Exception ex)
            {
                _ready = false;
                _recheckCountdown = 0;
                if (++_consecutiveFailures >= 3) _failed = true;
                MelonLogger.Error($"[Overlay] Overlay canvas error ({_consecutiveFailures}/3): {ex.Message}");
                return false;
            }
        }

        public static void End()
        {
            if (!_ready) return;
            Hide(Images, _imageIndex);
            Hide(Texts, _textIndex);

            long prev = -1;
            for (int i = 0; i < Drawn.Count; i++)
            {
                var item = Drawn[i];
                if (item.SiblingOrder <= prev)
                {
                    item.Rt.SetAsLastSibling();
                    item.SiblingOrder = ++_siblingSeq;
                }
                prev = item.SiblingOrder;
            }
        }

        public static void Rect(Box b, Color color, Sprite sprite = null)
        {
            if (!_ready) return;
            if (_imageIndex == Images.Count)
            {
                var go = NewChild("Rect");
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                Images.Add(new Item(img, go, img, null, null, ++_siblingSeq));
            }
            var it = Images[_imageIndex++];
            sprite ??= _whiteSprite;
            if (!ReferenceEquals(it.Sprite, sprite))
            {
                it.Image.sprite = sprite;
                it.Sprite = sprite;
            }
            Show(it, b, color);
        }

        public static void Label(Box b, string text, Color color, int fontSize, TextAnchor anchor, bool outline, bool korean = false)
        {
            if (!_ready || _font == null) return;
            text ??= "";
            if (_textIndex == Texts.Count)
            {
                var go = NewChild("Label");
                var t = go.AddComponent<Text>();
                t.font = _font;
                t.fontStyle = FontStyle.Bold;
                t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                var o = go.AddComponent<Outline>();
                o.effectDistance = new Vector2 { x = 1.5f, y = -1.5f };
                Texts.Add(new Item(t, go, null, t, o, ++_siblingSeq));
            }
            var it = Texts[_textIndex++];
            var txt = it.Text;
            if (it.Korean != korean) { txt.font = korean ? KoreanFont() : _font; it.Korean = korean; }
            if (it.Label != text) { txt.text = text; it.Label = text; }
            if (it.FontSize != fontSize) { txt.fontSize = fontSize; it.FontSize = fontSize; }
            if (it.Anchor != anchor) { txt.alignment = anchor; it.Anchor = anchor; }
            bool outlineChanged = it.OutlineOn != outline;
            if (outlineChanged) { it.Outline.enabled = outline; it.OutlineOn = outline; }
            if (outline && (outlineChanged || it.Color.a != color.a))
                it.Outline.effectColor = Rgba(0f, 0f, 0f, 0.8f * color.a);
            Show(it, b, color);
        }

        public static void HideAll()
        {
            if (!_ready || !_anyVisible) return;
            if (_root == null) { _ready = false; _anyVisible = false; return; }
            Hide(Images, 0);
            Hide(Texts, 0);
            Drawn.Clear();
            _anyVisible = false;
        }

        public static void InvalidateSpriteCache()
        {
            for (int i = 0; i < Images.Count; i++)
                Images[i].Sprite = null;
        }

        public static Sprite MakeSprite(Texture2D tex)
        {
            if (tex == null) return null;
            var s = Sprite.Create(tex, new UnityEngine.Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return s;
        }

        private static void Show(Item it, Box b, Color color)
        {
            if (it.Layout != _layout || it.Box != b)
            {
                it.Rt.anchoredPosition = new Vector2 { x = b.X / _scale, y = (_screenH - b.Y - b.H) / _scale };
                it.Rt.sizeDelta = new Vector2 { x = b.W / _scale, y = b.H / _scale };
                it.Box = b;
                it.Layout = _layout;
            }
            var c = it.Color;
            if (c.r != color.r || c.g != color.g || c.b != color.b || c.a != color.a)
            {
                it.Graphic.color = color;
                it.Color = color;
            }
            if (!it.Active) { it.Go.SetActive(true); it.Active = true; }
            _anyVisible = true;
            Drawn.Add(it);
        }

        private static void Hide(List<Item> items, int from)
        {
            for (int i = from; i < items.Count; i++)
            {
                if (!items[i].Active) continue;
                items[i].Go.SetActive(false);
                items[i].Active = false;
            }
        }

        /// <summary>The built-in font has no Hangul of its own, so Korean sentences use a Windows font.</summary>
        private static Font KoreanFont()
        {
            if (_koreanFont == null && !_koreanFontTried)
            {
                _koreanFontTried = true;
                try
                {
                    _koreanFont = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 22);
                    if (_koreanFont != null) _koreanFont.hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
                catch (Exception ex) { MelonLogger.Warning($"[Overlay] Korean font unavailable: {ex.Message}"); }
            }
            return _koreanFont != null ? _koreanFont : _font;
        }

        private static Font ResolveFont()
        {
            Font font = null;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            if (font == null)
            {
                try
                {
                    var fonts = Resources.FindObjectsOfTypeAll<Font>();
                    if (fonts != null && fonts.Length > 0) font = fonts[0];
                }
                catch { }
            }
            return font;
        }

        private static void Create()
        {
            _ready = false;
            _siblingSeq = 0;
            Images.Clear();
            Texts.Clear();
            Drawn.Clear();

            _root = new GameObject("KalpaCustomModOverlay");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            _root.hideFlags = HideFlags.DontUnloadUnusedAsset;
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            _rootRect = _root.GetComponent<RectTransform>();

            if (_whiteSprite == null)
            {
                var tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, White);
                tex.Apply();
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _whiteSprite = MakeSprite(tex);
                if (_whiteSprite == null) UnityEngine.Object.Destroy(tex);
            }

            _font = ResolveFont();
            if (ModConfig.DebugLog)
                MelonLogger.Msg($"[Overlay] Created overlay canvas (font={(_font != null ? _font.name : "none")}).");
        }

        private static GameObject NewChild(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var rt = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            return go;
        }
    }
}
