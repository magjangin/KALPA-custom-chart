using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>곡 폴더 하나에서 채보·음원·미리듣기·자켓·영상·정보 파일을 골라낸다(내용은 읽지 않는다).</summary>
    internal sealed class SongFolder
    {
        private static readonly string[] ChartExts = { ".bms", ".bme", ".bml", ".json" };
        private static readonly string[] AudioExts = { ".ogg", ".mp3", ".wav", ".flac" };
        private static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg" };
        private static readonly string[] VideoExts = { ".mp4", ".webm", ".mov", ".m4v" };

        public List<string> Charts { get; } = new();
        public string Info { get; private set; } = "";
        public string Audio { get; private set; } = "";
        public string Preview { get; private set; } = "";
        public string Jacket { get; private set; } = "";
        public string Video { get; private set; } = "";
        public string Fingerprint { get; private set; } = "";

        private long _audioSize = -1, _videoSize = -1;
        private int _videoPriority;

        public static SongFolder Open(string dir)
        {
            string[] files = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var folder = new SongFolder();
            var fingerprint = new StringBuilder();
            foreach (string path in files)
            {
                var file = new FileInfo(path);
                fingerprint.Append(file.Name).Append(':').Append(file.Length).Append(':').Append(file.LastWriteTimeUtc.Ticks).Append('|');
                // macOS가 USB·네트워크 폴더에 남기는 부속 파일(._chart.bms). 이름순 맨 앞이라 진짜 대신 골라진다.
                if (!file.Name.StartsWith("._", StringComparison.Ordinal)) folder.Take(file);
            }
            folder.Fingerprint = fingerprint.ToString();
            return folder;
        }

        private void Take(FileInfo file)
        {
            string ext = file.Extension.ToLowerInvariant();
            string name = TextNormalizer.Compose(Path.GetFileNameWithoutExtension(file.Name)).ToLowerInvariant();

            if (Array.IndexOf(ChartExts, ext) >= 0) Charts.Add(file.FullName);
            else if (ext == ".txt") TakeInfo(file, name);
            else if (Array.IndexOf(AudioExts, ext) >= 0) TakeAudio(file, name);
            else if (Array.IndexOf(ImageExts, ext) >= 0) TakeJacket(file, name);
            else if (Array.IndexOf(VideoExts, ext) >= 0) TakeVideo(file, name);
        }

        private void TakeInfo(FileInfo file, string name)
        {
            if (Info.Length == 0 || name is "info" or "trackinfo") Info = file.FullName;
        }

        private void TakeAudio(FileInfo file, string name)
        {
            if (name.Contains("preview"))
            {
                if (Preview.Length == 0) Preview = file.FullName;
            }
            else if (name is "music" or "bgm" or "audio" or "song")
            {
                Audio = file.FullName;
                _audioSize = long.MaxValue;
            }
            else if (!IsKeySound(name) && file.Length > _audioSize)
            {
                Audio = file.FullName;
                _audioSize = file.Length;
            }
        }

        private static bool IsKeySound(string name) => name.StartsWith("hold", StringComparison.Ordinal) || name == "normal" || name.Contains("hit");

        private void TakeJacket(FileInfo file, string name)
        {
            if (Jacket.Length == 0 || name is "cover" or "jacket" or "thumbnail") Jacket = file.FullName;
        }

        private void TakeVideo(FileInfo file, string name)
        {
            int priority = VideoPriority(name);
            if (priority < _videoPriority || (priority == _videoPriority && file.Length <= _videoSize)) return;
            Video = file.FullName;
            _videoPriority = priority;
            _videoSize = file.Length;
        }

        private static int VideoPriority(string name)
        {
            if (name is "cinema" or "bga" or "video" or "mv" or "pv" or "bg" or "movie") return 3;
            return name.Contains("cinema") || name.Contains("bga") || name.Contains("video") || name.Contains("mv") ? 2 : 1;
        }
    }
}
