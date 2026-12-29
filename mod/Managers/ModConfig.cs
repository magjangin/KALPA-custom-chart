using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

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
    public static class ModConfig
    {
        public const int TemplateVersion = 5;

        public static string ConfigPath { get; private set; } = "";
        private static DateTime _lastWriteUtc = DateTime.MinValue;
        private static long _lastLength = -1;

        // ===== [플레이] =====
        public static bool AutoPlay { get; set; } = false;
        public static bool AllPerfect { get; set; } = false;
        public static bool BlockSave { get; set; } = true;
        public static int AudioOffsetMs { get; set; } = 0;
        public static float BgmVolumeDb { get; set; } = 0f;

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
        public static RgbaColor KeyViewerPressedColor { get; set; } = new(0.15f, 0.75f, 0.85f, 0.85f);
        public static RgbaColor KeyViewerNormalColor { get; set; } = new(0.08f, 0.08f, 0.08f, 0.65f);
        public static RgbaColor KeyViewerGatePressedColor { get; set; } = new(1f, 0.25f, 0.5f, 0.9f);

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
        public static bool CinemaMode { get; set; } = false;
        public static float CinemaGearOpacity { get; set; } = 0.0f;

        // ===== [커스텀 노트 스킨] =====
        public static bool CustomNotes { get; set; } = true;

        // ===== [커스텀 곡 마라톤] =====
        public static bool CustomMarathon { get; set; } = false;
        public static float CustomMarathonAutoNext { get; set; } = 0f;

        // ===== [진단] =====
        public static bool DebugLog { get; set; } = false;

        public static bool ShouldBlockRecord => BlockSave || AutoPlay || AllPerfect || CinemaMode;

        private static readonly string[] ChallengeToggleKeys = { "Sudden", "Hidden", "FadeIn", "FadeOut" };

        public const string DefaultTemplate =
@"# KALPA Custom Chart Mod 설정 파일 (SaveCustomKey/config.txt)
# Sixtar Gate: STARTRAIL / PIU RISE / DEFLATE 통합 규격과 호환됩니다.
# 저장하면 게임을 다시 켜지 않아도 다음 곡 진입 시 자동으로 반영됩니다.
# 켜기/끄기(불리언) 값:
#   참(켜짐): 1, true, t, on, yes, y, enable, enabled, 켜짐, 켜기, 사용, 활성화, 참, 트루
#   거짓(꺼짐): 0, false, f, off, no, n, disable, disabled, 꺼짐, 끄기, 미사용, 비활성화, 거짓, 폴스
# # 또는 // 로 시작하는 줄은 주석입니다. 값 뒤에 한 칸 띄우고 # 또는 // 메모를 붙일 수도 있습니다.

# 설정 파일 형식 버전 (모드가 자동 관리합니다. 임의로 바꾸지 마세요)
ConfigVersion=5

# ===== [플레이] =====

# 오토 플레이 - 일반 플레이에서만 적용, 고스트·멀티 플레이에서는 무시 (1 = 켜짐, 0 = 꺼짐)
AutoPlay=0

# 올 퍼펙트 판정 조작 - 모든 히트 판정을 최고 판정(PERFECT)으로 처리, 일반 플레이에서만 적용 (1 = 켜짐, 0 = 꺼짐)
AllPerfect=0

# 기록 저장 및 서버 업로드 차단 (1 = 차단, 0 = 허용)
# 참고: 커스텀 곡이거나 AutoPlay / AllPerfect / CinemaMode가 켜져 있으면 항상 차단됩니다.
BlockSave=1

# 커스텀 곡 오디오·채보 싱크 오프셋 (ms, 정수). 예: -25 또는 30
AudioOffsetMs=0

# 플레이 중 음악(BGM)만 키우거나 줄이기 (dB, 소수 가능, -60 ~ 6, 0 = 게임 설정 그대로)
# 타격음·메뉴 음악·곡 미리듣기는 그대로이고, 공식 곡과 커스텀 곡에 모두 적용됩니다.
# 예: -1 = 아주 조금 작게, -3 = 확실히 작게, -6 = 많이 작게. 0보다 크게 하면 소리가 찢어질 수 있습니다.
BgmVolumeDb=0

# ===== [판정바] =====

# 실시간 판정바 표시 (1 = 켜짐, 0 = 꺼짐)
EnableJudgmentBar=1

# 판정바 방향 (1 = 세로, 0 = 가로)
JudgmentBarVertical=1

# 판정바 모양 (0 = 사각 바, 1 = 알약 캡슐, 2 = 삼각/다이아몬드)
JudgmentBarShape=0

# 판정바 안쪽 범위 박스 모양 (-1 = 판정바 모양 따라감, 0 = 사각, 1 = 알약, 2 = 삼각)
JudgmentBarRangeShape=-1

# 판정바 위치 (Left = 화면 왼쪽, Right = 화면 오른쪽, Center = 기본 위치)
# 기본 위치는 세로 판정바는 왼쪽, 가로 판정바는 화면 정중앙입니다.
JudgmentBarSide=Center

# ===== [키뷰어] =====

# 실시간 키뷰어 표시 (1 = 켜짐, 0 = 꺼짐)
EnableKeyViewer=1

# 키를 눌렀을 때 색 (일반 레인 키)
# 형식: #RRGGBB, #RRGGBBAA, R,G,B,A, 색 이름 (시안, 마젠타, 노랑, 빨강, 파랑, 초록, 흰색, 검정, 주황, 보라, 분홍, 하늘, 민트)
KeyViewerPressedColor=#26BFD9D9

# 누르지 않았을 때 색
KeyViewerNormalColor=#141414A6

# 5K 가운데 키(3번 레인)를 눌렀을 때 색
KeyViewerGatePressedColor=#FF4081E6

# ===== [노트 흔들림] =====
# [챌린지] 노트가 좌우로 흔들리며 내려옵니다. 판정에는 영향이 없습니다.

# 노트 흔들림 (1 = 켜짐, 0 = 꺼짐)
NoteSway=0

# 흔들림 폭 (픽셀, 기본값 20)
NoteSwayAmplitude=20

# 흔들림 속도 (Hz, 초당 왕복 횟수, 기본값 0.8)
NoteSwaySpeed=0.8

# 판정선 근처에서 흔들림 감쇠 (1 = 켜짐, 0 = 꺼짐)
NoteSwayDamping=1

# 감쇠 시작 시간 (초, 판정선 도달 전 몇 초부터 서서히 원래 위치로 정렬, 기본값 0.4)
NoteSwayDampingTime=0.4

# ===== [노트 속도 카오스] =====
# [챌린지] 노트마다 낙하 속도가 제각각이라 서로 추월합니다. 판정에는 영향이 없습니다.

# 속도 카오스 (1 = 켜짐, 0 = 꺼짐)
NoteSpeedChaos=0

# 속도 배율 최솟값 (1 = 원래 속도)
NoteSpeedChaosMin=0.6

# 속도 배율 최댓값
NoteSpeedChaosMax=1.8

# 1 = 레인마다 속도가 다름(같은 레인 안에서는 순서 유지), 0 = 노트마다 다름(완전 카오스)
NoteSpeedChaosPerLane=1

# ===== [서든 / 히든] =====
# [챌린지] 레인 위쪽(서든) 또는 판정선 쪽(히든)을 가립니다. 판정선 = 0%, 노트가 나오는 끝 = 100% 기준.
# Sudden / Hidden은 게임을 켤 때마다 0(끔)으로 돌아갑니다. 게임 실행 후 값을 올리면 다음 곡부터 적용됩니다.

# 서든: 위쪽을 가릴 비율 (%, 0 = 끔, 최대 90)
Sudden=0

# 히든: 판정선 쪽을 가릴 비율 (%, 0 = 끔, 최대 90)
Hidden=0

# 가린 경계를 살짝 흐리는 폭 (픽셀, 0 = 칼같이 자름)
LaneCoverSoftness=24

# ===== [페이드 인 / 페이드 아웃] =====
# [챌린지] 노트가 서서히 나타나거나(페이드 인) 서서히 사라집니다(페이드 아웃).
# 위치·길이는 판정선 = 0%, 노트가 나오는 끝 = 100% 기준입니다.
# FadeIn / FadeOut은 게임을 켤 때마다 0(끔)으로 돌아갑니다. 위치와 길이는 유지됩니다.

# 페이드 인: 내려오는 노트가 서서히 나타남 (1 = 켜짐, 0 = 꺼짐)
FadeIn=0

# 나타나기 시작하는 위치 (%). 100 = 화면 끝에서부터, 60 = 레인 60% 높이에서부터
FadeInStart=100

# 이 길이(%)만큼 내려오는 동안 투명 → 불투명. 예: 시작 100, 길이 20 → 80% 높이부터 완전히 보임
FadeInLength=20

# 페이드 아웃: 판정선에 다가가는 노트가 서서히 사라짐 (1 = 켜짐, 0 = 꺼짐)
FadeOut=0

# 사라지기 시작하는 위치 (%). 예: 40 = 레인 40% 높이부터 흐려지기 시작
FadeOutStart=20

# 이 길이(%)만큼 내려오는 동안 불투명 → 투명. 예: 시작 20, 길이 20 → 판정선에서 완전히 사라짐
FadeOutLength=20

# ===== [시네마 / BGA (배경 영상)] =====

# 커스텀 곡 배경 영상(시네마/BGA) 재생 (1 = 켜짐, 0 = 꺼짐)
# hwa\<곡 폴더>\ 안에 .mp4 / .webm / .mov / .m4v 파일이 있으면 인게임 배경으로 자동 재생합니다.
# 우선순위: cinema / bga / video / mv / pv / bg / movie 이름 우선, 없으면 폴더 내 가장 큰 영상 파일
EnableCinema=1

# 배경 영상 불투명도 / 밝기 (0.0 ~ 1.0, 기본값 1.0)
CinemaOpacity=1.0

# 배경 영상 싱크 오프셋 (ms, 정수). 양수(+)면 영상이 앞서고, 음수(-)면 늦게 시작합니다.
CinemaOffsetMs=0

# 배경 영상 반복 재생 (1 = 영상이 곡보다 짧을 때 반복, 0 = 한 번만 재생)
CinemaLoop=0

# 시네마 감상 모드 (1 = 켜짐, 0 = 꺼짐)
# 켜면 자동으로 오토 플레이가 활성화되고, HP바·상단 텍스트 UI를 숨기며 아래 CinemaGearOpacity로 기어 투명도를 조절합니다.
CinemaMode=0

# 시네마 감상 모드(CinemaMode=1)일 때 노트 기어 패널 불투명도 (0.0 = 완전 숨김 ~ 1.0 = 그대로 표시)
CinemaGearOpacity=0.0

# ===== [커스텀 노트 스킨] =====

# 게임 폴더 CustomNotes 폴더의 PNG로 노트 모양을 바꿈 (1 = 켜짐, 0 = 꺼짐)
# 지원 파일명: Note.png / Short.png / Long.png / Head.png / Hold.png / Body.png / Tail.png / Odd.png / Even.png
# (Sixtar Gate 호환용 Blue.png / Red.png / Gate.png / BlueHold.png / RedHold.png 등도 폴백으로 인식)
CustomNotes=1

# ===== [커스텀 곡 마라톤] =====

# 마라톤 (1 = 켜짐, 0 = 꺼짐). 커스텀 곡 하나를 시작하면 결과창에서 목록으로 나갈 때(Enter 등) 아직 안 친 다음 커스텀 곡이 바로 시작됩니다.
# 모든 커스텀 곡을 한 번씩 돌면 목록으로 돌아갑니다. 고른 곡이 1번, 나머지는 매번 무작위(같은 곡은 다시 안 나옴).
# 결과창에서 Esc = 마라톤 그만하고 목록으로
CustomMarathon=0

# 결과창에서 몇 초 뒤 자동으로 다음 곡으로 넘어갈지 (0 = 수동으로 결과창을 나갈 때만)
CustomMarathonAutoNext=0

# ===== [진단] =====

# 상세 디버그 로그를 MelonLoader 콘솔/로그에 출력 (1 = 켜짐, 0 = 꺼짐)
DebugLog=0
";

        public static void Initialize(string gameDir, Action<string> log = null)
        {
            string dir = Path.Combine(gameDir, "SaveCustomKey");
            Directory.CreateDirectory(dir);
            ConfigPath = Path.Combine(dir, "config.txt");

            try
            {
                if (!File.Exists(ConfigPath))
                {
                    File.WriteAllText(ConfigPath, DefaultTemplate, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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
            string rawText = ReadFileShared(ConfigPath);
            string[] oldLines = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            var oldMap = ModConfigParser.ParseLines(oldLines);

            if (ModConfigParser.TryParseInt(oldMap, "ConfigVersion", 0, out int ver, out _) && ver >= TemplateVersion)
                return;

            string[] migrated = ModConfigParser.BuildMigratedLines(DefaultTemplate, oldMap, out int kept);
            try { File.Copy(ConfigPath, ConfigPath + ".bak", overwrite: true); } catch { }

            File.WriteAllText(ConfigPath, string.Join("\r\n", migrated) + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            log?.Invoke($"[Config] Migrated config.txt to template v{TemplateVersion} (kept {kept} existing value(s); backup saved to config.txt.bak).");
        }

        private static void ResetChallengeTogglesOnLaunch(Action<string> log)
        {
            if (!File.Exists(ConfigPath)) return;
            string rawText = ReadFileShared(ConfigPath);
            string[] lines = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            string[] updated = ModConfigParser.ResetChallengeLines(lines, ChallengeToggleKeys, out bool changed);
            if (changed)
            {
                File.WriteAllText(ConfigPath, string.Join("\r\n", updated) + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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

                string text = ReadFileShared(ConfigPath);
                ApplyText(text, log);
                _lastWriteUtc = writeUtc;
                _lastLength = length;

                log?.Invoke(string.Create(CultureInfo.InvariantCulture,
                    $"[Config] Loaded: AutoPlay={AutoPlay}, AllPerfect={AllPerfect}, BlockSave={BlockSave}, AudioOffsetMs={AudioOffsetMs}, BgmVolumeDb={BgmVolumeDb:0.##}, JudgmentBar={EnableJudgmentBar}(v={JudgmentBarVertical},shape={JudgmentBarShape},side={JudgmentBarSide}), KeyViewer={EnableKeyViewer}, Sway={NoteSway}, SpeedChaos={NoteSpeedChaos}({NoteSpeedChaosMin:0.##}-{NoteSpeedChaosMax:0.##},perLane={NoteSpeedChaosPerLane}), Sudden={Sudden}, Hidden={Hidden}, FadeIn={FadeIn}, FadeOut={FadeOut}, Cinema={EnableCinema}(opacity={CinemaOpacity:0.##},mode={CinemaMode}), CustomNotes={CustomNotes}, Marathon={CustomMarathon}(auto={CustomMarathonAutoNext:0.##}s), DebugLog={DebugLog}"));
            }
            catch (Exception ex)
            {
                log?.Invoke($"[Config] Reload failed: {ex.Message}");
            }
        }

        public static void ApplyText(string text, Action<string> log = null)
        {
            AutoPlay = false;
            AllPerfect = false;
            BlockSave = true;
            AudioOffsetMs = 0;
            BgmVolumeDb = 0f;

            EnableJudgmentBar = true;
            JudgmentBarVertical = true;
            JudgmentBarShape = 0;
            JudgmentBarRangeShape = -1;
            JudgmentBarSide = "Center";
            JudgmentBarLeft = false;
            JudgmentBarRight = false;

            EnableKeyViewer = true;
            KeyViewerPressedColor = new(0.15f, 0.75f, 0.85f, 0.85f);
            KeyViewerNormalColor = new(0.08f, 0.08f, 0.08f, 0.65f);
            KeyViewerGatePressedColor = new(1f, 0.25f, 0.5f, 0.9f);

            NoteSway = false;
            NoteSwayAmplitude = 20f;
            NoteSwaySpeed = 0.8f;
            NoteSwayDamping = true;
            NoteSwayDampingTime = 0.4f;

            NoteSpeedChaos = false;
            NoteSpeedChaosMin = 0.6f;
            NoteSpeedChaosMax = 1.8f;
            NoteSpeedChaosPerLane = true;

            Sudden = 0f;
            Hidden = 0f;
            LaneCoverSoftness = 24f;
            FadeIn = false;
            FadeInStart = 100f;
            FadeInLength = 20f;
            FadeOut = false;
            FadeOutStart = 20f;
            FadeOutLength = 20f;

            EnableCinema = true;
            CinemaOpacity = 1.0f;
            CinemaOffsetMs = 0;
            CinemaLoop = false;
            CinemaMode = false;
            CinemaGearOpacity = 0.0f;

            CustomNotes = true;

            CustomMarathon = false;
            CustomMarathonAutoNext = 0f;

            DebugLog = false;

            if (string.IsNullOrWhiteSpace(text))
                return;

            string[] lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            var map = ModConfigParser.ParseLines(lines);

            AutoPlay = ReadBool(map, "AutoPlay", false, log);
            AllPerfect = ReadBool(map, "AllPerfect", false, log);
            BlockSave = ReadBool(map, "BlockSave", true, log);
            AudioOffsetMs = ReadInt(map, "AudioOffsetMs", 0, log);
            BgmVolumeDb = ReadDecibels(map, "BgmVolumeDb", 0f, log);

            EnableJudgmentBar = ReadBool(map, "EnableJudgmentBar", true, log);
            JudgmentBarVertical = ReadBool(map, "JudgmentBarVertical", true, log);
            JudgmentBarShape = Math.Clamp(ReadInt(map, "JudgmentBarShape", 0, log), 0, 2);
            JudgmentBarRangeShape = Math.Clamp(ReadInt(map, "JudgmentBarRangeShape", -1, log), -1, 2);
            JudgmentBarSide = map.TryGetValue("JudgmentBarSide", out var side) && !string.IsNullOrWhiteSpace(side) ? side.Trim() : "Center";
            JudgmentBarLeft = JudgmentBarSide.Equals("Left", StringComparison.OrdinalIgnoreCase);
            JudgmentBarRight = JudgmentBarSide.Equals("Right", StringComparison.OrdinalIgnoreCase);
            if (!JudgmentBarLeft && !JudgmentBarRight && !JudgmentBarSide.Equals("Center", StringComparison.OrdinalIgnoreCase))
            {
                log?.Invoke($"[Config] Warning: JudgmentBarSide='{JudgmentBarSide}'는 Left/Right/Center가 아니라 Center로 적용합니다.");
                JudgmentBarSide = "Center";
            }

            EnableKeyViewer = ReadBool(map, "EnableKeyViewer", true, log);
            KeyViewerPressedColor = ReadColor(map, "KeyViewerPressedColor", KeyViewerPressedColor, log);
            KeyViewerNormalColor = ReadColor(map, "KeyViewerNormalColor", KeyViewerNormalColor, log);
            KeyViewerGatePressedColor = ReadColor(map, "KeyViewerGatePressedColor", KeyViewerGatePressedColor, log);

            NoteSway = ReadBool(map, "NoteSway", false, log);
            NoteSwayAmplitude = Math.Clamp(ReadFloat(map, "NoteSwayAmplitude", 20f, log), 0f, 300f);
            NoteSwaySpeed = Math.Clamp(ReadFloat(map, "NoteSwaySpeed", 0.8f, log), 0.05f, 10f);
            NoteSwayDamping = ReadBool(map, "NoteSwayDamping", true, log);
            NoteSwayDampingTime = Math.Clamp(ReadFloat(map, "NoteSwayDampingTime", 0.4f, log), 0.01f, 5f);

            NoteSpeedChaos = ReadBool(map, "NoteSpeedChaos", false, log);
            NoteSpeedChaosMin = Math.Clamp(ReadFloat(map, "NoteSpeedChaosMin", 0.6f, log), 0.1f, 10f);
            NoteSpeedChaosMax = Math.Clamp(ReadFloat(map, "NoteSpeedChaosMax", 1.8f, log), 0.1f, 10f);
            if (NoteSpeedChaosMax < NoteSpeedChaosMin)
                (NoteSpeedChaosMin, NoteSpeedChaosMax) = (NoteSpeedChaosMax, NoteSpeedChaosMin);
            NoteSpeedChaosPerLane = ReadBool(map, "NoteSpeedChaosPerLane", true, log);

            Sudden = Math.Clamp(ReadFloat(map, "Sudden", 0f, log), 0f, 90f);
            Hidden = Math.Clamp(ReadFloat(map, "Hidden", 0f, log), 0f, 90f);
            LaneCoverSoftness = Math.Max(0f, ReadFloat(map, "LaneCoverSoftness", 24f, log));
            FadeIn = ReadBool(map, "FadeIn", false, log);
            FadeInStart = Math.Clamp(ReadFloat(map, "FadeInStart", 100f, log), 0f, 100f);
            FadeInLength = Math.Clamp(ReadFloat(map, "FadeInLength", 20f, log), 0.1f, 100f);
            FadeOut = ReadBool(map, "FadeOut", false, log);
            FadeOutStart = Math.Clamp(ReadFloat(map, "FadeOutStart", 20f, log), 0f, 100f);
            FadeOutLength = Math.Clamp(ReadFloat(map, "FadeOutLength", 20f, log), 0.1f, 100f);

            EnableCinema = ReadBool(map, "EnableCinema", true, log);
            CinemaOpacity = Math.Clamp(ReadFloat(map, "CinemaOpacity", 1.0f, log), 0f, 1f);
            CinemaOffsetMs = ReadInt(map, "CinemaOffsetMs", 0, log);
            CinemaLoop = ReadBool(map, "CinemaLoop", false, log);
            CinemaMode = ReadBool(map, "CinemaMode", false, log);
            CinemaGearOpacity = Math.Clamp(ReadFloat(map, "CinemaGearOpacity", 0.0f, log), 0f, 1f);

            CustomNotes = ReadBool(map, "CustomNotes", true, log);

            CustomMarathon = ReadBool(map, "CustomMarathon", false, log);
            CustomMarathonAutoNext = Math.Clamp(ReadFloat(map, "CustomMarathonAutoNext", 0f, log), 0f, 3600f);

            DebugLog = ReadBool(map, "DebugLog", false, log);
        }

        private static bool ReadBool(IReadOnlyDictionary<string, string> map, string key, bool def, Action<string> log)
        {
            if (ModConfigParser.TryParseBool(map, key, def, out bool value, out string bad))
                return value;

            log?.Invoke($"[Config] Warning: {key}='{bad}' 값을 불리언으로 해석할 수 없어 기본값({def})을 사용합니다.");
            return def;
        }

        private static int ReadInt(IReadOnlyDictionary<string, string> map, string key, int def, Action<string> log)
        {
            if (ModConfigParser.TryParseInt(map, key, def, out int value, out string bad))
                return value;

            log?.Invoke($"[Config] Warning: {key}='{bad}' 값을 정수로 해석할 수 없어 기본값({def})을 사용합니다.");
            return def;
        }

        private static float ReadFloat(IReadOnlyDictionary<string, string> map, string key, float def, Action<string> log)
        {
            if (ModConfigParser.TryParseFloat(map, key, def, out float value, out string bad))
                return value;

            log?.Invoke($"[Config] Warning: {key}='{bad}' 값을 실수로 해석할 수 없어 기본값({def})을 사용합니다.");
            return def;
        }

        private static float ReadDecibels(IReadOnlyDictionary<string, string> map, string key, float def, Action<string> log)
        {
            if (ModConfigParser.TryParseDecibels(map, key, def, out float value, out string bad))
                return Math.Clamp(value, ModConfigParser.MinDecibels, ModConfigParser.MaxDecibels);

            log?.Invoke($"[Config] Warning: {key}='{bad}' 값을 dB 숫자로 해석할 수 없어 기본값({def})을 사용합니다.");
            return def;
        }

        private static RgbaColor ReadColor(IReadOnlyDictionary<string, string> map, string key, RgbaColor def, Action<string> log)
        {
            if (!map.TryGetValue(key, out string raw) || string.IsNullOrWhiteSpace(raw))
                return def;

            if (ModConfigParser.TryParseRgba(raw, out var c))
                return new RgbaColor(c.R, c.G, c.B, c.A);

            log?.Invoke($"[Config] Warning: {key}='{raw}' 색상을 해석할 수 없어 기본값을 유지합니다.");
            return def;
        }

        private static string ReadFileShared(string path)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return sr.ReadToEnd();
        }
    }
}
