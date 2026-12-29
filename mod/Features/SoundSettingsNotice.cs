using System;
using Il2CppKalpaCosmicSymphony;
using MelonLoader;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Writes the player's sound settings to the log when a play starts, and asks to change the ones that differ
    /// from the recommended values. Log only, nothing on screen. It reads the settings and never changes them.
    /// </summary>
    public static class SoundSettingsNotice
    {
        public static void OnPlayStarted()
        {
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

                MelonLogger.Msg("[SoundSettings] " + SoundSettingsCheck.Describe(lines));
                string request = SoundSettingsCheck.Request(lines);
                if (request != null)
                    MelonLogger.Warning("[SoundSettings] " + request);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SoundSettings] Could not read the game's sound settings: {ex.Message}");
            }
        }
    }
}
