using System;
using System.Collections.Generic;
using System.IO;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// Scans {GameDir}\hwa\ for custom song folders, matching the shared hwa\ layout across
    /// Sixtar Gate STARTRAIL / PLATiNA LAB / STARGAZER custom chart mods.
    /// </summary>
    public static class HwaScanner
    {
        private const int MaxCharts = 4;

        public static List<HwaSongEntry> Scan(string hwaRoot, Action<string> log = null)
        {
            var result = new List<HwaSongEntry>();
            if (string.IsNullOrWhiteSpace(hwaRoot)) return result;
            Directory.CreateDirectory(hwaRoot);

            string[] dirs = Directory.GetDirectories(hwaRoot);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);

            long nextId = -1;
            foreach (string dir in dirs)
            {
                try
                {
                    var entry = ScanSongFolder(dir, nextId, log);
                    if (entry == null) continue;
                    result.Add(entry);
                    nextId--;
                }
                catch (Exception ex)
                {
                    log?.Invoke($"[HwaScanner] Failed to scan '{dir}': {ex.Message}");
                }
            }

            return result;
        }

        /// <returns>채보가 하나도 없는 폴더면 null.</returns>
        public static HwaSongEntry ScanSongFolder(string dir, long trackId, Action<string> log = null)
        {
            var folder = SongFolder.Open(dir);
            if (folder.Charts.Count == 0) return null;

            string folderName = Path.GetFileName(dir);
            var info = TrackInfoParser.ParseFile(folder.Info);
            var charts = ReadCharts(folder, info, message => log?.Invoke($"[HwaScanner] '{folderName}' {message}"));
            if (charts.Count == 0) return null;

            string audio = FindAudio(folder, dir, charts);
            foreach (var slot in charts) AlignToMusic(slot.Data, audio);
            var (minBpm, maxBpm) = TempoRange(charts);

            return new HwaSongEntry
            {
                TrackId = trackId,
                FolderName = folderName,
                FolderPath = dir,
                Fingerprint = folder.Fingerprint,
                Title = FirstNonEmpty(info.Title, charts, c => c.Title, folderName),
                Artist = FirstNonEmpty(info.Artist, charts, c => c.Artist, "Custom"),
                MinBpm = minBpm,
                MaxBpm = maxBpm,
                AudioPath = audio,
                PreviewAudioPath = folder.Preview.Length > 0 ? folder.Preview : audio,
                JacketPath = folder.Jacket,
                VideoPath = folder.Video,
                Charts = charts
            };
        }

        private static List<HwaChartSlot> ReadCharts(SongFolder folder, TrackInfoParser.TrackInfo info, Action<string> log)
        {
            if (folder.Charts.Count > MaxCharts)
                log($"채보 {folder.Charts.Count}개 중 이름순 앞 {MaxCharts}개만 씁니다");

            var slots = new List<HwaChartSlot>(MaxCharts);
            for (int i = 0; i < folder.Charts.Count && i < MaxCharts; i++)
            {
                string path = folder.Charts[i];
                CustomChartData data;
                try { data = ChartParsers.ParseFile(path); }
                catch (Exception ex)
                {
                    // 채보 하나가 깨졌다고 나머지 난이도까지 버리지 않는다
                    log($"{Path.GetFileName(path)} 읽기 실패: {ex.Message}");
                    continue;
                }
                if (data == null) continue;
                foreach (string notice in data.Notices) log($"{Path.GetFileName(path)}: {notice}");

                int level = i < info.Levels.Length && info.Levels[i] > 0 ? info.Levels[i] : data.Level;
                slots.Add(new HwaChartSlot
                {
                    FilePath = path,
                    Format = Path.GetExtension(path).TrimStart('.').ToUpperInvariant(),
                    Mode = (byte)i,
                    Difficulty = (byte)Math.Clamp(level, 1, 99),
                    LaneType = data.Lanes == 4 ? "4K" : "5K",
                    Data = data
                });
            }
            return slots;
        }

        /// <summary>폴더에서 고른 음원. 없으면(이름이 키음처럼 보이는 경우) 채보가 적어 둔 파일.</summary>
        private static string FindAudio(SongFolder folder, string dir, List<HwaChartSlot> charts)
        {
            if (folder.Audio.Length > 0) return folder.Audio;
            foreach (var slot in charts)
            {
                if (string.IsNullOrEmpty(slot.Data.Audio)) continue;
                try
                {
                    string candidate = Path.Combine(dir, slot.Data.Audio);
                    if (File.Exists(candidate)) return candidate;
                }
                catch (ArgumentException) { }
            }
            return "";
        }

        /// <summary>곡 음원은 늘 0초부터 재생되므로, 채보가 음원을 더 뒤에 놓았으면 그만큼 노트를 당긴다.</summary>
        private static void AlignToMusic(CustomChartData data, string audioPath)
        {
            if (audioPath.Length > 0 && data.MusicStartsMs.TryGetValue(Path.GetFileNameWithoutExtension(audioPath), out int startMs))
                data.OffsetMs -= startMs;
        }

        private static (int Min, int Max) TempoRange(List<HwaChartSlot> charts)
        {
            double min = double.MaxValue, max = 0;
            void Include(double bpm)
            {
                if (!(bpm > 0) || !double.IsFinite(bpm)) return;
                min = Math.Min(min, bpm);
                max = Math.Max(max, bpm);
            }

            foreach (var slot in charts)
            {
                // 0초의 변속은 기준 BPM을 대신하므로, 들리지 않는 기준 BPM이 범위에 끼지 않게 마지막 것만 본다
                var tempos = slot.Data.BpmChanges;
                if (tempos.Count == 0 || tempos[0].TimeMs > 0) Include(slot.Data.Bpm);
                for (int i = 0; i < tempos.Count; i++)
                    if (i + 1 == tempos.Count || tempos[i + 1].TimeMs > tempos[i].TimeMs) Include(tempos[i].Bpm);
            }
            if (min == double.MaxValue || max <= 0) return (120, 120);
            return (ToWholeBpm(min), ToWholeBpm(max));
        }

        private static int ToWholeBpm(double bpm) => (int)Math.Round(Math.Clamp(bpm, 1.0, 9999.0));

        private static string FirstNonEmpty(string fromInfo, List<HwaChartSlot> charts, Func<CustomChartData, string> fromChart, string fallback)
        {
            if (!string.IsNullOrEmpty(fromInfo)) return fromInfo;
            foreach (var slot in charts)
            {
                string value = fromChart(slot.Data);
                if (!string.IsNullOrEmpty(value)) return value;
            }
            return fallback;
        }
    }
}
