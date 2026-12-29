using System;
using System.Collections.Generic;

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

        public static List<Line> Compare(Values v) => new()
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

        public static int CountDifferent(List<Line> lines)
        {
            int n = 0;
            for (int i = 0; i < lines.Count; i++)
                if (!lines[i].IsRecommended) n++;
            return n;
        }

        /// <summary>Same number as the slider in Settings → SOUND.</summary>
        public static int Percent(float volume) => float.IsFinite(volume) ? (int)Math.Round(volume * 100f) : 0;

        private static Line Volume(string name, float volume) => new() { Name = name, Current = Percent(volume).ToString(), Recommended = RecommendedVolume.ToString() };
        private static Line Toggle(string name, bool on) => new() { Name = name, Current = on ? "ON" : "OFF", Recommended = "ON" };
        private static string BufferText(int index) => index is >= 0 and <= 5 ? (64 << index).ToString() : "?";
    }
}
