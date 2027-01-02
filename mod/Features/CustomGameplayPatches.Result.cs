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
    /// <summary>플레이가 끝난 뒤: 기록 저장·업로드 차단과 커스텀 곡 마라톤.</summary>
    public static partial class CustomGameplayPatches
    {
        /// <summary>기록 저장·업로드를 막는 훅인지. <see cref="HookInstaller"/>가 이것부터 건다.</summary>
        internal static bool IsSaveGuard(Type hook) => hook == typeof(Patch_SaveGuard_ApiPlayEnd) || hook == typeof(Patch_SaveGuard_SavePlayRecord);

        private static bool AllowRecord(ref bool result)
        {
            if (!IsActiveCustomPlay && !ModConfig.ShouldBlockRecord) return true;
            result = false;
            return false;
        }

        // Save Guard: never upload records or overwrite official records on custom songs or when ModConfig.ShouldBlockRecord
        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.IsCanSendApiPlayEnd))]
        private static class Patch_SaveGuard_ApiPlayEnd
        {
            private static bool Prefix(ref bool __result) => AllowRecord(ref __result);
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.IsCanSavePlayRecord))]
        private static class Patch_SaveGuard_SavePlayRecord
        {
            private static bool Prefix(ref bool __result) => AllowRecord(ref __result);
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.SinglePlayEnd))]
        private static class Patch_SceneGamePlay_SinglePlayEnd
        {
            private static void Prefix() => CustomMarathon.OnPlayCompletedNormally();
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.Exit))]
        private static class Patch_SceneGamePlay_Exit
        {
            private static void Prefix() => CustomMarathon.OnPlayAbortedOrExited();
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.AbandonAsync))]
        private static class Patch_SceneGamePlay_AbandonAsync
        {
            private static void Prefix() => CustomMarathon.OnPlayAbortedOrExited();
        }

        [HarmonyPatch(typeof(ScenePlayResult), nameof(ScenePlayResult.OnInit))]
        private static class Patch_ScenePlayResult_OnInit
        {
            private static void Postfix(ScenePlayResult __instance) => CustomMarathon.OnResultShown(__instance);
        }

        [HarmonyPatch(typeof(ScenePlayResult), nameof(ScenePlayResult.MoveSceneToPlayList))]
        private static class Patch_ScenePlayResult_MoveSceneToPlayList
        {
            private static bool Prefix() => !CustomMarathon.TryContinue();
        }

        [HarmonyPatch(typeof(ScenePlayResult), nameof(ScenePlayResult.MoveSceneToPlayListAsync))]
        private static class Patch_ScenePlayResult_MoveSceneToPlayListAsync
        {
            private static bool Prefix(ref Il2CppSystem.Collections.IEnumerator __result)
            {
                if (!CustomMarathon.TryContinue())
                    return true;
                __result = new Il2CppSystem.Collections.Generic.List<Il2CppSystem.Object>().GetEnumerator().Cast<Il2CppSystem.Collections.IEnumerator>();
                return false;
            }
        }
    }
}
