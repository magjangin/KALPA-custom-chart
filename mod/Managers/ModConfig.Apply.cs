using System;
using System.Collections.Generic;

namespace KalpaCustomChartMod.Managers
{
    public static partial class ModConfig
    {
        /// <summary>설정 글 전체를 적용한다. 적지 않은 항목은 기본값으로 돌아간다.</summary>
        public static void ApplyText(string text, Action<string> log = null, bool atLaunch = false)
        {
            var map = ModConfigParser.ParseLines(SplitLines(text));
            ApplyPlay(map, log);
            ApplyJudgmentBar(map, log);
            ApplyKeyViewer(map, log);
            ApplyNoteMotion(map, log);
            ApplyLaneCover(map, log);
            ApplyExtras(map, log);
            if (atLaunch) SmokeTest = ReadBool(map, "SmokeTest", false, log);
            if (SmokeTest) ApplySmokeTestValues();
        }

        /// <summary>점검은 늘 같은 조건으로 돈다. 메모리에서만 바꾸고 설정 파일은 그대로 둔다.</summary>
        private static void ApplySmokeTestValues()
        {
            AutoPlay = true;
            AllPerfect = false;
            BlockSave = true;
            AudioOffsetMs = 0;
            CustomMarathon = false;
        }

        private static void ApplyPlay(IReadOnlyDictionary<string, string> map, Action<string> log)
        {
            AutoPlay = ReadBool(map, "AutoPlay", false, log);
            AllPerfect = ReadBool(map, "AllPerfect", false, log);
            BlockSave = ReadBool(map, "BlockSave", true, log);
            AudioOffsetMs = ReadInt(map, "AudioOffsetMs", 0, log);
            DebugLog = ReadBool(map, "DebugLog", false, log);
        }

        private static void ApplyJudgmentBar(IReadOnlyDictionary<string, string> map, Action<string> log)
        {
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
        }

        private static void ApplyKeyViewer(IReadOnlyDictionary<string, string> map, Action<string> log)
        {
            EnableKeyViewer = ReadBool(map, "EnableKeyViewer", true, log);
            KeyViewerPressedColor = ReadColor(map, "KeyViewerPressedColor", DefaultPressedColor, log);
            KeyViewerNormalColor = ReadColor(map, "KeyViewerNormalColor", DefaultNormalColor, log);
            KeyViewerGatePressedColor = ReadColor(map, "KeyViewerGatePressedColor", DefaultGatePressedColor, log);
        }

        private static void ApplyNoteMotion(IReadOnlyDictionary<string, string> map, Action<string> log)
        {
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
        }

        private static void ApplyLaneCover(IReadOnlyDictionary<string, string> map, Action<string> log)
        {
            Sudden = Math.Clamp(ReadFloat(map, "Sudden", 0f, log), 0f, 90f);
            Hidden = Math.Clamp(ReadFloat(map, "Hidden", 0f, log), 0f, 90f);
            LaneCoverSoftness = Math.Max(0f, ReadFloat(map, "LaneCoverSoftness", 24f, log));
            FadeIn = ReadBool(map, "FadeIn", false, log);
            FadeInStart = Math.Clamp(ReadFloat(map, "FadeInStart", 100f, log), 0f, 100f);
            FadeInLength = Math.Clamp(ReadFloat(map, "FadeInLength", 20f, log), 0.1f, 100f);
            FadeOut = ReadBool(map, "FadeOut", false, log);
            FadeOutStart = Math.Clamp(ReadFloat(map, "FadeOutStart", 20f, log), 0f, 100f);
            FadeOutLength = Math.Clamp(ReadFloat(map, "FadeOutLength", 20f, log), 0.1f, 100f);
        }

        private static void ApplyExtras(IReadOnlyDictionary<string, string> map, Action<string> log)
        {
            EnableCinema = ReadBool(map, "EnableCinema", true, log);
            CinemaOpacity = Math.Clamp(ReadFloat(map, "CinemaOpacity", 1.0f, log), 0f, 1f);
            CinemaOffsetMs = ReadInt(map, "CinemaOffsetMs", 0, log);
            CinemaLoop = ReadBool(map, "CinemaLoop", false, log);

            CustomNotes = ReadBool(map, "CustomNotes", true, log);

            CustomMarathon = ReadBool(map, "CustomMarathon", false, log);
            CustomMarathonAutoNext = Math.Clamp(ReadFloat(map, "CustomMarathonAutoNext", 0f, log), 0f, 3600f);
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

        private static RgbaColor ReadColor(IReadOnlyDictionary<string, string> map, string key, RgbaColor def, Action<string> log)
        {
            if (!map.TryGetValue(key, out string raw) || string.IsNullOrWhiteSpace(raw))
                return def;

            if (ModConfigParser.TryParseRgba(raw, out var c))
                return new RgbaColor(c.R, c.G, c.B, c.A);

            log?.Invoke($"[Config] Warning: {key}='{raw}' 색상을 해석할 수 없어 기본값을 유지합니다.");
            return def;
        }
    }
}
