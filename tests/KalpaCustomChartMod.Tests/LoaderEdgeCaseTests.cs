using System;
using System.Collections.Generic;
using System.Text;
using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using Xunit;

namespace KalpaCustomChartMod.Tests
{
    public class LoaderEdgeCaseTests
    {
        [Fact]
        public void TextNormalizer_ComposesHangulKanaAndLatin()
        {
            Assert.Equal("한글", TextNormalizer.Compose("\u1112\u1161\u11AB\u1100\u1173\u11AF"));
            Assert.Equal("が", TextNormalizer.Compose("\u304B\u3099"));
            Assert.Equal("パ", TextNormalizer.Compose("\u30CF\u309A"));
            Assert.Equal("ゔ", TextNormalizer.Compose("\u3046\u3099"));
            Assert.Equal("é", TextNormalizer.Compose("e\u0301"));

            string plain = "plain ascii";
            Assert.Same(plain, TextNormalizer.Compose(plain));
        }

        [Fact]
        public void TextNormalizer_ConvertsFullWidthAndNumberText()
        {
            Assert.Equal("Auto=1 ", TextNormalizer.ToHalfWidth("Ａｕｔｏ＝１　"));
            Assert.Equal("-1.5", TextNormalizer.ToNumberText("－１，５"));
            Assert.Equal("1.25", TextNormalizer.ToNumberText("1.25"));
            Assert.Equal("", TextNormalizer.ToHalfWidth(""));
        }

        [Fact]
        public void BmsReader_IgnoresNonIdCommandsAndHugeStops()
        {
            string bms =
                "#BPM 120\n" +
                "#WAVCMD 01 02 03\n" +
                "#WAVVOL 50\n" +
                "#WAV01 hit.wav\n" +
                "#STOP01 99999999\n" +
                "#00009:01\n" +
                "#00011:0000\n" +
                "#00111:01\n";

            var reader = BmsReader.Read(bms);

            Assert.Equal(2, reader.IdWidth);
            Assert.Single(reader.Wavs);
            Assert.Empty(reader.Stops);

            var chart = BmsTimeline.Build(reader);
            Assert.Single(chart.Notes);
            Assert.Equal(2000, chart.Notes[0].TimeMs);
            Assert.Contains(chart.Notices, n => n.Contains("1개"));
        }

        [Fact]
        public void BmsReader_SelectsMatchingWidthForMixedTempoTable()
        {
            string bms =
                "#BPM 120\n" +
                "#WAV001 a.wav\n" +
                "#BPM001 240\n" +
                "#00008:001000\n" +
                "#00111:001\n";

            var chart = ChartParsers.ParseBmsText(bms);
            Assert.Single(chart.Notes);
            Assert.Equal(1000, chart.Notes[0].TimeMs);
            Assert.Contains(chart.BpmChanges, b => Math.Abs(b.Bpm - 240.0) < 0.001);
        }

        [Fact]
        public void BmsTimeline_MapsFiveLaneAlternateChannels()
        {
            string bms =
                "#BPM 120\n" +
                "#00016:01\n" +
                "#00014:01\n" +
                "#00018:01\n" +
                "#00019:01\n";

            var chart = ChartParsers.ParseBmsText(bms);
            Assert.Equal(5, chart.Lanes);
            Assert.Equal(new[] { 0, 3, 3, 4 }, Array.ConvertAll(chart.Notes.ToArray(), n => n.Lane));
        }

        [Fact]
        public void LongNotePairs_TracksOrphansAndUnpairedLnObj()
        {
            var notes = new List<CustomNote>();
            var pairs = new LongNotePairs(notes);

            pairs.ExtendLastTap(0, 500);
            pairs.Start(1, 1000);
            pairs.Start(1, 1500);
            pairs.Toggle(2, 2000);
            pairs.CloseOpenNotes();

            Assert.Equal(4, pairs.Unpaired);
            Assert.Equal(3, notes.Count);
            Assert.All(notes, n => Assert.Equal(0, n.DurationMs));
        }

        [Fact]
        public void BarLines_SkipsUltraDenseBars()
        {
            var chart = new CustomChartData
            {
                Bpm = 2000,
                BarTimesMs = new List<int> { 0, 120, 240, 600 },
            };
            var tempos = new List<CustomBpmChange> { new() { TimeMs = 0, Bpm = 2000, Beat = 4 } };

            var bars = BarLines.Build(chart, tempos, 1000);
            Assert.Equal(new[] { 240 }, bars);
        }

        [Fact]
        public void ChartParsers_ParseJsonTextHandlesNullAndWhitespace()
        {
            var fromNull = ChartParsers.ParseJsonText(null);
            var fromSpace = ChartParsers.ParseJsonText("   \t\n");

            Assert.Equal(120.0, fromNull.Bpm, 3);
            Assert.Empty(fromNull.Notes);
            Assert.Equal(5, fromSpace.Lanes);
            Assert.Empty(fromSpace.BpmChanges);
        }

        [Fact]
        public void ModConfigParser_ParsesFullWidthColorsAndHandlesNullMigration()
        {
            Assert.True(ModConfigParser.TryParseRgba("＃３３６６９９", out var hex));
            Assert.Equal(0x33 / 255f, hex.R, 3);
            Assert.Equal(0x66 / 255f, hex.G, 3);
            Assert.Equal(0x99 / 255f, hex.B, 3);

            Assert.True(ModConfigParser.TryParseRgba("２５５，６４，１２８，０．９", out var rgba));
            Assert.Equal(1f, rgba.R, 3);
            Assert.Equal(64 / 255f, rgba.G, 3);
            Assert.Equal(128 / 255f, rgba.B, 3);
            Assert.Equal(0.9f, rgba.A, 3);

            Assert.Empty(ModConfigParser.BuildMigratedLines(null, null, out int keptEmpty));
            Assert.Equal(0, keptEmpty);

            string[] keptNone = ModConfigParser.BuildMigratedLines("ConfigVersion=7\nAutoPlay=0\n", null, out int kept);
            Assert.Equal(0, kept);
            Assert.Equal("AutoPlay=0", keptNone[1]);
        }

        [Fact]
        public void KeyLabel_And_ShapeMask_HandleUnicodeAndMinDimensions()
        {
            Assert.Equal("가나다라", KeyLabel.Shorten("가나다라마"));
            Assert.Equal("😀😀😀😀", KeyLabel.Shorten("😀😀😀😀😀"));

            byte[] capsule = ShapeMask.Build(ShapeMask.Capsule, 2, 2);
            byte[] diamond = ShapeMask.Build(ShapeMask.Diamond, 2, 2);
            Assert.NotNull(capsule);
            Assert.NotNull(diamond);
            Assert.Equal(16, capsule.Length);
            Assert.Equal(16, diamond.Length);
        }

        [Fact]
        public void SongTextReader_DecodesEmptyAndUtf16BeAndUtf32LeBoms()
        {
            Assert.Equal("", SongTextReader.Decode(null));
            Assert.Equal("", SongTextReader.Decode(Array.Empty<byte>()));

            byte[] utf16Be = Concat(Encoding.BigEndianUnicode.GetPreamble(), Encoding.BigEndianUnicode.GetBytes("제목"));
            Assert.Equal("제목", SongTextReader.Decode(utf16Be));

            byte[] utf32Le = Concat(Encoding.UTF32.GetPreamble(), Encoding.UTF32.GetBytes("曲名"));
            Assert.Equal("曲名", SongTextReader.Decode(utf32Le));
        }

        [Fact]
        public void BarLines_HandlesNullEmptyTemposAndNonFiniteBpm()
        {
            Assert.Empty(BarLines.Build(null, null, 1000));
            Assert.Empty(BarLines.Build(new CustomChartData(), Array.Empty<CustomBpmChange>(), 1000));

            var chart = new CustomChartData { BarTimesMs = new List<int> { 0, 500 } };
            var badTempos = new List<CustomBpmChange> { new() { TimeMs = 0, Bpm = double.NaN, Beat = 4 } };
            var bars = BarLines.Build(chart, badTempos, 2000);
            Assert.Equal(new[] { 0 }, bars);

            Assert.Empty(BarLines.Build(new CustomChartData(), new[] { new CustomBpmChange { TimeMs = 0, Bpm = 0 } }, 2000));
        }

        [Fact]
        public void HwaScanner_HandlesWhitespaceRootAndInvalidAudioPath()
        {
            Assert.Empty(HwaScanner.Scan(""));
            Assert.Empty(HwaScanner.Scan("   "));

            using var dir = System.IO.Directory.CreateTempSubdirectory("kalpa-audio-edge-").FullName is string root
                ? new DisposableDir(root)
                : null;
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir.Path, "chart.bms"), "#BPM 120\n#AUDIO bad\0name.ogg\n#00011:01\n");

            var song = HwaScanner.ScanSongFolder(dir.Path, -1);
            Assert.NotNull(song);
            Assert.Equal("", song.AudioPath);
        }

        [Fact]
        public void SoundSettingsCheck_HandlesNullInputsSafely()
        {
            Assert.Empty(SoundSettingsCheck.Compare(null));
            Assert.Equal("현재 설정: (없음)", SoundSettingsCheck.Describe(null));
            Assert.Null(SoundSettingsCheck.Request(null));
            Assert.Null(SoundSettingsCheck.Request(new List<SoundSettingsCheck.Line>()));
        }

        [Fact]
        public void NoteCoverMath_HandlesNonFiniteAndBoundaryInputs()
        {
            Assert.Equal(1f, NoteCoverMath.ComputeAlpha(float.NaN, 1000f, 30f, 30f, 10f, true, 100f, 20f, true, 20f, 20f));
            Assert.Equal(1f, NoteCoverMath.ComputeAlpha(500f, 0f, 30f, 30f, 10f, true, 100f, 20f, true, 20f, 20f));
            Assert.Equal(0f, NoteCoverMath.ComputeSwayOffset(float.NaN, 1f, 0, 20f, 1f, true, 0.4f));
            Assert.Equal(-1000, NoteCoverMath.WidenSpawnOffset(-1000, 0f));
            Assert.Equal(-1000, NoteCoverMath.WidenSpawnOffset(-1000, float.NaN));
            Assert.Equal(1.2f, NoteCoverMath.ComputeChaosMultiplier(99, 1.2f, 0.8f), 3);
        }

        [Fact]
        public void ModConfigParser_TryParseRgba_RejectsNonFiniteAndInvalidCounts()
        {
            Assert.False(ModConfigParser.TryParseRgba("", out _));
            Assert.False(ModConfigParser.TryParseRgba("NaN,0,0", out _));
            Assert.False(ModConfigParser.TryParseRgba("1,2", out _));
            Assert.False(ModConfigParser.TryParseRgba("1,2,3,4,5", out _));
        }

        private sealed class DisposableDir : IDisposable
        {
            public string Path { get; }
            public DisposableDir(string path) => Path = path;
            public void Dispose()
            {
                if (System.IO.Directory.Exists(Path))
                    System.IO.Directory.Delete(Path, recursive: true);
            }
        }

        private static byte[] Concat(byte[] a, byte[] b)
        {
            var result = new byte[a.Length + b.Length];
            Buffer.BlockCopy(a, 0, result, 0, a.Length);
            Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
            return result;
        }
    }
}
