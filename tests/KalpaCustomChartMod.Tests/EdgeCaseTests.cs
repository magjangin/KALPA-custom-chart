using System;
using System.IO;
using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using Xunit;

namespace KalpaCustomChartMod.Tests
{
    [Collection("ModConfig")]
    public class EdgeCaseTests
    {
        [Fact]
        public void BmsParser_SupportsMeasureScaleAndExtendedBpmAndWavAudioFallback()
        {
            // BPM 120, measure 0 scaled by 0.5 -> measure 0 duration = 0.5 * 240 / 120 = 1000 ms
            // Measure 1 changes BPM via #008 to #BPM01 (240) -> half measure = 0.5 * 240 / 240 = 500 ms
            string bms =
                "#BPM 120\n" +
                "#BPM01 240\n" +
                "#WAV01 bgm.ogg\n" +
                "#00001:01\n" +
                "#00002:0.5\n" +
                "#00011:01\n" +
                "#00108:01\n" +
                "#00112:0101\n";

            var data = ChartParsers.ParseBmsText(bms);

            Assert.Equal("bgm.ogg", data.Audio);
            Assert.Equal(5, data.Lanes);
            Assert.Equal(3, data.Notes.Count);
            Assert.Equal(0, data.Notes[0].TimeMs);
            Assert.Equal(1000, data.Notes[1].TimeMs);
            Assert.Equal(1500, data.Notes[2].TimeMs);
            Assert.Equal(2, data.BpmChanges.Count);
            Assert.Equal(240.0, data.BpmChanges[1].Bpm, 3);
        }

        [Fact]
        public void ChartParsers_JsonDefaultsAndBmsEmptyInput()
        {
            var json = ChartParsers.ParseJsonText("{\"Bpm\":0,\"Lanes\":0,\"Level\":0,\"Notes\":null}");
            Assert.Equal(120.0, json.Bpm, 3);
            Assert.Equal(5, json.Lanes);
            Assert.Equal(10, json.Level);
            Assert.NotNull(json.Notes);
            Assert.NotNull(json.BpmChanges);
            Assert.NotNull(json.SpeedChanges);

            var emptyBms = ChartParsers.ParseBmsText("");
            Assert.Equal(120.0, emptyBms.Bpm, 3);
            Assert.Empty(emptyBms.Notes);
        }

        [Fact]
        public void TrackInfoParser_IgnoresCommentsCreditsAndHandlesEmpty()
        {
            Assert.Equal("", TrackInfoParser.ParseText("   \n# comment\n// comment\n").Title);

            var info = TrackInfoParser.ParseText(
                "작사: IgnoreLyric\n" +
                "일러스트: IgnoreIllust\n" +
                "부제: IgnoreSub\n" +
                "작곡: KeepComposer\n" +
                "제목: ExactTitle\n" +
                "난이도: Lv.12 / 15\n");

            Assert.Equal("ExactTitle", info.Title);
            Assert.Equal("KeepComposer", info.Artist);
            Assert.Equal(new[] { 12, 15 }, info.Levels);
        }

        [Fact]
        public void ModConfigParser_ValidatesColorsCommentsAndMigration()
        {
            Assert.True(ModConfigParser.TryParseRgba("0.5, 0.25, 1.0", out var rgb));
            Assert.Equal(0.5f, rgb.R, 3);
            Assert.Equal(0.25f, rgb.G, 3);
            Assert.Equal(1.0f, rgb.B, 3);
            Assert.Equal(1.0f, rgb.A, 3);

            Assert.True(ModConfigParser.TryParseRgba("#336699", out var hex6));
            Assert.Equal(0x33 / 255f, hex6.R, 3);
            Assert.Equal(0x66 / 255f, hex6.G, 3);
            Assert.Equal(0x99 / 255f, hex6.B, 3);
            Assert.Equal(1f, hex6.A, 3);

            Assert.False(ModConfigParser.TryParseRgba("#12345", out _));
            Assert.False(ModConfigParser.TryParseRgba("not-a-color", out _));

            Assert.Equal("42", ModConfigParser.StripInlineComment("42 // trailing note"));
            Assert.Equal("#AABBCC", ModConfigParser.StripInlineComment("#AABBCC"));

            string[] reset = ModConfigParser.ResetChallengeLines(
                new[] { "Sudden=50 // keep", "Hidden=꺼짐", "FadeIn=0.0", "FadeOut=true" },
                new[] { "Sudden", "Hidden", "FadeIn", "FadeOut" },
                out bool changed);
            Assert.True(changed);
            Assert.Equal("Sudden=0 // keep", reset[0]);
            Assert.Equal("Hidden=꺼짐", reset[1]);
            Assert.Equal("FadeIn=0.0", reset[2]);
            Assert.Equal("FadeOut=0", reset[3]);
        }

        [Fact]
        public void ModConfig_InvalidValuesFallBackAndLogWarnings()
        {
            int warnings = 0;
            ModConfig.ApplyText(
                "AutoPlay=maybe\n" +
                "AudioOffsetMs=abc\n" +
                "CinemaOpacity=NaN\n" +
                "JudgmentBarSide=Top\n" +
                "KeyViewerPressedColor=unknown_color\n",
                msg => { if (msg.Contains("Warning", StringComparison.Ordinal)) warnings++; });

            Assert.False(ModConfig.AutoPlay);
            Assert.Equal(0, ModConfig.AudioOffsetMs);
            Assert.Equal(1.0f, ModConfig.CinemaOpacity, 3);
            Assert.Equal("Center", ModConfig.JudgmentBarSide);
            Assert.False(ModConfig.JudgmentBarLeft);
            Assert.False(ModConfig.JudgmentBarRight);
            Assert.Equal(5, warnings);
        }

        [Theory]
        [InlineData("", "-")]
        [InlineData("   |   ", "-")]
        [InlineData(" | Enter | Space", "ENT")]
        [InlineData("Up Arrow", "↑")]
        [InlineData("Numpad Enter", "NENT")]
        [InlineData("ABCDEFG", "ABCD")]
        public void KeyLabel_ShortensEdgeCases(string input, string expected)
        {
            Assert.Equal(expected, KeyLabel.Shorten(input));
        }

        [Fact]
        public void ShapeMask_HandlesBoundariesAndSymmetry()
        {
            Assert.False(ShapeMask.IsShape(ShapeMask.Capsule, 1, 10));
            Assert.False(ShapeMask.IsShape(ShapeMask.Diamond, 10, ShapeMask.MaxDimension + 1));
            Assert.Null(ShapeMask.Build(ShapeMask.Capsule, 1, 1));

            byte[] hCapsule = ShapeMask.Build(ShapeMask.Capsule, 20, 8);
            Assert.NotNull(hCapsule);
            Assert.Equal(20 * 8 * 4, hCapsule.Length);
            Assert.Equal(255, hCapsule[(4 * 20 + 10) * 4 + 3]);

            byte[] vCapsule = ShapeMask.Build(ShapeMask.Capsule, 8, 20);
            Assert.NotNull(vCapsule);
            Assert.Equal(255, vCapsule[(10 * 8 + 4) * 4 + 3]);
        }

        [Fact]
        public void SoundSettingsCheck_HandlesInvalidBufferAndNonFiniteVolume()
        {
            Assert.Equal(0, SoundSettingsCheck.Percent(float.NaN));
            Assert.Equal(0, SoundSettingsCheck.Percent(float.PositiveInfinity));

            var lines = SoundSettingsCheck.Compare(new SoundSettingsCheck.Values
            {
                Master = 0.5f, SystemBgm = 0.5f, SystemSfx = 0.5f, PlayBgm = 0.5f, PlaySfx = 0.5f,
                BackgroundSound = true, PlaySfxOn = true, BufferIndex = 99,
            });
            string req = SoundSettingsCheck.Request(lines);
            Assert.NotNull(req);
            Assert.Contains("사운드 버퍼 ? → 512", req);
        }

        [Fact]
        public void HwaScanner_SkipsFoldersWithoutChartsAndPicksLargestFallbackVideo()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "kalpa_edge_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                string noChartDir = Path.Combine(tempRoot, "NoCharts");
                Directory.CreateDirectory(noChartDir);
                File.WriteAllBytes(Path.Combine(noChartDir, "music.ogg"), new byte[128]);

                string videoDir = Path.Combine(tempRoot, "VideoFallback");
                Directory.CreateDirectory(videoDir);
                File.WriteAllText(Path.Combine(videoDir, "chart.bms"), "#BPM 128\n#WAV01 track.ogg\n#00011:01\n");
                File.WriteAllBytes(Path.Combine(videoDir, "track.ogg"), new byte[256]);
                File.WriteAllBytes(Path.Combine(videoDir, "small.mp4"), new byte[128]);
                File.WriteAllBytes(Path.Combine(videoDir, "big.webm"), new byte[1024]);

                var songs = HwaScanner.Scan(tempRoot);
                Assert.Single(songs);
                Assert.EndsWith("big.webm", songs[0].VideoPath);
                Assert.EndsWith("track.ogg", songs[0].AudioPath);
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                    Directory.Delete(tempRoot, recursive: true);
            }
        }
    }
}
