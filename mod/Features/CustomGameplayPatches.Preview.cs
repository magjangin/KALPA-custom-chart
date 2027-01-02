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
    /// <summary>곡 선택 화면의 미리듣기. 공식 미리듣기·메뉴 BGM과 겹치지 않게 한다.</summary>
    public static partial class CustomGameplayPatches
    {
        private static bool _suppressStopPreview;

        private static void StopAllOfficialFmodPreviewsAndBgm()
        {
            _suppressStopPreview = true;
            try
            {
                SoundManager.StopPreview(true);
                SoundManager.SetBgmPause(true);

                var sm = SoundManager.singleton;
                if (sm != null)
                {
                    try { sm.bgm.stop(Il2CppFMOD.Studio.STOP_MODE.IMMEDIATE); } catch { }
                    var previews = sm.preview;
                    if (previews != null)
                    {
                        for (int i = 0; i < previews.Length; i++)
                        {
                            try { previews[i].stop(Il2CppFMOD.Studio.STOP_MODE.IMMEDIATE); } catch { }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                _suppressStopPreview = false;
            }
        }

        // Song-select preview audio hooks (prevent overlapping with official FMOD preview or menu BGM)
        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.PlayPreviewSound))]
        private static class Patch_SoundManager_PlayPreview
        {
            private static bool Prefix(string soundName)
            {
                if (!CustomTrackRegistry.TryGetSongByPreviewKey(soundName, out var song))
                {
                    CustomAudioManager.StopPreview();
                    return true;
                }

                StopAllOfficialFmodPreviewsAndBgm();
                CustomAudioManager.PlayPreview(song.PreviewAudioPath);
                return false;
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.StopPreview))]
        private static class Patch_SoundManager_StopPreview
        {
            private static void Postfix()
            {
                if (!_suppressStopPreview)
                    CustomAudioManager.StopPreview();
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.SetPreviewPause))]
        private static class Patch_SoundManager_SetPreviewPause
        {
            private static void Postfix(bool pause) => CustomAudioManager.SetPreviewPaused(pause);
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.SetPreviewVolume))]
        private static class Patch_SoundManager_SetPreviewVolume
        {
            private static void Postfix(float volume) => CustomAudioManager.SetPreviewVolume(volume);
        }
    }
}
