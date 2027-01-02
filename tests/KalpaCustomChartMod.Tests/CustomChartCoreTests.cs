using System;
using System.IO;
using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using Xunit;

namespace KalpaCustomChartMod.Tests
{
    [Collection("ModConfig")]
    public class CustomChartCoreTests
    {
        [Fact]
        public void TrackInfoParser_ParsesMultiLanguageKeysAndLevels()
        {
            string raw =
                "곡 제목：Test Song　Title\n" +
                "아티스트: HwaComposer\n" +
                "난이도: ５, 10, 14, 18\n" +
                "채보: IgnoreCharter\n";

            var info = TrackInfoParser.ParseText(raw);

            Assert.Equal("Test Song Title", info.Title);
            Assert.Equal("HwaComposer", info.Artist);
            Assert.Equal(new[] { 5, 10, 14, 18 }, info.Levels);
        }

        [Fact]
        public void BmsParser_ComputesTickBasedTimingAndLongNotes()
        {
            // BPM 120 -> 1 measure (1.0 tick) = 240 / 120 = 2.0 sec = 2000 ms
            // Measure 0: tap on lane 0 at 0ms, tap on lane 2 at 1000ms
            // Measure 1: BPM changes to 240 (0xF0) -> 1 measure = 1000 ms, LN on lane 4 from 2000ms to 2500ms
            string bms =
                "#TITLE Tick Test\n" +
                "#ARTIST Tester\n" +
                "#BPM 120\n" +
                "#PLAYLEVEL 12\n" +
                "#00011:0100\n" +
                "#00013:0001\n" +
                "#00103:F0\n" +
                "#00155:0101\n";

            var data = ChartParsers.ParseBmsText(bms);

            Assert.Equal("Tick Test", data.Title);
            Assert.Equal("Tester", data.Artist);
            Assert.Equal(12, data.Level);
            Assert.Equal(3, data.Notes.Count);

            Assert.Equal(0, data.Notes[0].TimeMs);
            Assert.Equal(0, data.Notes[0].Lane);
            Assert.Equal(0, data.Notes[0].DurationMs);

            Assert.Equal(1000, data.Notes[1].TimeMs);
            Assert.Equal(2, data.Notes[1].Lane);

            Assert.Equal(2000, data.Notes[2].TimeMs);
            Assert.Equal(4, data.Notes[2].Lane);
            Assert.Equal(500, data.Notes[2].DurationMs);
        }

        [Fact]
        public void ModConfig_AppliesKeyValuesAndSaveGuard()
        {
            ModConfig.ApplyText(
                "# comment\n" +
                "AutoPlay=1\n" +
                "AllPerfect=0\n" +
                "BlockSave=0\n" +
                "AudioOffsetMs=-25\n" +
                "DebugLog=1\n");

            Assert.True(ModConfig.AutoPlay);
            Assert.False(ModConfig.AllPerfect);
            Assert.False(ModConfig.BlockSave);
            Assert.Equal(-25, ModConfig.AudioOffsetMs);
            Assert.True(ModConfig.DebugLog);
            Assert.True(ModConfig.ShouldBlockRecord); // AutoPlay=1 forces SaveGuard
        }

        private static SoundSettingsCheck.Values RecommendedSound() => new()
        {
            Master = 0.5f, SystemBgm = 0.5f, SystemSfx = 0.5f, PlayBgm = 0.5f, PlaySfx = 0.5f,
            BackgroundSound = true, PlaySfxOn = true, BufferIndex = 3,
        };

        [Fact]
        public void SoundSettingsCheck_AcceptsRecommendedValues()
        {
            var lines = SoundSettingsCheck.Compare(RecommendedSound());

            Assert.Equal(8, lines.Count);
            Assert.Null(SoundSettingsCheck.Request(lines));
            Assert.Equal("현재 설정: 마스터 볼륨 50, 시스템 BGM 볼륨 50, 시스템 효과음 볼륨 50, 플레이 BGM 볼륨 50, 백그라운드 사운드 재생 ON, 플레이 효과음 ON, 플레이 효과음 볼륨 50, 사운드 버퍼 512", SoundSettingsCheck.Describe(lines));
        }

        [Fact]
        public void SoundSettingsCheck_ReportsEachDifference()
        {
            var v = RecommendedSound();
            v.PlayBgm = 0.52f;
            v.PlaySfxOn = false;
            v.BufferIndex = 2;

            Assert.Equal("추천 설정이 아닙니다. Settings → SOUND에서 바꿔 주세요: 플레이 BGM 볼륨 52 → 50, 플레이 효과음 OFF → ON, 사운드 버퍼 256 → 512",
                SoundSettingsCheck.Request(SoundSettingsCheck.Compare(v)));
        }

        [Theory]
        [InlineData(0.5000001f, 50)]
        [InlineData(0.4999f, 50)]
        [InlineData(0.29f, 29)]
        [InlineData(1f, 100)]
        [InlineData(0f, 0)]
        public void SoundSettingsCheck_PercentMatchesSlider(float volume, int expected)
        {
            Assert.Equal(expected, SoundSettingsCheck.Percent(volume));
        }

        [Fact]
        public void HwaScanner_ScansSongFolderCleanlyWithoutAutoSample()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "kalpa_hwa_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                // Empty hwa\ should remain empty (no dummy sample song created)
                Assert.Empty(HwaScanner.Scan(tempRoot));

                string songDir = Path.Combine(tempRoot, "TestSong");
                Directory.CreateDirectory(songDir);
                File.WriteAllText(Path.Combine(songDir, "info.txt"), "곡 제목 : Test Song\n아티스트 : 화영왕\ncosmic = 9\n");
                File.WriteAllText(Path.Combine(songDir, "hwa2.bms"), "#BPM 140\n#WAV001 normal.wav\n#WAV010 music.ogg\n#00021:010\n#00116:001\n");
                File.WriteAllBytes(Path.Combine(songDir, "music.ogg"), new byte[1024]);

                var songs = HwaScanner.Scan(tempRoot);

                Assert.Single(songs);
                var song = songs[0];
                Assert.Equal("Test Song", song.Title);
                Assert.Equal("화영왕", song.Artist);
                Assert.EndsWith("music.ogg", song.AudioPath);
                Assert.NotEmpty(song.Charts);
                Assert.True(HwaSongEntry.IsCustomTrackId(song.TrackId));
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                    Directory.Delete(tempRoot, recursive: true);
            }
        }
        [Fact]
        public void BmsParser_ParsesThreeDigitHwa2AndStargazerInfo()
        {
            string infoRaw =
                "곡 제목 : Discotic Night\n" +
                "아티스트 : 화영왕\n" +
                "난이도 : cosmic, stellar, void\n" +
                "cosmic = 8\n" +
                "stellar = 8\n" +
                "void = 8\n";

            var info = TrackInfoParser.ParseText(infoRaw);
            Assert.Equal("Discotic Night", info.Title);
            Assert.Equal("화영왕", info.Artist);
            Assert.Equal(new[] { 8, 8, 8 }, info.Levels);

            string bms =
                "#BPM 120\n" +
                "#WAV001 normal.wav\n" +
                "#WAV002 hold 시작.wav\n" +
                "#WAV003 hold 끝.wav\n" +
                "#WAV010 music.ogg\n" +
                "#PREVIEW music.ogg\n" +
                "#00021:010\n" +
                "#00116:001000\n" +
                "#00111:002003\n";

            var data = ChartParsers.ParseBmsText(bms);
            Assert.Equal(4, data.Lanes);
            Assert.Equal("music.ogg", data.Audio);
            Assert.Equal(2, data.Notes.Count);
            Assert.Equal(0, data.Notes[0].Lane);     // channel 16 -> lane 0
            Assert.Equal(2000, data.Notes[0].TimeMs);
            Assert.Equal(1, data.Notes[1].Lane);     // channel 11 -> lane 1
            Assert.Equal(2000, data.Notes[1].TimeMs);
            Assert.Equal(1000, data.Notes[1].DurationMs); // 002 -> 003 hold
        }

        [Fact]
        public void ModConfigParser_ReadsSameLinesAsTheOtherCustomChartMods()
        {
            ModConfig.ApplyText("AutoPlay: 1\nAllPerfect＝ＯＮ\nBlockSave=사용 안 함\nEnableCinema：예\nCinemaOpacity=0,75\nCinemaOffsetMs=－１５０\nDebugLog=有効\n");
            Assert.True(ModConfig.AutoPlay);
            Assert.True(ModConfig.AllPerfect);
            Assert.False(ModConfig.BlockSave);
            Assert.True(ModConfig.EnableCinema);
            Assert.Equal(0.75f, ModConfig.CinemaOpacity, 3);
            Assert.Equal(-150, ModConfig.CinemaOffsetMs);
            Assert.True(ModConfig.DebugLog);

            string[] reset = ModConfigParser.ResetChallengeLines(new[] { "Sudden: 25", "Hidden＝０", "FadeIn=끔" }, new[] { "Sudden", "Hidden", "FadeIn" }, out bool changed);
            Assert.True(changed);
            Assert.Equal(new[] { "Sudden=0", "Hidden＝０", "FadeIn=끔" }, reset);
        }

        [Fact]
        public void ModConfigParser_SupportsExpandedBooleansAndInlineComments()
        {
            ModConfig.ApplyText(
                "# expanded boolean test\n" +
                "AutoPlay=켜짐 # 한글 불리언\n" +
                "AllPerfect=on // 영문 on\n" +
                "BlockSave=미사용 # 저장 허용 요청\n" +
                "EnableCinema=enabled\n" +
                "CinemaOpacity=0.75 # 75% 밝기\n" +
                "CinemaOffsetMs=-150 // 150ms 지연\n" +
                "CinemaLoop=참\n" +
                "DebugLog=트루\n");

            Assert.True(ModConfig.AutoPlay);
            Assert.True(ModConfig.AllPerfect);
            Assert.False(ModConfig.BlockSave);
            Assert.True(ModConfig.EnableCinema);
            Assert.Equal(0.75f, ModConfig.CinemaOpacity, 3);
            Assert.Equal(-150, ModConfig.CinemaOffsetMs);
            Assert.True(ModConfig.CinemaLoop);
            Assert.True(ModConfig.DebugLog);
            Assert.True(ModConfig.ShouldBlockRecord); // AutoPlay/AllPerfect forces SaveGuard

            // False aliases
            ModConfig.ApplyText(
                "AutoPlay=꺼짐\n" +
                "AllPerfect=off\n" +
                "BlockSave=거짓\n" +
                "EnableCinema=disabled\n" +
                "CinemaLoop=폴스\n" +
                "DebugLog=no\n");

            Assert.False(ModConfig.AutoPlay);
            Assert.False(ModConfig.AllPerfect);
            Assert.False(ModConfig.BlockSave);
            Assert.False(ModConfig.EnableCinema);
            Assert.False(ModConfig.CinemaLoop);
            Assert.False(ModConfig.DebugLog);
            Assert.False(ModConfig.ShouldBlockRecord);
        }

        [Fact]
        public void ModConfig_MigratesLegacyConfigWhilePreservingUserValues()
        {
            string tempGameDir = Path.Combine(Path.GetTempPath(), "kalpa_cfg_migrate_" + Guid.NewGuid().ToString("N"));
            try
            {
                string cfgDir = Path.Combine(tempGameDir, "SaveCustomKey");
                Directory.CreateDirectory(cfgDir);
                string cfgPath = Path.Combine(cfgDir, "config.txt");
                File.WriteAllText(cfgPath,
                    "# legacy v1 config\n" +
                    "AutoPlay=1\n" +
                    "AllPerfect=0\n" +
                    "BlockSave=1\n" +
                    "AudioOffsetMs=35\n" +
                    "CinemaOpacity=0.4\n" +
                    "CinemaMode=1\n" +
                    "CinemaGearOpacity=0.25\n" +
                    "DebugLog=1\n");

                ModConfig.Initialize(tempGameDir);

                Assert.True(File.Exists(cfgPath + ".bak"));
                string migrated = File.ReadAllText(cfgPath);
                Assert.Contains($"ConfigVersion={ModConfig.TemplateVersion}", migrated);
                Assert.Contains("EnableCinema=1", migrated);
                Assert.Contains("CinemaOpacity=0.4", migrated);
                Assert.DoesNotContain("CinemaMode", migrated); // removed in v1.6.0
                Assert.DoesNotContain("CinemaGearOpacity", migrated);
                Assert.True(ModConfig.AutoPlay);
                Assert.Equal(35, ModConfig.AudioOffsetMs);
                Assert.True(ModConfig.DebugLog);
            }
            finally
            {
                if (Directory.Exists(tempGameDir))
                    Directory.Delete(tempGameDir, recursive: true);
            }
        }

        [Fact]
        public void ModConfig_SmokeTest_IsReadAtLaunchOnly_AndNeverTouchesUserValues()
        {
            string dir = Path.Combine(Path.GetTempPath(), "kalpa_cfg_smoke_" + Guid.NewGuid().ToString("N"));
            try
            {
                ModConfig.Initialize(dir);
                Assert.False(ModConfig.SmokeTest);

                // 게임이 켜진 뒤에 적은 값은 듣지 않는다. 오토 플레이만 켜지고 점검은 안 도는 일이 없어야 한다.
                ModConfig.ApplyText("SmokeTest=1\nAutoPlay=0");
                Assert.False(ModConfig.SmokeTest);
                Assert.False(ModConfig.AutoPlay);

                string path = Path.Combine(dir, "SaveCustomKey", "config.txt");
                string text = File.ReadAllText(path).Replace("SmokeTest=0", "SmokeTest=1").Replace("AllPerfect=0", "AllPerfect=1").Replace("AudioOffsetMs=0", "AudioOffsetMs=35");
                File.WriteAllText(path, text);
                ModConfig.Initialize(dir);

                Assert.True(ModConfig.SmokeTest);
                Assert.True(ModConfig.AutoPlay);
                Assert.True(ModConfig.ShouldBlockRecord);
                Assert.False(ModConfig.AllPerfect);
                Assert.Equal(0, ModConfig.AudioOffsetMs);
                Assert.Equal(text, File.ReadAllText(path));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
                ModConfig.ApplyText("", atLaunch: true);
            }
        }

        [Fact]
        public void HwaScanner_DetectsCinemaVideoWithPriority()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "kalpa_cinema_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                string songDir = Path.Combine(tempRoot, "CinemaSong");
                Directory.CreateDirectory(songDir);
                File.WriteAllText(Path.Combine(songDir, "info.txt"), "곡 제목 : Cinema Song\n아티스트 : Tester\n");
                File.WriteAllText(Path.Combine(songDir, "hwa2.bms"), "#BPM 130\n#00116:001\n");
                File.WriteAllBytes(Path.Combine(songDir, "music.ogg"), new byte[512]);
                File.WriteAllBytes(Path.Combine(songDir, "random_clip.mp4"), new byte[4096]);
                File.WriteAllBytes(Path.Combine(songDir, "cinema.mp4"), new byte[1024]);

                var songs = HwaScanner.Scan(tempRoot);
                Assert.Single(songs);
                Assert.True(songs[0].HasVideo);
                Assert.EndsWith("cinema.mp4", songs[0].VideoPath);
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                    Directory.Delete(tempRoot, recursive: true);
            }
        }

        [Fact]
        public void ModConfig_ParsesColorsJudgmentBarKeyViewerAndResetsChallengeToggles()
        {
            ModConfig.ApplyText(
                "EnableJudgmentBar=켜짐\n" +
                "JudgmentBarVertical=0\n" +
                "JudgmentBarShape=2\n" +
                "JudgmentBarRangeShape=1\n" +
                "JudgmentBarSide=Right\n" +
                "EnableKeyViewer=사용\n" +
                "KeyViewerPressedColor=시안\n" +
                "KeyViewerNormalColor=#10203080\n" +
                "KeyViewerGatePressedColor=255,64,128,230\n" +
                "NoteSway=on\n" +
                "NoteSwayAmplitude=35\n" +
                "NoteSpeedChaos=1\n" +
                "NoteSpeedChaosMin=1.5\n" +
                "NoteSpeedChaosMax=0.5\n" +
                "Sudden=25\n" +
                "Hidden=30\n" +
                "FadeIn=1\n" +
                "FadeOut=1\n");

            Assert.True(ModConfig.EnableJudgmentBar);
            Assert.False(ModConfig.JudgmentBarVertical);
            Assert.Equal(2, ModConfig.JudgmentBarShape);
            Assert.Equal(1, ModConfig.JudgmentBarRangeShape);
            Assert.True(ModConfig.JudgmentBarRight);
            Assert.True(ModConfig.EnableKeyViewer);
            Assert.InRange(ModConfig.KeyViewerPressedColor.G, 0.7f, 0.8f);
            Assert.True(ModConfig.NoteSway);
            Assert.Equal(35f, ModConfig.NoteSwayAmplitude, 3);
            Assert.True(ModConfig.NoteSpeedChaos);
            Assert.Equal(0.5f, ModConfig.NoteSpeedChaosMin, 3); // auto-swapped min/max
            Assert.Equal(1.5f, ModConfig.NoteSpeedChaosMax, 3);
            Assert.True(ModConfig.AnyLaneCover);

            string[] reset = ModConfigParser.ResetChallengeLines(
                new[] { "Sudden=25 # keep comment", "Hidden=30", "FadeIn=켜짐", "FadeOut=0" },
                new[] { "Sudden", "Hidden", "FadeIn", "FadeOut" },
                out bool changed);
            Assert.True(changed);
            Assert.Equal("Sudden=0 # keep comment", reset[0]);
            Assert.Equal("Hidden=0", reset[1]);
            Assert.Equal("FadeIn=0", reset[2]);
            Assert.Equal("FadeOut=0", reset[3]);
        }

        [Fact]
        public void PureVisualHelpers_ShapeMaskKeyLabelAndNoteCoverMathWork()
        {
            Assert.True(ShapeMask.IsShape(ShapeMask.Capsule, 24, 300));
            Assert.NotNull(ShapeMask.Build(ShapeMask.Diamond, 16, 16));
            Assert.Null(ShapeMask.Build(0, 16, 16));

            Assert.Equal("SPC", KeyLabel.Shorten("Space"));
            Assert.Equal("LSFT", KeyLabel.Shorten("Left Shift"));
            Assert.Equal("N4", KeyLabel.Shorten("Numpad 4"));

            // Sudden=30 hides top 30% (pct > 70)
            float topAlpha = NoteCoverMath.ComputeAlpha(900f, 1000f, 30f, 0f, 0f, false, 100f, 20f, false, 20f, 20f);
            float midAlpha = NoteCoverMath.ComputeAlpha(500f, 1000f, 30f, 30f, 0f, false, 100f, 20f, false, 20f, 20f);
            float botAlpha = NoteCoverMath.ComputeAlpha(100f, 1000f, 0f, 30f, 0f, false, 100f, 20f, false, 20f, 20f);
            Assert.Equal(0f, topAlpha, 3);
            Assert.Equal(1f, midAlpha, 3);
            Assert.Equal(0f, botAlpha, 3);

            float mult = NoteCoverMath.ComputeChaosMultiplier(42, 0.6f, 1.8f);
            Assert.InRange(mult, 0.6f, 1.8f);
        }

        [Fact]
        public void ModConfig_ParsesCustomNotesAndMarathonSettings()
        {
            ModConfig.ApplyText(
                "CustomNotes=꺼짐\n" +
                "CustomMarathon=켜짐\n" +
                "CustomMarathonAutoNext=5.5\n");

            Assert.False(ModConfig.CustomNotes);
            Assert.True(ModConfig.CustomMarathon);
            Assert.Equal(5.5f, ModConfig.CustomMarathonAutoNext, 3);

            ModConfig.ApplyText(
                "CustomNotes=1\n" +
                "CustomMarathon=0\n" +
                "CustomMarathonAutoNext=-3\n");

            Assert.True(ModConfig.CustomNotes);
            Assert.False(ModConfig.CustomMarathon);
            Assert.Equal(0f, ModConfig.CustomMarathonAutoNext, 3);
        }
    }
}
