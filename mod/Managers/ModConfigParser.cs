using System;
using System.Collections.Generic;
using System.Globalization;

namespace KalpaCustomChartMod.Managers
{
    /// <summary>
    /// Pure parsing, color conversion, migration, and launch-reset helpers for SaveCustomKey\config.txt.
    /// Shared standard across Sixtar Gate: STARTRAIL / PIU RISE / DEFLATE / KALPA custom chart mods.
    /// </summary>
    public static class ModConfigParser
    {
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

                int eq = line.IndexOf('=');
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

            switch (raw.Trim().ToLowerInvariant())
            {
                case "1":
                case "true":
                case "t":
                case "on":
                case "yes":
                case "y":
                case "enable":
                case "enabled":
                case "켜짐":
                case "켜기":
                case "사용":
                case "활성화":
                case "참":
                case "트루":
                    value = true;
                    return true;

                case "0":
                case "false":
                case "f":
                case "off":
                case "no":
                case "n":
                case "disable":
                case "disabled":
                case "꺼짐":
                case "끄기":
                case "미사용":
                case "비활성화":
                case "거짓":
                case "폴스":
                    value = false;
                    return true;
            }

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

            if (int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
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

            if (float.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) && float.IsFinite(parsed))
            {
                value = parsed;
                return true;
            }

            unrecognizedRaw = raw;
            value = defaultValue;
            return false;
        }

        public const float MinDecibels = -60f;
        public const float MaxDecibels = 6f;

        /// <summary>Reads a dB value such as "-1", "-1.5dB" or "-3 db".</summary>
        public static bool TryParseDecibels(IReadOnlyDictionary<string, string> map, string key, float defaultValue, out float value, out string unrecognizedRaw)
        {
            if (map != null && !string.IsNullOrEmpty(key) && map.TryGetValue(key, out var raw) && raw != null)
            {
                string trimmed = raw.Trim();
                if (trimmed.EndsWith("dB", StringComparison.OrdinalIgnoreCase))
                {
                    var bare = new Dictionary<string, string> { [key] = trimmed.Substring(0, trimmed.Length - 2) };
                    if (!string.IsNullOrWhiteSpace(bare[key]) && TryParseFloat(bare, key, defaultValue, out value, out unrecognizedRaw))
                        return true;

                    value = defaultValue;
                    unrecognizedRaw = raw;
                    return false;
                }
            }

            return TryParseFloat(map, key, defaultValue, out value, out unrecognizedRaw);
        }

        /// <summary>Volume multiplier for a dB value: 0 dB = 1, -6 dB is about half. The lowest setting is silence.</summary>
        public static float DecibelsToGain(float decibels)
        {
            if (decibels == 0f) return 1f;
            if (decibels <= MinDecibels) return 0f;
            return (float)Math.Pow(10.0, Math.Min(decibels, MaxDecibels) / 20.0);
        }

        public static bool TryParseRgba(string raw, out (float R, float G, float B, float A) rgba)
        {
            rgba = default;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            string v = raw.Trim().ToLowerInvariant();
            switch (v)
            {
                case "cyan": case "시안": case "청록": case "청록색": case "민트": case "민트색": rgba = (0.15f, 0.75f, 0.85f, 0.85f); return true;
                case "magenta": case "pink": case "마젠타": case "분홍": case "분홍색": case "핫핑크": rgba = (1f, 0.25f, 0.5f, 0.9f); return true;
                case "yellow": case "노랑": case "노란색": case "황색": rgba = (1f, 0.85f, 0.2f, 0.9f); return true;
                case "red": case "빨강": case "빨간색": case "적색": rgba = (0.95f, 0.25f, 0.25f, 0.9f); return true;
                case "blue": case "파랑": case "파란색": case "청색": rgba = (0.2f, 0.5f, 0.85f, 0.9f); return true;
                case "green": case "초록": case "초록색": case "녹색": rgba = (0.25f, 0.85f, 0.35f, 0.9f); return true;
                case "white": case "흰색": case "하양": case "백색": rgba = (0.95f, 0.95f, 0.95f, 0.9f); return true;
                case "black": case "검정": case "검은색": case "흑색": rgba = (0.08f, 0.08f, 0.08f, 0.85f); return true;
                case "orange": case "주황": case "주황색": rgba = (1f, 0.55f, 0.15f, 0.9f); return true;
                case "purple": case "violet": case "보라": case "보라색": case "자색": rgba = (0.65f, 0.35f, 0.85f, 0.9f); return true;
                case "sky": case "skyblue": case "하늘": case "하늘색": rgba = (0.4f, 0.75f, 1f, 0.9f); return true;
            }

            string hex = v.TrimStart('#');
            if ((hex.Length == 6 || hex.Length == 8) && uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint packed))
            {
                if (hex.Length == 6) packed = (packed << 8) | 0xFF;
                rgba = (((packed >> 24) & 0xFF) / 255f, ((packed >> 16) & 0xFF) / 255f, ((packed >> 8) & 0xFF) / 255f, (packed & 0xFF) / 255f);
                return true;
            }

            var parts = v.Split(',');
            if (parts.Length == 3 || parts.Length == 4)
            {
                Span<float> f = stackalloc float[4] { 0, 0, 0, 1 };
                bool ok = true;
                for (int i = 0; i < parts.Length; i++)
                    ok &= float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]) && float.IsFinite(f[i]);
                if (ok)
                {
                    if (f[0] > 1f || f[1] > 1f || f[2] > 1f || f[3] > 1f)
                    {
                        for (int i = 0; i < 3; i++) f[i] = Math.Clamp(f[i] / 255f, 0f, 1f);
                        if (f[3] > 1f) f[3] = Math.Clamp(f[3] / 255f, 0f, 1f);
                    }
                    rgba = (Math.Clamp(f[0], 0f, 1f), Math.Clamp(f[1], 0f, 1f), Math.Clamp(f[2], 0f, 1f), Math.Clamp(f[3], 0f, 1f));
                    return true;
                }
            }

            return false;
        }

        public static string[] BuildMigratedLines(string template, IReadOnlyDictionary<string, string> oldValues, out int kept)
        {
            kept = 0;
            if (string.IsNullOrEmpty(template)) return Array.Empty<string>();

            var lookup = oldValues != null
                ? new Dictionary<string, string>(oldValues, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            string[] lines = template.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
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

                int eq = trimmed.IndexOf('=');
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
        {
            if (v.Length == 0) return true;
            if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && d == 0.0) return true;
            return v.ToLowerInvariant() switch
            {
                "false" or "f" or "off" or "no" or "n" or "disable" or "disabled" or
                "꺼짐" or "끄기" or "미사용" or "비활성화" or "거짓" or "폴스" => true,
                _ => false,
            };
        }
    }
}
