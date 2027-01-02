using System;
using System.Globalization;
using System.IO;
using System.Text;
using KalpaCustomChartMod.Loaders;

namespace KalpaCustomChartMod.Managers
{
    public readonly struct RgbaColor
    {
        public float R { get; }
        public float G { get; }
        public float B { get; }
        public float A { get; }

        public RgbaColor(float r, float g, float b, float a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    /// <summary>
    /// Shared rhythm-game mod settings file: {GameDir}\SaveCustomKey\config.txt (key=value, # or // comments).
    /// Compatible with the Sixtar Gate: STARTRAIL / PIU RISE / DEFLATE standard configuration format.
    /// Uses pure managed RgbaColor so ModConfig stays testable in pure .NET unit tests without UnityEngine.
    /// </summary>
    public static partial class ModConfig
    {
        public static string ConfigPath { get; private set; } = "";
        private static DateTime _lastWriteUtc = DateTime.MinValue;
        private static long _lastLength = -1;
        private static readonly string[] LineSeparators = { "\r\n", "\n", "\r" };

        // ===== [플레이] =====
        public static bool AutoPlay { get; set; } = false;
        public static bool AllPerfect { get; set; } = false;
        public static bool BlockSave { get; set; } = true;
        public static int AudioOffsetMs { get; set; } = 0;

        // ===== [판정바] =====
        public static bool EnableJudgmentBar { get; set; } = true;
        public static bool JudgmentBarVertical { get; set; } = true;
        public static int JudgmentBarShape { get; set; } = 0;
        public static int JudgmentBarRangeShape { get; set; } = -1;
        public static string JudgmentBarSide { get; set; } = "Center";
        public static bool JudgmentBarLeft { get; private set; } = false;
        public static bool JudgmentBarRight { get; private set; } = false;

        // ===== [키뷰어] =====
        public static bool EnableKeyViewer { get; set; } = true;
        private static readonly RgbaColor DefaultPressedColor = new(0.15f, 0.75f, 0.85f, 0.85f);
        private static readonly RgbaColor DefaultNormalColor = new(0.08f, 0.08f, 0.08f, 0.65f);
        private static readonly RgbaColor DefaultGatePressedColor = new(1f, 0.25f, 0.5f, 0.9f);
        public static RgbaColor KeyViewerPressedColor { get; set; } = DefaultPressedColor;
        public static RgbaColor KeyViewerNormalColor { get; set; } = DefaultNormalColor;
        public static RgbaColor KeyViewerGatePressedColor { get; set; } = DefaultGatePressedColor;

        // ===== [노트 흔들림] =====
        public static bool NoteSway { get; set; } = false;
        public static float NoteSwayAmplitude { get; set; } = 20f;
        public static float NoteSwaySpeed { get; set; } = 0.8f;
        public static bool NoteSwayDamping { get; set; } = true;
        public static float NoteSwayDampingTime { get; set; } = 0.4f;

        // ===== [노트 속도 카오스] =====
        public static bool NoteSpeedChaos { get; set; } = false;
        public static float NoteSpeedChaosMin { get; set; } = 0.6f;
        public static float NoteSpeedChaosMax { get; set; } = 1.8f;
        public static bool NoteSpeedChaosPerLane { get; set; } = true;

        // ===== [서든 / 히든 / 페이드] =====
        public static float Sudden { get; set; } = 0f;
        public static float Hidden { get; set; } = 0f;
        public static float LaneCoverSoftness { get; set; } = 24f;
        public static bool FadeIn { get; set; } = false;
        public static float FadeInStart { get; set; } = 100f;
        public static float FadeInLength { get; set; } = 20f;
        public static bool FadeOut { get; set; } = false;
        public static float FadeOutStart { get; set; } = 20f;
        public static float FadeOutLength { get; set; } = 20f;

        public static bool AnyLaneCover => Sudden > 0f || Hidden > 0f || FadeIn || FadeOut;
        public static bool AnyNoteVisualEffect => AnyLaneCover || NoteSway || NoteSpeedChaos;

        // ===== [시네마 / BGA (배경 영상)] =====
        public static bool EnableCinema { get; set; } = true;
        public static float CinemaOpacity { get; set; } = 1.0f;
        public static int CinemaOffsetMs { get; set; } = 0;
        public static bool CinemaLoop { get; set; } = false;

        // ===== [커스텀 노트 스킨] =====
        public static bool CustomNotes { get; set; } = true;

        // ===== [커스텀 곡 마라톤] =====
        public static bool CustomMarathon { get; set; } = false;
        public static float CustomMarathonAutoNext { get; set; } = 0f;

        // ===== [진단] =====
        public static bool DebugLog { get; set; } = false;

        /// <summary>무인 점검. 게임을 켤 때만 읽는다. 켜져 있는 동안 <see cref="ApplySmokeTestValues"/>의 값이 설정 파일보다 앞선다.</summary>
        public static bool SmokeTest { get; private set; } = false;

        public static bool ShouldBlockRecord => BlockSave || AutoPlay || AllPerfect;

        private static readonly string[] ChallengeToggleKeys = { "Sudden", "Hidden", "FadeIn", "FadeOut" };

        public static void Initialize(string gameDir, Action<string> log = null)
        {
            string dir = Path.Combine(gameDir, "SaveCustomKey");
            Directory.CreateDirectory(dir);
            ConfigPath = Path.Combine(dir, "config.txt");
            _lastWriteUtc = DateTime.MinValue;
            _lastLength = -1;

            try
            {
                if (!File.Exists(ConfigPath))
                {
                    WriteConfig(DefaultTemplate);
                    log?.Invoke($"[Config] Created detailed default config at '{ConfigPath}' (v{TemplateVersion}).");
                }
                else
                {
                    MigrateIfOutdated(log);
                }

                ResetChallengeTogglesOnLaunch(log);
            }
            catch (Exception ex)
            {
                log?.Invoke($"[Config] Initialize failed: {ex.Message}");
            }

            ReloadIfChanged(log, force: true);
        }

        private static void MigrateIfOutdated(Action<string> log)
        {
            var oldMap = ModConfigParser.ParseLines(SplitLines(SongTextReader.ReadAllText(ConfigPath)));

            if (ModConfigParser.TryParseInt(oldMap, "ConfigVersion", 0, out int ver, out _) && ver >= TemplateVersion)
                return;

            string[] migrated = ModConfigParser.BuildMigratedLines(DefaultTemplate, oldMap, out int kept);
            try { File.Copy(ConfigPath, ConfigPath + ".bak", overwrite: true); } catch { }

            WriteConfig(string.Join("\r\n", migrated) + "\r\n");
            log?.Invoke($"[Config] Migrated config.txt to template v{TemplateVersion} (kept {kept} existing value(s); backup saved to config.txt.bak).");
        }

        private static void ResetChallengeTogglesOnLaunch(Action<string> log)
        {
            if (!File.Exists(ConfigPath)) return;
            string[] updated = ModConfigParser.ResetChallengeLines(SplitLines(SongTextReader.ReadAllText(ConfigPath)), ChallengeToggleKeys, out bool changed);
            if (changed)
            {
                WriteConfig(string.Join("\r\n", updated) + "\r\n");
                log?.Invoke("[Config] Reset Sudden/Hidden/FadeIn/FadeOut to 0 for this session.");
            }
        }

        public static void ReloadIfChanged(Action<string> log = null, bool force = false)
        {
            if (string.IsNullOrEmpty(ConfigPath) || !File.Exists(ConfigPath))
                return;

            try
            {
                var fi = new FileInfo(ConfigPath);
                DateTime writeUtc = fi.LastWriteTimeUtc;
                long length = fi.Length;
                if (!force && writeUtc == _lastWriteUtc && length == _lastLength)
                    return;

                ApplyText(SongTextReader.ReadAllText(ConfigPath), log, atLaunch: force);
                _lastWriteUtc = writeUtc;
                _lastLength = length;

                log?.Invoke(string.Create(CultureInfo.InvariantCulture,
                    $"[Config] Loaded: AutoPlay={AutoPlay}, AllPerfect={AllPerfect}, BlockSave={BlockSave}, AudioOffsetMs={AudioOffsetMs}, JudgmentBar={EnableJudgmentBar}(v={JudgmentBarVertical},shape={JudgmentBarShape},side={JudgmentBarSide}), KeyViewer={EnableKeyViewer}, Sway={NoteSway}, SpeedChaos={NoteSpeedChaos}({NoteSpeedChaosMin:0.##}-{NoteSpeedChaosMax:0.##},perLane={NoteSpeedChaosPerLane}), Sudden={Sudden}, Hidden={Hidden}, FadeIn={FadeIn}, FadeOut={FadeOut}, Cinema={EnableCinema}(opacity={CinemaOpacity:0.##}), CustomNotes={CustomNotes}, Marathon={CustomMarathon}(auto={CustomMarathonAutoNext:0.##}s), DebugLog={DebugLog}"));
            }
            catch (Exception ex)
            {
                log?.Invoke($"[Config] Reload failed: {ex.Message}");
            }
        }

        private static string[] SplitLines(string text) => (text ?? "").Split(LineSeparators, StringSplitOptions.None);

        // 메모는 한글이라 UTF-8 BOM 없이 임시 파일에 쓴 뒤 교체해 중단 시 파일 손상을 막는다
        private static void WriteConfig(string text)
        {
            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            string tempPath = ConfigPath + ".tmp";
            try
            {
                File.WriteAllText(tempPath, text, encoding);
                File.Move(tempPath, ConfigPath, overwrite: true);
            }
            catch
            {
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                throw;
            }
        }
    }
}
