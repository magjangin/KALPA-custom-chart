using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// Scans {GameDir}\hwa\ for custom song folders, matching the shared hwa\ layout across
    /// Sixtar Gate STARTRAIL / PLATiNA LAB / STARGAZER custom chart mods.
    /// </summary>
    public static class HwaScanner
    {
        private static readonly string[] ChartExts = { ".bms", ".bme", ".bml", ".json" };
        private static readonly string[] AudioExts = { ".ogg", ".mp3", ".wav", ".flac" };
        private static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg" };
        private static readonly string[] VideoExts = { ".mp4", ".webm", ".mov", ".m4v" };

        public static List<HwaSongEntry> Scan(string hwaRoot, Action<string> log = null)
        {
            var result = new List<HwaSongEntry>();
            Directory.CreateDirectory(hwaRoot);

            string[] dirs = Directory.GetDirectories(hwaRoot);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);

            long nextId = -1;
            foreach (string dir in dirs)
            {
                try
                {
                    var entry = ScanSongFolder(dir, nextId);
                    if (entry != null && entry.Charts.Count > 0)
                    {
                        result.Add(entry);
                        nextId--;
                    }
                }
                catch (Exception ex)
                {
                    log?.Invoke($"[HwaScanner] Failed to scan '{dir}': {ex.Message}");
                }
            }

            return result;
        }

        public static HwaSongEntry ScanSongFolder(string dir, long trackId)
        {
            string folderName = Path.GetFileName(dir);
            string[] files = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var chartFiles = new List<string>();
            string infoFile = "";
            string audioFile = "";
            long bestAudioSize = -1;
            string previewFile = "";
            string jacketFile = "";
            string videoFile = "";
            int bestVideoPriority = 0;
            long bestVideoSize = -1;
            var fp = new StringBuilder();

            foreach (string f in files)
            {
                var fi = new FileInfo(f);
                fp.Append(fi.Name).Append(':').Append(fi.Length).Append(':').Append(fi.LastWriteTimeUtc.Ticks).Append('|');

                string ext = Path.GetExtension(f).ToLowerInvariant();
                string nameLower = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();

                if (Array.IndexOf(ChartExts, ext) >= 0)
                {
                    chartFiles.Add(f);
                }
                else if (ext == ".txt")
                {
                    if (nameLower == "info" || nameLower == "trackinfo")
                        infoFile = f;
                    else if (string.IsNullOrEmpty(infoFile))
                        infoFile = f;
                }
                else if (Array.IndexOf(AudioExts, ext) >= 0)
                {
                    if (nameLower.Contains("preview"))
                    {
                        if (string.IsNullOrEmpty(previewFile)) previewFile = f;
                    }
                    else if (nameLower == "music" || nameLower == "bgm" || nameLower == "audio" || nameLower == "song")
                    {
                        audioFile = f;
                        bestAudioSize = long.MaxValue;
                    }
                    else if (!nameLower.StartsWith("hold") && nameLower != "normal" && !nameLower.Contains("hit") && fi.Length > bestAudioSize)
                    {
                        audioFile = f;
                        bestAudioSize = fi.Length;
                    }
                }
                else if (Array.IndexOf(ImageExts, ext) >= 0)
                {
                    if (nameLower == "cover" || nameLower == "jacket" || nameLower == "thumbnail")
                        jacketFile = f;
                    else if (string.IsNullOrEmpty(jacketFile))
                        jacketFile = f;
                }
                else if (Array.IndexOf(VideoExts, ext) >= 0)
                {
                    int priority = GetVideoPriority(nameLower);
                    if (priority > bestVideoPriority || (priority == bestVideoPriority && fi.Length > bestVideoSize))
                    {
                        videoFile = f;
                        bestVideoPriority = priority;
                        bestVideoSize = fi.Length;
                    }
                }
            }

            if (chartFiles.Count == 0)
                return null;

            var info = TrackInfoParser.ParseFile(infoFile);
            var charts = new List<HwaChartSlot>();
            double minBpm = double.MaxValue;
            double maxBpm = 0;
            string bmsTitle = "";
            string bmsArtist = "";

            for (int i = 0; i < chartFiles.Count && i < 4; i++)
            {
                string cf = chartFiles[i];
                var data = ChartParsers.ParseFile(cf);
                if (data == null) continue;

                if (string.IsNullOrEmpty(bmsTitle) && !string.IsNullOrEmpty(data.Title)) bmsTitle = data.Title;
                if (string.IsNullOrEmpty(bmsArtist) && !string.IsNullOrEmpty(data.Artist)) bmsArtist = data.Artist;

                if (data.Bpm > 0)
                {
                    if (data.Bpm < minBpm) minBpm = data.Bpm;
                    if (data.Bpm > maxBpm) maxBpm = data.Bpm;
                }

                if (string.IsNullOrEmpty(audioFile) && !string.IsNullOrEmpty(data.Audio))
                {
                    string candidate = Path.Combine(dir, data.Audio);
                    if (File.Exists(candidate)) audioFile = candidate;
                }

                int level = (i < info.Levels.Length && info.Levels[i] > 0) ? info.Levels[i] : data.Level;
                if (level <= 0) level = 10;

                string laneType = data.Lanes == 4 ? "4K" : "5K";
                charts.Add(new HwaChartSlot
                {
                    FilePath = cf,
                    Format = Path.GetExtension(cf).TrimStart('.').ToUpperInvariant(),
                    Mode = (byte)Math.Min(i, 3),
                    Difficulty = (byte)Math.Clamp(level, 1, 99),
                    LaneType = laneType,
                    Data = data
                });
            }

            if (charts.Count == 0)
                return null;

            if (minBpm == double.MaxValue) minBpm = 120;
            if (maxBpm <= 0) maxBpm = minBpm;

            return new HwaSongEntry
            {
                TrackId = trackId,
                FolderName = folderName,
                FolderPath = dir,
                Fingerprint = fp.ToString(),
                Title = !string.IsNullOrEmpty(info.Title) ? info.Title : (!string.IsNullOrEmpty(bmsTitle) ? bmsTitle : folderName),
                Artist = !string.IsNullOrEmpty(info.Artist) ? info.Artist : (!string.IsNullOrEmpty(bmsArtist) ? bmsArtist : "Custom"),
                MinBpm = (int)Math.Round(minBpm),
                MaxBpm = (int)Math.Round(maxBpm),
                AudioPath = audioFile,
                PreviewAudioPath = !string.IsNullOrEmpty(previewFile) ? previewFile : audioFile,
                JacketPath = jacketFile,
                VideoPath = videoFile,
                Charts = charts
            };
        }

        private static int GetVideoPriority(string nameLower)
        {
            if (nameLower == "cinema" || nameLower == "bga" || nameLower == "video" || nameLower == "mv" || nameLower == "pv" || nameLower == "bg" || nameLower == "movie")
                return 3;
            if (nameLower.Contains("cinema") || nameLower.Contains("bga") || nameLower.Contains("video") || nameLower.Contains("mv"))
                return 2;
            return 1;
        }
    }
}
