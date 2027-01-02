using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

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
        private static readonly string[] LevelNames = { "cosmic", "stellar", "void", "normal", "hard", "chaos", "quasar", "comet", "nova", "supernova" };
        private static readonly string[] LineSeparators = { "\r\n", "\n", "\r" };
        private static readonly char[] EqualSigns = { '=', '＝' };
        private static readonly char[] Colons = { ':', '：' };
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

            return ParseText(SongTextReader.ReadAllText(path));
        }

        public static TrackInfo ParseText(string content)
        {
            var info = new TrackInfo();
            if (string.IsNullOrWhiteSpace(content))
                return info;

            var namedLevels = new List<int>();
            foreach (string rawLine in content.Split(LineSeparators, StringSplitOptions.None))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#' || line.StartsWith("//", StringComparison.Ordinal))
                    continue;

                int equals = line.IndexOfAny(EqualSigns);
                int colon = line.IndexOfAny(Colons);
                if (equals > 0 && (colon < 0 || equals < colon))
                    AddNamedLevel(namedLevels, line.Substring(0, equals), line.Substring(equals + 1));
                else if (colon > 0)
                    ReadField(info, line.Substring(0, colon).Trim(), NormalizeSpaces(line.Substring(colon + 1)));
            }

            if (namedLevels.Count > 0 && AllZero(info.Levels))
                info.Levels = namedLevels.ToArray();

            return info;
        }

        /// <summary>STARGAZER info.txt의 "cosmic = 8" 같은 난이도별 줄.</summary>
        private static void AddNamedLevel(List<int> levels, string name, string value)
        {
            if (EqualsAny(name.Trim(), LevelNames) &&
                int.TryParse(ConvertFullWidthDigits(value.Trim()), NumberStyles.Integer, CultureInfo.InvariantCulture, out int level) && level > 0)
                levels.Add(level);
        }

        private static void ReadField(TrackInfo info, string key, string value)
        {
            if (value.Length == 0) return;

            if (ContainsAny(key, LevelKeys))
            {
                if (info.Levels.Length == 0) info.Levels = ParseLevels(value);
            }
            else if (ContainsAny(key, SubtitleKeys) || ContainsAny(key, ChartAuthorKeys))
            {
                // 부제와 채보 제작자는 게임에 보여 줄 칸이 없다
            }
            else if (info.Title.Length == 0 && (ContainsAny(key, TitleKeys) || EqualsAny(key, TitleExactKeys)))
            {
                info.Title = value;
            }
            else if (info.Artist.Length == 0 && ContainsAny(key, ArtistKeys) &&
                     (ContainsAny(key, ComposerKeys) || !ContainsAny(key, OtherCreditKeys)))
            {
                info.Artist = value;
            }
        }

        private static bool AllZero(int[] arr)
        {
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] > 0) return false;
            return true;
        }

        /// <summary>구분 기호로 나눈 칸마다 첫 숫자 덩어리를 읽는다("Lv.12+" → 12). 숫자가 없는 칸은 0이라 자리를 지킨다.</summary>
        private static int[] ParseLevels(string value)
        {
            string[] parts = ConvertFullWidthDigits(value).Split(LevelSeparators, StringSplitOptions.None);
            var levels = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                levels[i] = FirstNumber(parts[i]);
            return levels;
        }

        private static int FirstNumber(string text)
        {
            int start = 0;
            while (start < text.Length && !char.IsDigit(text[start])) start++;
            int end = start;
            while (end < text.Length && char.IsDigit(text[end])) end++;
            return int.TryParse(text.AsSpan(start, end - start), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
        }

        private static string ConvertFullWidthDigits(string s)
        {
            char[] buf = null;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] >= '０' && s[i] <= '９')
                {
                    buf ??= s.ToCharArray();
                    buf[i] = (char)('0' + (s[i] - '０'));
                }
            }
            return buf == null ? s : new string(buf);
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
