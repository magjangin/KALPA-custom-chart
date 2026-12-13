using System;
using System.Collections.Generic;
using System.Globalization;
using KalpaCustomChartMod.Managers;
using UnityEngine;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Real-time judgment timing bar drawn on the uGUI Overlay.
    /// Convention: positive offset = FAST (above / right), negative = SLOW (below / left).
    /// </summary>
    public static class JudgmentBar
    {
        private readonly record struct HitTick(float OffsetMs, float TimeAdded, Color Color);

        private const float Duration = 1.5f;
        private static readonly List<HitTick> HitHistory = new();
        private static readonly string[] JudgeNames = { "PERFECT+", "PERFECT", "GREAT", "GOOD" };
        private static readonly Color[] JudgeColors =
        {
            Overlay.Rgba(0.3f, 0.72f, 1f, 1f),
            Overlay.Rgba(0.95f, 0.95f, 0.95f, 1f),
            Overlay.Rgba(1f, 0.85f, 0.2f, 1f),
            Overlay.Rgba(0.95f, 0.25f, 0.25f, 1f),
        };
        private static readonly Color Background = Overlay.Rgba(0.08f, 0.08f, 0.08f, 0.65f);
        private static readonly Color YellowRange = Overlay.Rgba(0.65f, 0.55f, 0.12f, 0.18f);
        private static readonly Color WhiteRange = Overlay.Rgba(0.75f, 0.75f, 0.75f, 0.2f);
        private static readonly Color BlueRange = Overlay.Rgba(0.2f, 0.5f, 0.85f, 0.32f);
        private static readonly Color CenterLine = Overlay.White;
        private static readonly Color UnknownJudge = Overlay.Rgba(0.7f, 0.7f, 0.7f, 1f);

        private static float _lastHitTime = -999f;
        private static Color _lastHitColor;
        private static string _lastHitText = "";
        private static float _lastHitOffsetMs;
        private static int _lastHitJudge;
        private static bool _labelDirty;
        private static int _firstActiveIndex;

        private static readonly Dictionary<(int, int, int), Sprite> ShapeCache = new();
        private static readonly HashSet<(int, int, int)> ShapeFailed = new();

        /// <summary>
        /// deltaMs = inputTimeMs - noteTimeMs (negative = early/FAST, positive = late/SLOW).
        /// Negated internally so positive = FAST (drawn above / right).
        /// </summary>
        public static void RegisterHit(float deltaMs, int gradeIndex)
        {
            if (!float.IsFinite(deltaMs)) return;
            float offsetMs = -deltaMs;
            if (offsetMs == 0f) offsetMs = 0f; // clear -0.0f sign bit
            float now = Time.time;
            var color = gradeIndex >= 0 && gradeIndex < JudgeColors.Length ? JudgeColors[gradeIndex] : UnknownJudge;
            _lastHitTime = now;
            _lastHitColor = color;
            _lastHitOffsetMs = offsetMs;
            _lastHitJudge = gradeIndex;
            _labelDirty = true;
            HitHistory.Add(new HitTick(offsetMs, now, color));
        }

        public static void Reset()
        {
            HitHistory.Clear();
            _firstActiveIndex = 0;
            _lastHitTime = -999f;
            _lastHitText = "";
            _labelDirty = false;
            ShapeFailed.Clear();

            if (ShapeCache.Count > 64)
            {
                Overlay.InvalidateSpriteCache();
                foreach (var s in ShapeCache.Values)
                {
                    if (s == null) continue;
                    var t = s.texture;
                    UnityEngine.Object.Destroy(s);
                    if (t != null) UnityEngine.Object.Destroy(t);
                }
                ShapeCache.Clear();
            }
        }

        public static void Draw(float now)
        {
            if (!ModConfig.EnableJudgmentBar || !PlayState.IsPlaying || ModConfig.CinemaMode)
                return;

            while (_firstActiveIndex < HitHistory.Count && now - HitHistory[_firstActiveIndex].TimeAdded > Duration)
                _firstActiveIndex++;

            if (_firstActiveIndex >= 16 || (_firstActiveIndex > 0 && _firstActiveIndex * 2 >= HitHistory.Count))
            {
                HitHistory.RemoveRange(0, _firstActiveIndex);
                _firstActiveIndex = 0;
            }

            float screenW = Overlay.ScreenWidth, screenH = Overlay.ScreenHeight;
            bool vertical = ModConfig.JudgmentBarVertical;
            int shape = ModConfig.JudgmentBarShape;
            int rangeShape = ModConfig.JudgmentBarRangeShape == -1 ? shape : ModConfig.JudgmentBarRangeShape;
            bool left = ModConfig.JudgmentBarLeft;
            bool right = ModConfig.JudgmentBarRight;

            float barW = vertical ? 24f : 300f;
            float barH = vertical ? 300f : 24f;
            float cx = left ? (vertical ? 60f : 60f + barW / 2f)
                     : right ? (vertical ? screenW - 60f : screenW - 60f - barW / 2f)
                     : (vertical ? 60f : screenW / 2f);
            float cy = screenH / 2f;

            var ranges = PlayState.RangeMs;
            float maxMs = ranges[3];
            if (!(maxMs > 0f) || !float.IsFinite(maxMs)) maxMs = 170f;
            float pxPerMs = (vertical ? barH / 2f : barW / 2f) / maxMs;

            DrawShape(shape, new Box(cx - barW / 2f, cy - barH / 2f, barW, barH), Background);
            DrawRangeBox(cx, cy, barW, barH, vertical, ranges[2] * 2f * pxPerMs, YellowRange, rangeShape);
            DrawRangeBox(cx, cy, barW, barH, vertical, ranges[1] * 2f * pxPerMs, WhiteRange, rangeShape);
            DrawRangeBox(cx, cy, barW, barH, vertical, ranges[0] * 2f * pxPerMs, BlueRange, rangeShape);

            Overlay.Rect(
                vertical
                    ? new Box(cx - barW / 2f - 2f, cy - 1f, barW + 4f, 2f)
                    : new Box(cx - 1f, cy - barH / 2f - 2f, 2f, barH + 4f),
                CenterLine);

            for (int i = _firstActiveIndex; i < HitHistory.Count; i++)
            {
                var tick = HitHistory[i];
                float off = Math.Clamp(tick.OffsetMs, -maxMs, maxMs) * pxPerMs;
                var c = Overlay.WithAlpha(tick.Color, Overlay.Clamp01(1f - (now - tick.TimeAdded) / Duration) * 0.9f);
                Overlay.Rect(
                    vertical
                        ? new Box(cx - barW / 2f - 1f, cy - off - 1f, barW + 2f, 2f)
                        : new Box(cx + off - 1f, cy - barH / 2f - 1f, 2f, barH + 2f),
                    c);
            }

            float sinceLast = now - _lastHitTime;
            if (sinceLast < 0f || sinceLast >= Duration) return;

            if (_labelDirty)
            {
                _labelDirty = false;
                float ms = MathF.Abs(_lastHitOffsetMs) < 0.05f ? 0f : _lastHitOffsetMs;
                string name = _lastHitJudge >= 0 && _lastHitJudge < JudgeNames.Length ? JudgeNames[_lastHitJudge] : "HIT";
                string sign = ms > 0f ? "+" : "";
                string side = ms > 0f ? " (FAST)" : ms < 0f ? " (SLOW)" : "";
                _lastHitText = $"{sign}{ms.ToString("F1", CultureInfo.InvariantCulture)} ms · {name}{side}";
            }

            bool labelOnLeft = vertical && right;
            var label = !vertical ? new Box(cx - 130f, cy - barH / 2f - 28f, 260f, 24f)
                      : labelOnLeft ? new Box(cx - barW / 2f - 270f, cy - 12f, 260f, 24f)
                      : new Box(cx + barW / 2f + 10f, cy - 12f, 260f, 24f);
            Overlay.Label(label, _lastHitText, Overlay.WithAlpha(_lastHitColor, Overlay.Clamp01(1f - sinceLast / Duration)), 16,
                labelOnLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, outline: true);
        }

        private static void DrawRangeBox(float cx, float cy, float barW, float barH, bool vertical, float size, Color color, int shape)
            => DrawShape(shape,
                vertical
                    ? new Box(cx - barW / 2f + 1f, cy - size / 2f, barW - 2f, size)
                    : new Box(cx - size / 2f, cy - barH / 2f + 1f, size, barH - 2f),
                color);

        private static void DrawShape(int shape, Box b, Color color)
        {
            int w = (int)MathF.Round(b.W);
            int h = (int)MathF.Round(b.H);
            if (!ShapeMask.IsShape(shape, w, h))
            {
                Overlay.Rect(b, color);
                return;
            }

            var key = (shape, w, h);
            if (!ShapeCache.TryGetValue(key, out var sprite) && !ShapeFailed.Contains(key))
            {
                sprite = CreateShapeSprite(shape, w, h);
                if (sprite != null) ShapeCache[key] = sprite;
                else ShapeFailed.Add(key);
            }

            Overlay.Rect(b, color, sprite);
        }

        private static Sprite CreateShapeSprite(int shape, int w, int h)
        {
            try
            {
                byte[] rgba = ShapeMask.Build(shape, w, h);
                if (rgba == null) return null;

                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var pixels = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(w * h);
                for (int y = 0; y < h; y++)
                {
                    int srcRow = (h - 1 - y) * w * 4;
                    int dstRow = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        int si = srcRow + x * 4;
                        pixels[dstRow + x] = new Color32(rgba[si], rgba[si + 1], rgba[si + 2], rgba[si + 3]);
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, true);

                var sprite = Overlay.MakeSprite(tex);
                if (sprite == null) UnityEngine.Object.Destroy(tex);
                return sprite;
            }
            catch
            {
                return null;
            }
        }
    }
}
