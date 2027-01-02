using System;
using System.Collections.Generic;

namespace KalpaCustomChartMod.Loaders
{
    public class CustomChartData
    {
        public string Title { get; set; } = "";
        public string Artist { get; set; } = "";
        public string Charter { get; set; } = "";
        public string Audio { get; set; } = "";
        public double Bpm { get; set; } = 120.0;
        public int OffsetMs { get; set; } = 0;
        public int Lanes { get; set; } = 5;
        public int Level { get; set; } = 10;
        public List<CustomBpmChange> BpmChanges { get; set; } = new();
        public List<CustomSpeedChange> SpeedChanges { get; set; } = new();
        public List<CustomNote> Notes { get; set; } = new();

        /// <summary>BMS의 마디 시작 시각(마지막 마디의 끝까지). JSON 채보는 null.</summary>
        internal List<int> BarTimesMs { get; set; }
        /// <summary>BGM 채널에 놓인 음원 이름(확장자 뺌) → 처음 나오는 시각. 곡 음원이 0초에 시작하지 않는 채보를 맞추는 데 쓴다.</summary>
        internal Dictionary<string, int> MusicStartsMs { get; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>읽으면서 알릴 것(갈래, 짝 안 맞는 롱노트 등).</summary>
        internal List<string> Notices { get; } = new();
    }

    public class CustomBpmChange
    {
        public int TimeMs { get; set; }
        public double Bpm { get; set; }
        public int Beat { get; set; } = 4;
    }

    public class CustomSpeedChange
    {
        public int TimeMs { get; set; }
        public double Speed { get; set; } = 1.0;
    }

    public class CustomNote
    {
        public int TimeMs { get; set; }
        public int Lane { get; set; }
        public int DurationMs { get; set; } = 0;
    }

    public class HwaChartSlot
    {
        public string FilePath { get; set; } = "";
        public string Format { get; set; } = "";
        public byte Mode { get; set; } = 0; // 0=Normal, 1=Hard, 2=S.Hard, 3=Chaos
        public byte Difficulty { get; set; } = 10;
        public string LaneType { get; set; } = "5K";
        public CustomChartData Data { get; set; }
    }

    public class HwaSongEntry
    {
        public const long CustomPackId = -1;
        public const string CustomPrefix = "CUSTOM_";

        public long TrackId { get; set; }
        public string FolderName { get; set; } = "";
        public string FolderPath { get; set; } = "";
        public string Fingerprint { get; set; } = "";
        public string Title { get; set; } = "";
        public string Artist { get; set; } = "Unknown";
        public int MinBpm { get; set; } = 120;
        public int MaxBpm { get; set; } = 120;
        public string AudioPath { get; set; } = "";
        public string PreviewAudioPath { get; set; } = "";
        public string JacketPath { get; set; } = "";
        public string VideoPath { get; set; } = "";
        public bool HasVideo => !string.IsNullOrEmpty(VideoPath);
        public List<HwaChartSlot> Charts { get; set; } = new();

        public string TrackItemKey => $"{CustomPrefix}TRACK_{FolderName}";
        public string CoverKey => $"{CustomPrefix}COVER_{FolderName}";
        public string AudioKey => $"{CustomPrefix}AUDIO_{FolderName}";
        public string PreviewKey => $"{CustomPrefix}PREVIEW_{FolderName}";

        public static bool IsCustomTrackId(long trackId) => trackId < 0;
        public static bool IsCustomMapId(long mapId) => mapId < 0;
        public static bool IsCustomKey(string key) => !string.IsNullOrEmpty(key) && key.StartsWith(CustomPrefix, StringComparison.Ordinal);
    }
}
