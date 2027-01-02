using System;
using System.Collections.Generic;
using System.Linq;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Pure comparison of the game's sound settings with the values recommended in the README.
    /// </summary>
    public static class SoundSettingsCheck
    {
        public const int RecommendedVolume = 50;
        public const int RecommendedBuffer = 512;

        public sealed class Line
        {
            public string Name;
            public string Current;
            public string Recommended;
            public bool IsRecommended => Current == Recommended;
        }

        /// <summary>The game's settings as it stores them: volumes 0..1, buffer as the index of 64·128·256·512·1024·2048.</summary>
        public sealed class Values
        {
            public float Master, SystemBgm, SystemSfx, PlayBgm, PlaySfx;
            public bool BackgroundSound, PlaySfxOn;
            public int BufferIndex;
        }

        public static List<Line> Compare(Values v) => v == null ? new List<Line>() : new()
        {
            Volume("마스터 볼륨", v.Master),
            Volume("시스템 BGM 볼륨", v.SystemBgm),
            Volume("시스템 효과음 볼륨", v.SystemSfx),
            Volume("플레이 BGM 볼륨", v.PlayBgm),
            Toggle("백그라운드 사운드 재생", v.BackgroundSound),
            Toggle("플레이 효과음", v.PlaySfxOn),
            Volume("플레이 효과음 볼륨", v.PlaySfx),
            new Line { Name = "사운드 버퍼", Current = BufferText(v.BufferIndex), Recommended = RecommendedBuffer.ToString() },
        };

        /// <summary>Every current value on one line.</summary>
        public static string Describe(List<Line> lines)
            => lines == null || lines.Count == 0 ? "현재 설정: (없음)" : "현재 설정: " + string.Join(", ", lines.Select(l => $"{l.Name} {l.Current}"));

        /// <summary>What to change to match the recommendation, or null when everything already matches.</summary>
        public static string Request(List<Line> lines)
        {
            if (lines == null || lines.Count == 0) return null;
            var different = lines.Where(l => !l.IsRecommended).Select(l => $"{l.Name} {l.Current} → {l.Recommended}").ToList();
            return different.Count == 0 ? null : "추천 설정이 아닙니다. Settings → SOUND에서 바꿔 주세요: " + string.Join(", ", different);
        }

        /// <summary>Same number as the slider in Settings → SOUND.</summary>
        public static int Percent(float volume) => float.IsFinite(volume) ? (int)Math.Round(volume * 100f) : 0;

        private static Line Volume(string name, float volume) => new() { Name = name, Current = Percent(volume).ToString(), Recommended = RecommendedVolume.ToString() };
        private static Line Toggle(string name, bool on) => new() { Name = name, Current = on ? "ON" : "OFF", Recommended = "ON" };
        private static string BufferText(int index) => index is >= 0 and <= 5 ? (64 << index).ToString() : "?";
    }
}
