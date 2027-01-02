using System;
using System.Collections.Generic;
using System.Globalization;
using KalpaCustomChartMod.Loaders;

namespace KalpaCustomChartMod.Managers
{
    /// <summary>
    /// Pure parsing, color conversion, migration, and launch-reset helpers for SaveCustomKey\config.txt.
    /// Shared standard across Sixtar Gate: STARTRAIL / PIU RISE / DEFLATE / KALPA custom chart mods.
    /// </summary>
    public static class ModConfigParser
    {
        /// <summary>info.txt와 같은 구분자. <c>AutoPlay: 1</c>이나 전각 <c>AutoPlay＝1</c>이 조용히 무시되지 않게 한다.</summary>
        private static readonly char[] KeyValueSeparators = { '=', ':', '＝', '：' };

        /// <summary>커스텀 모드들이 같은 뜻으로 읽는 낱말. 한 모드의 config.txt에서 되던 낱말이 다른 모드에서 "알 수 없는 값"이 되지 않게 목록을 맞춘다.</summary>
        private static readonly HashSet<string> TrueWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1", "true", "t", "on", "yes", "y", "enable", "enabled", "켜기", "켜짐", "켬", "사용", "활성", "활성화", "참", "트루", "예", "是", "开", "开启", "启用", "对", "オン", "有効"
        };

        private static readonly HashSet<string> FalseWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "0", "false", "f", "off", "no", "n", "disable", "disabled", "끄기", "꺼짐", "끔", "미사용", "사용안함", "사용 안함", "사용 안 함", "비활성", "비활성화", "거짓", "폴스", "아니오", "아니요", "否", "关", "关闭", "禁用", "错", "オフ", "無効"
        };

        private static readonly string[] LineSeparators = { "\r\n", "\n", "\r" };
        private static readonly Dictionary<string, (float R, float G, float B, float A)> NamedColors = BuildNamedColors();

        private static Dictionary<string, (float R, float G, float B, float A)> BuildNamedColors()
        {
            var colors = new Dictionary<string, (float R, float G, float B, float A)>(StringComparer.Ordinal);
            void Add((float, float, float, float) color, params string[] names)
            {
                foreach (string name in names) colors[name] = color;
            }

            Add((0.15f, 0.75f, 0.85f, 0.85f), "cyan", "시안", "청록", "청록색", "민트", "민트색");
            Add((1f, 0.25f, 0.5f, 0.9f), "magenta", "pink", "마젠타", "분홍", "분홍색", "핫핑크");
            Add((1f, 0.85f, 0.2f, 0.9f), "yellow", "노랑", "노란색", "황색");
            Add((0.95f, 0.25f, 0.25f, 0.9f), "red", "빨강", "빨간색", "적색");
            Add((0.2f, 0.5f, 0.85f, 0.9f), "blue", "파랑", "파란색", "청색");
            Add((0.25f, 0.85f, 0.35f, 0.9f), "green", "초록", "초록색", "녹색");
            Add((0.95f, 0.95f, 0.95f, 0.9f), "white", "흰색", "하양", "백색");
            Add((0.08f, 0.08f, 0.08f, 0.85f), "black", "검정", "검은색", "흑색");
            Add((1f, 0.55f, 0.15f, 0.9f), "orange", "주황", "주황색");
            Add((0.65f, 0.35f, 0.85f, 0.9f), "purple", "violet", "보라", "보라색", "자색");
            Add((0.4f, 0.75f, 1f, 0.9f), "sky", "skyblue", "하늘", "하늘색");
            return colors;
        }

        public static Dictionary<string, string> ParseLines(IEnumerable<string> lines)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (lines == null) return map;

            foreach (var raw in lines)
            {
                if (raw == null) continue;
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal))
                    continue;

                int eq = line.IndexOfAny(KeyValueSeparators);
                if (eq <= 0) continue;

                string key = line.Substring(0, eq).Trim();
                string val = StripInlineComment(line.Substring(eq + 1).Trim());
                if (key.Length > 0)
                    map[key] = val;
            }

            return map;
        }

        public static string StripInlineComment(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            int cut = InlineCommentStart(value);
            return cut < 0 ? value : value.Substring(0, cut).TrimEnd();
        }

        public static int InlineCommentStart(string value)
        {
            if (string.IsNullOrEmpty(value)) return -1;
            for (int i = 1; i < value.Length; i++)
            {
                if (!char.IsWhiteSpace(value[i - 1])) continue;
                if (value[i] == '#') return i - 1;
                if (value[i] == '/' && i + 1 < value.Length && value[i + 1] == '/') return i - 1;
            }
            return -1;
        }

        public static bool TryParseBool(IReadOnlyDictionary<string, string> map, string key, bool defaultValue, out bool value, out string unrecognizedRaw)
        {
            unrecognizedRaw = null;
            if (map == null || string.IsNullOrEmpty(key) || !map.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            {
                value = defaultValue;
                return true;
            }

            string word = TextNormalizer.ToHalfWidth(raw).Trim();
            value = TrueWords.Contains(word);
            if (value || FalseWords.Contains(word)) return true;

            unrecognizedRaw = raw;
            value = defaultValue;
            return false;
        }

        public static bool TryParseInt(IReadOnlyDictionary<string, string> map, string key, int defaultValue, out int value, out string unrecognizedRaw)
        {
            unrecognizedRaw = null;
            if (map == null || string.IsNullOrEmpty(key) || !map.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            {
                value = defaultValue;
                return true;
            }

            if (int.TryParse(TextNormalizer.ToHalfWidth(raw).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                value = parsed;
                return true;
            }

            unrecognizedRaw = raw;
            value = defaultValue;
            return false;
        }

        public static bool TryParseFloat(IReadOnlyDictionary<string, string> map, string key, float defaultValue, out float value, out string unrecognizedRaw)
        {
            unrecognizedRaw = null;
            if (map == null || string.IsNullOrEmpty(key) || !map.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            {
                value = defaultValue;
                return true;
            }

            if (float.TryParse(TextNormalizer.ToNumberText(raw), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) && float.IsFinite(parsed))
            {
                value = parsed;
                return true;
            }

            unrecognizedRaw = raw;
            value = defaultValue;
            return false;
        }

        /// <summary>색 이름, #RRGGBB(AA), "R,G,B(,A)"(0~1 또는 0~255) 중 하나.</summary>
        public static bool TryParseRgba(string raw, out (float R, float G, float B, float A) rgba)
        {
            rgba = default;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            string text = TextNormalizer.ToHalfWidth(raw).Trim().ToLowerInvariant();
            return NamedColors.TryGetValue(text, out rgba) || TryParseHexColor(text.TrimStart('#'), out rgba) || TryParseColorParts(text.Split(','), out rgba);
        }

        private static bool TryParseHexColor(string hex, out (float R, float G, float B, float A) rgba)
        {
            rgba = default;
            if (hex.Length is not (6 or 8) || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint packed)) return false;
            if (hex.Length == 6) packed = (packed << 8) | 0xFF;
            rgba = ((packed >> 24) / 255f, ((packed >> 16) & 0xFF) / 255f, ((packed >> 8) & 0xFF) / 255f, (packed & 0xFF) / 255f);
            return true;
        }

        private static bool TryParseColorParts(string[] parts, out (float R, float G, float B, float A) rgba)
        {
            rgba = default;
            if (parts.Length is not (3 or 4)) return false;

            var values = new float[] { 0, 0, 0, 1 };
            bool isByteScale = false;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) || !float.IsFinite(values[i])) return false;
                isByteScale |= values[i] > 1f;
            }
            if (isByteScale)
            {
                for (int i = 0; i < 3; i++) values[i] /= 255f;
                if (values[3] > 1f) values[3] /= 255f; // "255,64,128,0.9"처럼 불투명도만 0~1로 적기도 한다
            }
            rgba = (Math.Clamp(values[0], 0f, 1f), Math.Clamp(values[1], 0f, 1f), Math.Clamp(values[2], 0f, 1f), Math.Clamp(values[3], 0f, 1f));
            return true;
        }

        public static string[] BuildMigratedLines(string template, IReadOnlyDictionary<string, string> oldValues, out int kept)
        {
            kept = 0;
            if (string.IsNullOrEmpty(template)) return Array.Empty<string>();

            var lookup = oldValues != null
                ? new Dictionary<string, string>(oldValues, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            string[] lines = template.Split(LineSeparators, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
                    continue;

                int eq = trimmed.IndexOf('=');
                if (eq <= 0) continue;

                string key = trimmed.Substring(0, eq).Trim();
                if (key.Equals("ConfigVersion", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (lookup.TryGetValue(key, out string existingValue))
                {
                    lines[i] = $"{key}={existingValue}";
                    kept++;
                }
            }

            return lines;
        }

        public static string[] ResetChallengeLines(string[] lines, IReadOnlyList<string> keys, out bool changed)
        {
            changed = false;
            if (lines == null || lines.Length == 0) return Array.Empty<string>();
            var copy = (string[])lines.Clone();
            if (keys == null || keys.Count == 0) return copy;

            for (int i = 0; i < copy.Length; i++)
            {
                if (copy[i] == null) continue;
                string trimmed = copy[i].Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
                    continue;

                int eq = trimmed.IndexOfAny(KeyValueSeparators);
                if (eq <= 0) continue;

                string k = trimmed.Substring(0, eq).Trim();
                for (int ki = 0; ki < keys.Count; ki++)
                {
                    string key = keys[ki];
                    if (!string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) continue;
                    string raw = trimmed.Substring(eq + 1).Trim();
                    int c = InlineCommentStart(raw);
                    string v = c < 0 ? raw : raw.Substring(0, c).TrimEnd();
                    if (!IsDisabledChallengeValue(v))
                    {
                        copy[i] = key + "=0" + (c < 0 ? "" : raw.Substring(c));
                        changed = true;
                    }
                    break;
                }
            }

            return copy;
        }

        private static bool IsDisabledChallengeValue(string v)
            => v.Length == 0 || FalseWords.Contains(TextNormalizer.ToHalfWidth(v).Trim()) ||
               (double.TryParse(TextNormalizer.ToNumberText(v), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && number == 0.0);
    }
}
