using System;
using System.IO;
using System.Linq;
using System.Text;
using KalpaCustomChartMod.Loaders;
using Xunit;

namespace KalpaCustomChartMod.Tests
{
    /// <summary>채보 읽기: 시간(정지·변속·마디선), 롱노트 표기, 인코딩, 곡 폴더 고르기.</summary>
    public class ChartReadingTests
    {
        private static int[] Times(CustomChartData chart) => chart.Notes.Select(n => n.TimeMs).ToArray();

        private static CustomNote Single(string bms) => Assert.Single(ChartParsers.ParseBmsText(bms).Notes);

        [Fact]
        public void Stop_DelaysEverythingAfterIt_ButNotTheNoteOnTheSameSpot()
        {
            // BPM 120, 정지 96 = 4/4 마디의 절반 = 1000ms
            var chart = ChartParsers.ParseBmsText("#BPM 120\n#STOP01 96\n#00009:0001\n#00011:0101\n#00111:01\n");
            Assert.Equal(new[] { 0, 1000, 3000 }, Times(chart));
        }

        [Theory]
        [InlineData('\u3000')]
        [InlineData('\u00A0')]
        public void Headers_SeparatedByFullWidthBlanks_AreRead(char blank)
        {
            var chart = ChartParsers.ParseBmsText($"#BPM{blank}160\n#BPM01{blank}240\n#00108:01\n#00211:01 00 01 00\n");
            Assert.Equal(new[] { 2500, 3000 }, Times(chart));
        }

        [Fact]
        public void Stop_UsesTheTempoThatStartsOnTheSameSpot()
        {
            var chart = ChartParsers.ParseBmsText("#BPM 120\n#STOP01 192\n#00103:F0\n#00109:01\n#00211:01\n");
            // 1마디 2000ms + 정지 1000ms(BPM 240 한 마디) + 1마디 1000ms
            Assert.Equal(new[] { 4000 }, Times(chart));
        }

        [Fact]
        public void UndefinedStop_IsIgnoredAndReported()
        {
            var chart = ChartParsers.ParseBmsText("#BPM 120\n#00009:0001\n#00111:01\n");
            Assert.Equal(new[] { 2000 }, Times(chart));
            Assert.Contains(chart.Notices, n => n.Contains("1개"));
        }

        [Fact]
        public void RandomBranches_KeepOnlyOne()
        {
            var chart = ChartParsers.ParseBmsText(
                "#BPM 120\n#RANDOM 2\n#IF 1\n#00011:01\n#ENDIF\n#IF 2\n#00012:01\n#ENDIF\n#ENDRANDOM\n");
            Assert.Single(chart.Notes);
            Assert.NotEmpty(chart.Notices);
        }

        [Theory]
        [InlineData("hold 시작.wav", "hold 끝.wav")]
        [InlineData("홀드 시작.wav", "홀드 끝.wav")]
        [InlineData("Hold.wav", "Hold end.wav")]
        [InlineData("long_start.ogg", "long-end.ogg")]
        public void NamedHolds_BecomeOneLongNote(string start, string end)
        {
            var note = Single($"#BPM 120\n#WAV01 normal.wav\n#WAV05 {start}\n#WAV06 {end}\n#00012:0506\n");
            Assert.Equal((0, 1, 1000), (note.TimeMs, note.Lane, note.DurationMs));
        }

        [Fact]
        public void ThreeDigitChart_WithoutNames_UsesIds002And003()
        {
            var note = Single("#BPM 120\n#WAV001 a.wav\n#WAV002 b.wav\n#WAV003 c.wav\n#00011:002003\n");
            Assert.Equal(1000, note.DurationMs);
        }

        [Fact]
        public void LnObj_StretchesThePreviousTap()
        {
            var note = Single("#BPM 120\n#LNOBJ ZZ\n#00011:01ZZ\n");
            Assert.Equal((0, 1000), (note.TimeMs, note.DurationMs));
        }

        [Fact]
        public void HoldWithoutEnd_StaysAsTap_AndEndWithoutStartIsDropped()
        {
            string wavs = "#BPM 120\n#WAV05 hold 시작.wav\n#WAV06 hold 끝.wav\n";
            var open = ChartParsers.ParseBmsText(wavs + "#00011:05\n");
            Assert.Equal(0, Assert.Single(open.Notes).DurationMs);
            Assert.NotEmpty(open.Notices);

            var closed = ChartParsers.ParseBmsText(wavs + "#00011:06\n");
            Assert.Empty(closed.Notes);
            Assert.NotEmpty(closed.Notices);
        }

        [Fact]
        public void TabSeparatedHeaders_AndThreeDigitTempoIds_AreRead()
        {
            var chart = ChartParsers.ParseBmsText("#TITLE\t탭 제목\n#BPM\t120\n#WAV001\ta.wav\n#BPM001\t240\n#00108:001\n#00211:001\n");
            Assert.Equal("탭 제목", chart.Title);
            Assert.Equal(new[] { 3000 }, Times(chart));
        }

        [Fact]
        public void BarLines_FollowTempoChangesAndMeasureLengths()
        {
            var chart = ChartParsers.ParseBmsText("#BPM 120\n#00102:0.5\n#00203:F0\n#00311:01\n");
            var bars = BarLines.Build(chart, chart.BpmChanges, 6000);
            // 2000 / 1000(반 마디) / BPM 240이라 1000 / 그 뒤로는 마지막 BPM대로
            Assert.Equal(new[] { 0, 2000, 3000, 4000, 5000, 6000 }, bars);
        }

        [Fact]
        public void BarLines_ForJson_UseBeatAndRestartAtEachTempo()
        {
            var chart = ChartParsers.ParseJsonText(
                "{\"Bpm\":120,\"BpmChanges\":[{\"TimeMs\":0,\"Bpm\":120,\"Beat\":3},{\"TimeMs\":4000,\"Bpm\":240,\"Beat\":4}]}");
            Assert.Equal(new[] { 0, 1500, 3000, 4000, 5000, 6000 }, BarLines.Build(chart, chart.BpmChanges, 6500));
        }

        [Fact]
        public void Json_WithBrokenEntries_KeepsTheRest()
        {
            var chart = ChartParsers.ParseJsonText(
                "{\"Bpm\":0,\"Notes\":[null,{\"TimeMs\":500,\"Lane\":1}],\"BpmChanges\":[null,{\"TimeMs\":0,\"Bpm\":0}],\"SpeedChanges\":null}");
            Assert.Equal(120.0, chart.Bpm);
            Assert.Single(chart.Notes);
            Assert.Empty(chart.BpmChanges);
            Assert.Empty(chart.SpeedChanges);
        }

        [Theory]
        [InlineData(949, "곡 제목 시험 노래")]
        [InlineData(932, "どりーむもーど 夢の歌")]
        [InlineData(65001, "한글 일본어 にほん")]
        [InlineData(1200, "유니코드 제목")]
        public void ChartFile_IsReadInItsOwnEncoding(int codePage, string title)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            using var dir = new TempSongFolder();
            var encoding = Encoding.GetEncoding(codePage);
            string path = dir.Write("chart.bms", encoding.GetPreamble().Concat(encoding.GetBytes($"#TITLE {title}\n#BPM 120\n#00011:01\n")).ToArray());
            Assert.Equal(title, ChartParsers.ParseFile(path).Title);
        }

        [Fact]
        public void Scanner_SkipsMacSidecars()
        {
            using var dir = new TempSongFolder();
            dir.Write("._chart.bms", "#BPM 120\n#00011:01\n");
            dir.Write("._music.ogg", "x");
            dir.Write("chart.bms", "#TITLE 진짜\n#BPM 120\n#00011:01\n");
            dir.Write("music.ogg", "x");

            var song = HwaScanner.ScanSongFolder(dir.Path, -1);
            Assert.Equal("진짜", song.Title);
            Assert.Single(song.Charts);
            Assert.Equal("music.ogg", Path.GetFileName(song.AudioPath));
        }

        [Fact]
        public void Scanner_ShiftsNotes_WhenTheChartStartsTheMusicLater()
        {
            using var dir = new TempSongFolder();
            dir.Write("music.ogg", "x");
            dir.Write("chart.bms", "#BPM 120\n#WAV01 a.wav\n#WAV0A music.wav\n#00101:0A\n#00111:01\n");
            Assert.Equal(-2000, HwaScanner.ScanSongFolder(dir.Path, -1).Charts[0].Data.OffsetMs);
        }

        [Fact]
        public void Scanner_ReportsTempoRange_AndUnusedCharts()
        {
            using var dir = new TempSongFolder();
            for (int i = 0; i < 5; i++) dir.Write($"{i}.bms", "#BPM 120\n#00103:B4\n#00211:01\n");
            string log = "";
            var song = HwaScanner.ScanSongFolder(dir.Path, -1, line => log += line);
            Assert.Equal((120, 180), (song.MinBpm, song.MaxBpm));
            Assert.Equal(4, song.Charts.Count);
            Assert.Contains("5개 중", log);
        }

        [Fact]
        public void Scanner_KeepsOtherDifficulties_WhenOneChartIsBroken()
        {
            using var dir = new TempSongFolder();
            dir.Write("a.json", "{ 깨진 파일");
            dir.Write("b.bms", "#BPM 120\n#00011:01\n");
            Assert.Equal("BMS", Assert.Single(HwaScanner.ScanSongFolder(dir.Path, -1).Charts).Format);
        }

        [Fact]
        public void ModVersion_MatchesProjectFile()
        {
            string mod = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "mod");
            string project = File.ReadAllText(Path.Combine(mod, "KalpaCustomChartMod.csproj"));
            string core = File.ReadAllText(Path.Combine(mod, "Core.cs"));
            string version = System.Text.RegularExpressions.Regex.Match(project, "<Version>(.+?)</Version>", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)).Groups[1].Value;
            Assert.Contains($"Version = \"{version}\"", core);
        }

        [Fact]
        public void ModConfig_TemplateVersionMatchesDefaultTemplate()
        {
            Assert.Contains($"ConfigVersion={Managers.ModConfig.TemplateVersion}", Managers.ModConfig.DefaultTemplate);
        }

        [Fact]
        public void SaveGuard_IsListedAndInstalledBeforeOtherHooks()
        {
            string mod = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "mod");
            string installer = File.ReadAllText(Path.Combine(mod, "HookInstaller.cs"));
            string resultPatches = File.ReadAllText(Path.Combine(mod, "Features", "CustomGameplayPatches.Result.cs"));

            int guardLoop = installer.IndexOf("foreach (var hook in hooks[true])", StringComparison.Ordinal);
            int otherLoop = installer.IndexOf("foreach (var hook in hooks[false])", StringComparison.Ordinal);
            Assert.True(guardLoop >= 0 && otherLoop > guardLoop);
            Assert.Contains("typeof(Patch_SaveGuard_ApiPlayEnd)", resultPatches);
            Assert.Contains("typeof(Patch_SaveGuard_SavePlayRecord)", resultPatches);
        }

        private sealed class TempSongFolder : IDisposable
        {
            public string Path { get; } = Directory.CreateTempSubdirectory("kalpa-song-").FullName;

            public string Write(string name, string text) => Write(name, Encoding.UTF8.GetBytes(text));

            public string Write(string name, byte[] bytes)
            {
                string path = System.IO.Path.Combine(Path, name);
                File.WriteAllBytes(path, bytes);
                return path;
            }

            public void Dispose() => Directory.Delete(Path, true);
        }
    }
}
