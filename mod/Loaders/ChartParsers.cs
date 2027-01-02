using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>채보 파일(.bms/.bme/.bml/.json) → <see cref="CustomChartData"/>.</summary>
    public static class ChartParsers
    {
        public static CustomChartData ParseFile(string filePath)
            => Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".json" => ParseJsonText(SongTextReader.ReadAllText(filePath)),
                ".bms" or ".bme" or ".bml" => ParseBmsText(SongTextReader.ReadAllText(filePath)),
                _ => null,
            };

        public static CustomChartData ParseJsonText(string json)
        {
            var data = string.IsNullOrWhiteSpace(json)
                ? new CustomChartData()
                : JsonConvert.DeserializeObject<CustomChartData>(json) ?? new CustomChartData();
            if (!(data.Bpm > 0) || !double.IsFinite(data.Bpm)) data.Bpm = 120.0;
            if (data.Lanes <= 0) data.Lanes = 5;
            if (data.Level <= 0) data.Level = 10;
            // 손으로 쓴 JSON에는 빈 칸(null)이나 0 이하 BPM이 섞일 수 있다. 하나 때문에 곡 전체가 빠지지 않게 그 줄만 버린다.
            data.Notes = Without(data.Notes, n => n == null);
            data.BpmChanges = Without(data.BpmChanges, b => b == null || !(b.Bpm > 0) || !double.IsFinite(b.Bpm));
            data.SpeedChanges = Without(data.SpeedChanges, s => s == null || !double.IsFinite(s.Speed));
            return data;
        }

        public static CustomChartData ParseBmsText(string content) => BmsTimeline.Build(BmsReader.Read(content));

        private static List<T> Without<T>(List<T> items, Predicate<T> unusable)
        {
            if (items == null) return new List<T>();
            items.RemoveAll(unusable);
            return items;
        }
    }
}
