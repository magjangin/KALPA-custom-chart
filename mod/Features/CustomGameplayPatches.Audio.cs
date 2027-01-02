using System;
using HarmonyLib;
using Il2CppGameBase;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.Api;
using Il2CppKalpaCosmicSymphony.Models;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using MelonLoader;

namespace KalpaCustomChartMod.Features
{
    /// <summary>곡 음원 재생: 커스텀 곡은 FMOD 이벤트가 비어 있으므로, 게임이 그 이벤트에 묻는 길이·위치·상태를 우리 음원으로 답하고 멈춤·재개를 함께 따라간다.</summary>
    public static partial class CustomGameplayPatches
    {
        /// <summary>커스텀 곡의 소리 이름. FMOD 뱅크에 없으므로 게임이 찾지 않게 한다.</summary>
        private static bool IsCustomSound(string key) => key != null && key.Contains(HwaSongEntry.CustomPrefix, StringComparison.OrdinalIgnoreCase);

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.LoadBank))]
        private static class Patch_SoundManager_LoadBank
        {
            private static bool Prefix(string key) => !IsCustomSound(key);
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.UnloadBank))]
        private static class Patch_SoundManager_UnloadBank
        {
            private static bool Prefix(string key) => !IsCustomSound(key);
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.GetSfx))]
        private static class Patch_SoundManager_GetSfx
        {
            private static bool Prefix(string soundName, ref Il2CppFMOD.Studio.EventInstance __result)
            {
                if (!IsCustomSound(soundName)) return true;
                __result = default;
                return false;
            }
        }

        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventDescription), nameof(Il2CppFMOD.Studio.EventDescription.getLength))]
        private static class Patch_EventDescription_GetLength
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventDescription __instance, out int length, ref Il2CppFMOD.RESULT __result)
            {
                length = 0;
                if (!IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                length = CustomAudioManager.BgmLengthMs > 0 ? (int)CustomAudioManager.BgmLengthMs : 180000;
                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventInstance), nameof(Il2CppFMOD.Studio.EventInstance.getPlaybackState))]
        private static class Patch_EventInstance_GetPlaybackState
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventInstance __instance, out Il2CppFMOD.Studio.PLAYBACK_STATE state, ref Il2CppFMOD.RESULT __result)
            {
                state = Il2CppFMOD.Studio.PLAYBACK_STATE.STOPPED;
                if (!IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                state = CustomAudioManager.IsBgmPlaying()
                    ? Il2CppFMOD.Studio.PLAYBACK_STATE.PLAYING
                    : Il2CppFMOD.Studio.PLAYBACK_STATE.STOPPED;
                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventInstance), nameof(Il2CppFMOD.Studio.EventInstance.getTimelinePosition))]
        private static class Patch_EventInstance_GetTimelinePosition
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventInstance __instance, out int position, ref Il2CppFMOD.RESULT __result)
            {
                position = 0;
                if (!IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                if (!CustomAudioManager.IsBgmChannelActive && CustomAudioManager.IsBgmLoaded && !CustomAudioManager.IsBgmPaused)
                    CustomAudioManager.PlayBgm(false);

                position = CustomAudioManager.TryGetBgmPositionMs(out int posMs) ? Math.Max(1, posMs) : 1;

                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        /// <summary>
        /// The game stops its music with setPitch(0) (pause, game over, leaving) and starts it again with setPitch(1), which on resume
        /// comes after the 3 s rewind. A custom song's event handle is empty, so the same calls drive our music and video here.
        /// </summary>
        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventInstance), nameof(Il2CppFMOD.Studio.EventInstance.setPitch))]
        private static class Patch_EventInstance_SetPitch
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventInstance __instance, float pitch, ref Il2CppFMOD.RESULT __result)
            {
                if (!PlayState.IsPlaying || !IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                // Other empty handles (a missing sound effect) also get pitch 1: they must not start the music while the game is stopped.
                if (pitch <= 0f)
                    SetCustomPlaybackPaused(true);
                else if (CustomAudioManager.IsBgmPaused && !PlayState.IsPaused && !PlayState.IsRewinding)
                    SetCustomPlaybackPaused(false);

                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        private static void SetCustomPlaybackPaused(bool paused)
        {
            if (CustomAudioManager.IsBgmChannelActive)
                CustomAudioManager.SetBgmPaused(paused);

            if (CustomCinema.IsActive)
                CustomCinema.SetPaused(paused);
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Play))]
        private static class Patch_NotePanelLogic_Play
        {
            private static void Postfix(bool isResume)
            {
                if (isResume) return; // the setPitch(1) that follows starts the music again

                SoundSettingsNotice.OnPlayStarted();

                if (IsActiveCustomPlay && CustomAudioManager.IsBgmLoaded && !CustomAudioManager.IsBgmChannelActive)
                    CustomAudioManager.PlayBgm(false);

                if (CustomCinema.IsActive)
                    CustomCinema.Play(false);
            }
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.PauseGame))]
        private static class Patch_NotePanelLogic_PauseGame
        {
            private static void Postfix()
            {
                SetCustomPlaybackPaused(true);
                PlayState.ReleaseAllLanes(); // a key let go while paused sends no event
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.SetPause))]
        private static class Patch_SceneGamePlay_SetPause
        {
            // Pausing only: Patch_EventInstance_SetPitch starts the music again.
            private static void Postfix(bool pause)
            {
                if (pause) SetCustomPlaybackPaused(true);
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.SetBgmPause))]
        private static class Patch_SoundManager_SetBgmPause
        {
            private static void Postfix(bool __0)
            {
                if (!_suppressStopPreview)
                    SetCustomPlaybackPaused(__0);
            }
        }

        /// <summary>
        /// The game's own sync runs for custom songs too: it reads the position through EventInstance.getTimelinePosition, which is
        /// patched above. Do not recompute playTime here - its type and the correction formula change with game updates.
        /// </summary>
        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.SetPlayTimeFromAudioSync))]
        private static class Patch_NotePanelLogic_AudioSync
        {
            private static bool Prefix()
            {
                if (!IsActiveCustomPlay || !CustomAudioManager.IsBgmChannelActive)
                    return true;

                // Once the music has ended the patched position reads 1 ms and the game would rewind the chart: let playTime run on.
                if (!CustomAudioManager.TryGetBgmPositionMs(out int posMs))
                    return false;

                if (CustomCinema.IsActive)
                    CustomCinema.SyncWithAudioTime(posMs);
                return true;
            }
        }
    }
}
