using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// Reads {song}/info.txt (or trackinfo.txt / first .txt) using the shared hwa\ key: value format.
    /// Supports half-width ':' and full-width '：', Korean/English/Japanese/Chinese metadata keys.
    /// </summary>
    public static class TrackInfoParser
    {
        private static readonly string[] SubtitleKeys = { "sub", "副", "부제" };
        private static readonly string[] ChartAuthorKeys = { "谱", "譜", "chart", "채보" };
        private static readonly string[] OtherCreditKeys = { "作词", "作詞", "작사", "lyric", "編曲", "编曲", "편곡", "arrange", "bga", "illust", "イラスト", "jacket" };
        private static readonly string[] ComposerKeys = { "作曲", "composer", "작곡" };
        private static readonly string[] TitleKeys = { "곡 제목", "곡제목", "title", "曲名", "歌名", "标题", "標題", "タイトル" };
        private static readonly string[] TitleExactKeys = { "제목", "曲目" };
        private static readonly string[] ArtistKeys = { "아티스트", "artist", "composer", "작곡", "艺术家", "藝術家", "曲师", "曲師", "作曲", "作者", "アーティスト" };
        private static readonly string[] LevelKeys = { "난이도", "difficulty", "level", "难度", "難度", "等级", "等級", "難易度", "レベル" };
        private static readonly char[] LevelSeparators = { ',', '，', '、', '/', '／', ';', '；' };

        public class TrackInfo
        {
            public string Title { get; set; } = "";
            public string Artist { get; set; } = "";
            public int[] Levels { get; set; } = Array.Empty<int>();
        }

        public static TrackInfo ParseFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return new TrackInfo();

            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return ParseText(sr.ReadToEnd());
        }

        public static TrackInfo ParseText(string content)
        {
            var info = new TrackInfo();
            if (string.IsNullOrWhiteSpace(content))
                return info;

            var namedLevels = new List<int>();
            foreach (string rawLine in content.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith("//"))
                    continue;

                // Support STARGAZER info.txt lines like "cosmic = 8", "stellar = 8", "void = 8"
                int eq = line.IndexOf('=');
                int sep = FindFirstColon(line);
                if (eq > 0 && (sep < 0 || eq < sep))
                {
                    string lhs = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string rhs = ConvertFullWidthDigits(line.Substring(eq + 1).Trim());
                    if ((lhs == "cosmic" || lhs == "stellar" || lhs == "void" || lhs == "normal" || lhs == "hard" || lhs == "chaos" || lhs == "quasar" || lhs == "comet" || lhs == "nova" || lhs == "supernova") &&
                        int.TryParse(rhs, out int lv) && lv > 0)
                    {
                        namedLevels.Add(lv);
                    }
                    continue;
                }

                if (sep <= 0 || sep >= line.Length - 1)
                    continue;

                string key = line.Substring(0, sep).Trim().ToLowerInvariant();
                string val = NormalizeSpaces(line.Substring(sep + 1).Trim());
                if (string.IsNullOrEmpty(val))
                    continue;

                if (ContainsAny(key, LevelKeys))
                {
                    if (info.Levels.Length == 0)
                        info.Levels = ParseLevels(val);
                    continue;
                }

                if (ContainsAny(key, SubtitleKeys) || ContainsAny(key, ChartAuthorKeys))
                    continue;

                if (string.IsNullOrEmpty(info.Title) && (ContainsAny(key, TitleKeys) || EqualsAny(key, TitleExactKeys)))
                {
                    info.Title = val;
                    continue;
                }

                if (ContainsAny(key, OtherCreditKeys) && !ContainsAny(key, ComposerKeys))
                    continue;

                if (string.IsNullOrEmpty(info.Artist) && ContainsAny(key, ArtistKeys))
                {
                    info.Artist = val;
                }
            }

            if (namedLevels.Count > 0 && (info.Levels.Length == 0 || AllZero(info.Levels)))
                info.Levels = namedLevels.ToArray();

            return info;
        }

        private static bool AllZero(int[] arr)
        {
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] > 0) return false;
            return true;
        }

        private static int FindFirstColon(string s)
        {
            int a = s.IndexOf(':');
            int b = s.IndexOf('：');
            if (a < 0) return b;
            if (b < 0) return a;
            return Math.Min(a, b);
        }

        private static int[] ParseLevels(string val)
        {
            string normalized = ConvertFullWidthDigits(val);
            string[] parts = normalized.Split(LevelSeparators, StringSplitOptions.None);
            var list = new List<int>();
            foreach (string p in parts)
            {
                string trimmed = p.Trim();
                int num = 0;
                int start = -1;
                for (int i = 0; i < trimmed.Length; i++)
                {
                    if (char.IsDigit(trimmed[i]))
                    {
                        if (start < 0) start = i;
                    }
                    else if (start >= 0)
                    {
                        int.TryParse(trimmed.Substring(start, i - start), out num);
                        break;
                    }
                }
                if (start >= 0 && num == 0)
                {
                    int end = start;
                    while (end < trimmed.Length && char.IsDigit(trimmed[end])) end++;
                    int.TryParse(trimmed.Substring(start, end - start), out num);
                }
                list.Add(num);
            }
            return list.ToArray();
        }

        private static string ConvertFullWidthDigits(string s)
        {
            char[] buf = s.ToCharArray();
            for (int i = 0; i < buf.Length; i++)
            {
                if (buf[i] >= '０' && buf[i] <= '９')
                    buf[i] = (char)('0' + (buf[i] - '０'));
            }
            return new string(buf);
        }

        private static string NormalizeSpaces(string s) => s.Replace('\u3000', ' ').Trim();

        private static bool ContainsAny(string key, string[] patterns)
        {
            for (int i = 0; i < patterns.Length; i++)
                if (key.Contains(patterns[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static bool EqualsAny(string key, string[] patterns)
        {
            for (int i = 0; i < patterns.Length; i++)
                if (string.Equals(key, patterns[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
