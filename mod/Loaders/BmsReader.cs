using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// BMS 줄 → 헤더 표와 위치순 오브젝트. 시간 계산과 노트 배치는 <see cref="BmsTimeline"/>이 한다.
    /// 오브젝트 번호 폭은 #WAV 키 길이로 정한다(보통 2자리, hwa2/sxtg2 형식은 3자리).
    /// </summary>
    internal sealed class BmsReader
    {
        internal readonly record struct BmsObject(int Measure, double Fraction, string Channel, string Value);

        private static readonly string[] LineSeparators = { "\r\n", "\n", "\r" };
        /// <summary>이름과 값 사이의 빈칸. 일본어·한국어 입력 상태에서 들어가는 전각 공백과, 웹에서 복사할 때 딸려 오는 줄바꿈 없는 공백도 빈칸이다.</summary>
        private static readonly char[] Blanks = { ' ', '\t', '\u3000', '\u00A0' };
        private const double MaxStopValue = 192 * 10000; // 4/4 마디 1만 개. 잘못 적은 값 하나가 곡 전체를 밀어내지 않게 한다

        public string Title { get; private set; } = "";
        public string Artist { get; private set; } = "";
        public string Subtitle { get; private set; } = "";
        public string Audio { get; private set; } = "";
        public string Preview { get; private set; } = "";
        public int Level { get; private set; }
        public double Bpm { get; private set; }
        public string LongNoteEndId { get; private set; } = "";
        public int IdWidth { get; private set; } = 2;
        public int LastMeasure { get; private set; }

        public Dictionary<string, string> Wavs { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, double> Bpms { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, double> Stops { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int, double> MeasureScales { get; } = new();
        public HashSet<string> Channels { get; } = new(StringComparer.Ordinal);
        public List<BmsObject> Objects { get; } = new();

        /// <summary>갈래(#RANDOM/#IF)가 있을 때 로그에 남길 한 줄. 없으면 null.</summary>
        public string BranchNotice { get; private set; }

        private readonly List<(int Measure, string Channel, string Body)> _dataLines = new();

        public static BmsReader Read(string content)
        {
            var reader = new BmsReader();
            // 갈래를 풀지 않으면 모든 갈래의 노트가 겹친다. 늘 같은 하나만 남긴다.
            string active = BmsControlFlow.Apply(content ?? "", out var branches);
            reader.BranchNotice = branches.Describe();

            foreach (string rawLine in active.Split(LineSeparators, StringSplitOptions.None))
            {
                string line = rawLine.Trim();
                if (line.Length < 2 || line[0] != '#') continue;
                if (!reader.TryReadDataLine(line)) reader.ReadHeader(line);
            }
            reader.BuildObjects();
            return reader;
        }

        private bool TryReadDataLine(string line)
        {
            if (line.Length < 7 || line[6] != ':' ||
                !int.TryParse(line.AsSpan(1, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int measure))
                return false;

            string channel = line.Substring(4, 2).ToUpperInvariant();
            string body = RemoveBlanks(line.Substring(7));
            if (channel == "02")
            {
                if (TryPositive(body, out double scale)) MeasureScales[measure] = scale;
                return true;
            }

            Channels.Add(channel);
            _dataLines.Add((measure, channel, body));
            LastMeasure = Math.Max(LastMeasure, measure);
            return true;
        }

        private void ReadHeader(string line)
        {
            int blank = line.IndexOfAny(Blanks);
            if (blank < 0) return;

            string key = line.Substring(1, blank - 1).ToUpperInvariant();
            string value = line.Substring(blank + 1).Trim();
            switch (key)
            {
                case "TITLE": Title = value; return;
                case "ARTIST": Artist = value; return;
                case "SUBTITLE": if (Subtitle.Length == 0) Subtitle = value; return;
                case "AUDIO": Audio = value; return;
                case "PREVIEW": Preview = value; return;
                case "LNOBJ": LongNoteEndId = value.ToUpperInvariant(); return;
                case "PLAYLEVEL":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int level) && level > 0) Level = level;
                    return;
                case "BPM":
                    if (TryPositive(value, out double bpm)) Bpm = bpm;
                    return;
            }

            if (TryGetId(key, "WAV", out string wavId))
            {
                Wavs[wavId] = value.Trim('"');
                IdWidth = Math.Max(IdWidth, wavId.Length);
            }
            else if (TryGetId(key, "BPM", out string bpmId) && TryPositive(value, out double changed)) Bpms[bpmId] = changed;
            else if (TryGetId(key, "STOP", out string stopId) && TryPositive(value, out double stop) && stop <= MaxStopValue) Stops[stopId] = stop;
        }

        private void BuildObjects()
        {
            bool longBpmIds = HasLongId(Bpms), longStopIds = HasLongId(Stops);
            foreach (var (measure, channel, body) in _dataLines)
            {
                int width = channel switch
                {
                    "03" => 2, // 16진 BPM
                    "08" => TableIdWidth(body, longBpmIds, Bpms),
                    "09" => TableIdWidth(body, longStopIds, Stops),
                    _ => IdWidth,
                };
                int count = body.Length / width;
                for (int k = 0; k < count; k++)
                {
                    var slot = body.AsSpan(k * width, width);
                    if (!IsEmptySlot(slot))
                        Objects.Add(new BmsObject(measure, (double)k / count, channel, slot.ToString().ToUpperInvariant()));
                }
            }
        }

        /// <summary>
        /// #BPMxx·#STOPxx를 가리키는 줄의 폭. 3자리 번호가 정의돼 있어도 2자리로 적은 줄이 섞일 수 있어,
        /// 어느 쪽으로도 나뉘는 길이면 표에 있는 번호가 더 많이 나오는 쪽을 쓴다.
        /// </summary>
        private static int TableIdWidth(string body, bool hasLongIds, Dictionary<string, double> table)
        {
            if (!hasLongIds || body.Length == 0 || body.Length % 3 != 0) return 2;
            if (body.Length % 2 != 0) return 3;
            return CountKnown(body, 3, table) > CountKnown(body, 2, table) ? 3 : 2;
        }

        private static int CountKnown(string body, int width, Dictionary<string, double> table)
        {
            int known = 0;
            for (int i = 0; i + width <= body.Length; i += width)
                if (table.ContainsKey(body.Substring(i, width))) known++;
            return known;
        }

        private static bool HasLongId(Dictionary<string, double> table)
        {
            foreach (string id in table.Keys)
                if (id.Length == 3) return true;
            return false;
        }

        /// <summary>"WAV01"·"WAV001"처럼 이름 뒤에 2~3자리 번호가 붙은 헤더인지(#WAVCMD 같은 명령은 아니다).</summary>
        private static bool TryGetId(string key, string name, out string id)
        {
            id = "";
            if (!key.StartsWith(name, StringComparison.Ordinal)) return false;
            string rest = key.Substring(name.Length);
            if (rest.Length is not (2 or 3) || rest is "CMD" or "VOL" or "PAN" or "MIN" or "MAX") return false;
            foreach (char c in rest)
                if (c is not ((>= '0' and <= '9') or (>= 'A' and <= 'Z'))) return false;
            id = rest;
            return true;
        }

        private static bool IsEmptySlot(ReadOnlySpan<char> slot)
        {
            foreach (char c in slot)
                if (c != '0') return false;
            return true;
        }

        private static bool TryPositive(string text, out double value)
            => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && value > 0;

        private static string RemoveBlanks(string text)
            => text.IndexOfAny(Blanks) < 0 ? text : string.Concat(text.Split(Blanks));
    }
}
