using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Shortens InputSystem display strings for KeyViewer tiles (pure C# for unit tests).
    /// </summary>
    public static class KeyLabel
    {
        public const int MaxLength = 4;

        private static readonly Dictionary<string, string> Named = new(StringComparer.Ordinal)
        {
            ["space"] = "SPC",
            ["leftshift"] = "LSFT", ["lshift"] = "LSFT",
            ["rightshift"] = "RSFT", ["rshift"] = "RSFT",
            ["leftctrl"] = "LCTL", ["leftcontrol"] = "LCTL", ["lctrl"] = "LCTL",
            ["rightctrl"] = "RCTL", ["rightcontrol"] = "RCTL", ["rctrl"] = "RCTL",
            ["leftalt"] = "LALT", ["lalt"] = "LALT",
            ["rightalt"] = "RALT", ["ralt"] = "RALT", ["altgr"] = "RALT",
            ["enter"] = "ENT", ["return"] = "ENT",
            ["backspace"] = "BS",
            ["tab"] = "TAB",
            ["escape"] = "ESC", ["esc"] = "ESC",
            ["capslock"] = "CAPS",
            ["uparrow"] = "↑", ["up"] = "↑",
            ["downarrow"] = "↓", ["down"] = "↓",
            ["leftarrow"] = "←", ["left"] = "←",
            ["rightarrow"] = "→", ["right"] = "→",
        };

        private static readonly string[] NumpadPrefixes = { "numpad", "num" };

        private static readonly Dictionary<string, string> NumpadRest = new(StringComparer.Ordinal)
        {
            ["enter"] = "ENT", ["divide"] = "/", ["multiply"] = "*", ["minus"] = "-", ["subtract"] = "-",
            ["plus"] = "+", ["add"] = "+", ["period"] = ".", ["decimal"] = ".", ["equals"] = "=",
        };

        public static string Shorten(string display)
        {
            if (string.IsNullOrWhiteSpace(display)) return "-";
            string s = FirstNonEmptyBinding(display);
            if (s.Length == 0) return "-";

            string key = Compact(s);
            if (Named.TryGetValue(key, out var named)) return named;

            foreach (var prefix in NumpadPrefixes)
            {
                if (key.Length > prefix.Length && key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    string rest = key.Substring(prefix.Length);
                    string tail = NumpadRest.TryGetValue(rest, out var r) ? r
                        : Named.TryGetValue(rest, out var n) ? n
                        : rest.ToUpperInvariant();
                    return Truncate("N" + tail);
                }
            }

            return Truncate(s.ToUpperInvariant());
        }

        private static string FirstNonEmptyBinding(string display)
        {
            int start = 0;
            while (start <= display.Length)
            {
                int bar = display.IndexOf(" | ", start, StringComparison.Ordinal);
                string part = (bar >= 0 ? display.Substring(start, bar - start) : display.Substring(start)).Trim();
                if (part.Length > 0) return part;
                if (bar < 0) break;
                start = bar + 3;
            }
            return "";
        }

        private static string Compact(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                if (!char.IsWhiteSpace(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        private static string Truncate(string s)
        {
            var e = StringInfo.GetTextElementEnumerator(s);
            int count = 0;
            int end = 0;
            while (e.MoveNext())
            {
                if (++count > MaxLength) return s.Substring(0, end);
                end = e.ElementIndex + e.GetTextElement().Length;
            }
            return s;
        }
    }
}
