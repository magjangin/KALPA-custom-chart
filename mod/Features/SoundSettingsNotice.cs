using System;
using System.Collections.Generic;
using System.Text;
using Il2CppKalpaCosmicSymphony;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Shows the player's sound settings for a few seconds when a play starts, and asks to change the ones that differ
    /// from the recommended values. It only reads the settings and never changes them.
    /// </summary>
    public static class SoundSettingsNotice
    {
        private const float SecondsWhenRecommended = 3.5f;
        private const float SecondsWhenDifferent = 7f;
        private const float FadeSeconds = 0.4f;

        private static readonly Color Back = Overlay.Rgba(0.05f, 0.05f, 0.08f, 0.82f);
        private static readonly Color Title = Overlay.Rgba(1f, 1f, 1f, 1f);
        private static readonly Color Normal = Overlay.Rgba(0.86f, 0.88f, 0.92f, 1f);
        private static readonly Color Good = Overlay.Rgba(0.45f, 0.95f, 0.6f, 1f);
        private static readonly Color Warn = Overlay.Rgba(1f, 0.82f, 0.25f, 1f);

        private static List<SoundSettingsCheck.Line> _lines;
        private static int _different;
        private static float _shownAt, _seconds;
        private static bool _onLeft;

        public static bool IsVisible(float now) => _lines != null && now - _shownAt < _seconds;

        public static void Hide() => _lines = null;

        public static void OnPlayStarted()
        {
            Hide();
            if (!ModConfig.SoundSettingsNotice || ModConfig.CinemaMode) return;

            try
            {
                var setting = Global.User?.UserSettingInfo;
                if (setting == null) return;

                var lines = SoundSettingsCheck.Compare(new SoundSettingsCheck.Values
                {
                    Master = SettingOptionManager.MasterVolume.Value,
                    SystemBgm = SettingOptionManager.SystemBGM.Value,
                    SystemSfx = SettingOptionManager.SystemSFX.Value,
                    PlayBgm = SettingOptionManager.PlayBGM.Value,
                    PlaySfx = SettingOptionManager.Charming.Value,
                    BackgroundSound = SettingOptionManager.IsBackgroundPlaySound,
                    PlaySfxOn = setting.PlaySE,
                    BufferIndex = (int)SettingOptionManager.BufferSizeType,
                });

                _different = SoundSettingsCheck.CountDifferent(lines);
                _seconds = _different == 0 ? SecondsWhenRecommended : SecondsWhenDifferent;
                _onLeft = setting.VerticalPanelPositionX > 0; // the lanes were moved to the right
                _shownAt = Time.time;
                _lines = lines;
                MelonLogger.Msg("[SoundSettings] " + Describe(lines));
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SoundSettings] Could not read the game's sound settings: {ex.Message}");
            }
        }

        public static void Draw(float now)
        {
            if (!IsVisible(now)) return;

            float age = now - _shownAt;
            float alpha = Overlay.Clamp01(Math.Min(age, _seconds - age) / FadeSeconds);
            float s = Math.Max(1f, Overlay.ScreenHeight / 720f);
            int font = (int)MathF.Round(15f * s);
            float pad = 14f * s, row = 23f * s, w = 310f * s;
            string footer = _different == 0
                ? "추천 설정입니다."
                : "추천 설정이 아닙니다.\nSettings → SOUND에서 노란색 항목을\n화살표 오른쪽 값으로 바꿔 주세요.";
            float footerH = (_different == 0 ? 1 : 3) * row;
            float h = pad * 2f + row * (_lines.Count + 1) + 8f * s + footerH;

            // Stay clear of the judgment bar, which sits 60 px from the screen edge.
            bool vertical = ModConfig.EnableJudgmentBar && ModConfig.JudgmentBarVertical;
            float marginLeft = vertical && !ModConfig.JudgmentBarRight ? 96f : 20f * s;
            float marginRight = vertical && ModConfig.JudgmentBarRight ? 96f : 20f * s;
            float x = _onLeft ? marginLeft : Overlay.ScreenWidth - marginRight - w;
            float y = (Overlay.ScreenHeight - h) / 2f;

            Overlay.Rect(new Box(x, y, w, h), Overlay.WithAlpha(Back, Back.a * alpha));
            float inner = w - pad * 2f;
            float top = y + pad;
            Text(new Box(x + pad, top, inner, row), "현재 사운드 설정", Title, alpha, font, TextAnchor.MiddleLeft);
            top += row;

            for (int i = 0; i < _lines.Count; i++, top += row)
            {
                var line = _lines[i];
                var color = line.IsRecommended ? Normal : Warn;
                var box = new Box(x + pad, top, inner, row);
                Text(box, line.Name, color, alpha, font, TextAnchor.MiddleLeft);
                Text(box, line.IsRecommended ? line.Current : $"{line.Current} → {line.Recommended}", color, alpha, font, TextAnchor.MiddleRight);
            }

            Text(new Box(x + pad, top + 8f * s, inner, footerH), footer, _different == 0 ? Good : Warn, alpha, font, TextAnchor.UpperLeft);
        }

        private static void Text(Box b, string text, Color color, float alpha, int font, TextAnchor anchor)
            => Overlay.Label(b, text, Overlay.WithAlpha(color, color.a * alpha), font, anchor, outline: false, korean: true);

        private static string Describe(List<SoundSettingsCheck.Line> lines)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(lines[i].Name).Append('=').Append(lines[i].Current);
                if (!lines[i].IsRecommended) sb.Append("(추천 ").Append(lines[i].Recommended).Append(')');
            }
            return sb.ToString();
        }
    }
}
