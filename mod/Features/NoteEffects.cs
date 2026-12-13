using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Applies Sudden / Hidden / FadeIn / FadeOut, NoteSway, and NoteSpeedChaos to in-game notes.
    /// Dynamically patches ControlIngameNote.UpdateNote ONLY when at least one visual challenge effect
    /// is enabled in config.txt — guaranteeing literally 0 IL2CPP->managed trampoline overhead during normal play.
    /// </summary>
    public static class NoteEffects
    {
        private static readonly float[] LaneChaosMultipliers = new float[8];
        private static int _sessionSeed = 1;
        private static readonly Dictionary<IntPtr, float> BaseXByNote = new();
        private static readonly Dictionary<IntPtr, CanvasGroup> CanvasGroupByNote = new();

        private static HarmonyLib.Harmony _dynamicHarmony;
        private static bool _isPatched;

        public static void SyncPatchState()
        {
            bool needPatch = ModConfig.AnyNoteVisualEffect;
            if (needPatch == _isPatched)
                return;

            try
            {
                _dynamicHarmony ??= new HarmonyLib.Harmony("KalpaCustomChartMod.NoteEffects");
                if (needPatch)
                {
                    MethodInfo updateMethod = AccessTools.Method(typeof(ControlIngameNote), nameof(ControlIngameNote.UpdateNote));
                    MethodInfo hideMethod = AccessTools.Method(typeof(ControlIngameNote), nameof(ControlIngameNote.Hide));
                    MethodInfo updatePostfix = AccessTools.Method(typeof(NoteEffects), nameof(UpdateNote_Postfix));
                    MethodInfo hidePostfix = AccessTools.Method(typeof(NoteEffects), nameof(Hide_Postfix));

                    if (updateMethod != null && updatePostfix != null)
                        _dynamicHarmony.Patch(updateMethod, postfix: new HarmonyMethod(updatePostfix));
                    if (hideMethod != null && hidePostfix != null)
                        _dynamicHarmony.Patch(hideMethod, postfix: new HarmonyMethod(hidePostfix));

                    _isPatched = true;
                    if (ModConfig.DebugLog)
                        MelonLogger.Msg("[NoteEffects] Enabled dynamic UpdateNote/Hide hooks (challenge effect active).");
                }
                else
                {
                    _dynamicHarmony.UnpatchSelf();
                    _isPatched = false;
                    BaseXByNote.Clear();
                    CanvasGroupByNote.Clear();
                    if (ModConfig.DebugLog)
                        MelonLogger.Msg("[NoteEffects] Disabled dynamic UpdateNote/Hide hooks (zero overhead).");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[NoteEffects] SyncPatchState failed: {ex.Message}");
            }
        }

        public static void ResetSession(int laneCount)
        {
            BaseXByNote.Clear();
            CanvasGroupByNote.Clear();
            SyncPatchState();

            if (!ModConfig.NoteSpeedChaos)
                return;

            _sessionSeed = unchecked(Environment.TickCount ^ 0x5F3759DF);
            for (int i = 0; i < LaneChaosMultipliers.Length; i++)
            {
                LaneChaosMultipliers[i] = NoteCoverMath.ComputeChaosMultiplier(
                    _sessionSeed + i * 7919,
                    ModConfig.NoteSpeedChaosMin,
                    ModConfig.NoteSpeedChaosMax);
            }
        }

        private static void UpdateNote_Postfix(ControlIngameNote __instance)
        {
            if (__instance == null || !PlayState.IsPlaying || !ModConfig.AnyNoteVisualEffect)
                return;

            try
            {
                var rt = __instance.rect != null ? __instance.rect : __instance.RectMainRoot;
                if (rt == null) return;

                var info = __instance.panelNoteInfo?.TargetNote;
                if (info == null) return;

                IntPtr key = __instance.Pointer;
                Vector2 pos = rt.anchoredPosition;
                float fullRange = 1080f;
                var parentRt = rt.parent?.TryCast<RectTransform>();
                if (parentRt != null && parentRt.rect.height > 100f)
                    fullRange = parentRt.rect.height;

                int lane = info.Lane;
                int noteSeed = info.TimeMilliseconds * 31 + lane * 131 + _sessionSeed;

                if (ModConfig.NoteSpeedChaos)
                {
                    float mult = ModConfig.NoteSpeedChaosPerLane && lane >= 0 && lane < LaneChaosMultipliers.Length
                        ? LaneChaosMultipliers[lane]
                        : NoteCoverMath.ComputeChaosMultiplier(noteSeed, ModConfig.NoteSpeedChaosMin, ModConfig.NoteSpeedChaosMax);
                    pos.y *= mult;
                }

                if (ModConfig.NoteSway)
                {
                    if (!BaseXByNote.TryGetValue(key, out float baseX))
                    {
                        baseX = pos.x;
                        BaseXByNote[key] = baseX;
                    }

                    float nowMs = __instance.ingameLogic != null ? __instance.ingameLogic.TimeMilliseconds : 0f;
                    float timeToHitSec = (info.TimeMilliseconds - nowMs) * 0.001f;
                    float sway = NoteCoverMath.ComputeSwayOffset(
                        Time.time,
                        timeToHitSec,
                        noteSeed,
                        ModConfig.NoteSwayAmplitude,
                        ModConfig.NoteSwaySpeed,
                        ModConfig.NoteSwayDamping,
                        ModConfig.NoteSwayDampingTime);
                    pos.x = baseX + sway;
                }

                if (ModConfig.NoteSpeedChaos || ModConfig.NoteSway)
                    rt.anchoredPosition = pos;

                if (ModConfig.AnyLaneCover)
                {
                    if (!CanvasGroupByNote.TryGetValue(key, out var cg) || cg == null)
                    {
                        cg = __instance.GetComponent<CanvasGroup>() ?? __instance.gameObject.AddComponent<CanvasGroup>();
                        CanvasGroupByNote[key] = cg;
                    }

                    cg.alpha = NoteCoverMath.ComputeAlpha(
                        pos.y,
                        fullRange,
                        ModConfig.Sudden,
                        ModConfig.Hidden,
                        ModConfig.LaneCoverSoftness,
                        ModConfig.FadeIn,
                        ModConfig.FadeInStart,
                        ModConfig.FadeInLength,
                        ModConfig.FadeOut,
                        ModConfig.FadeOutStart,
                        ModConfig.FadeOutLength);
                }
            }
            catch
            {
                // Never disrupt note rendering loop
            }
        }

        private static void Hide_Postfix(ControlIngameNote __instance)
        {
            if (__instance == null) return;
            IntPtr key = __instance.Pointer;
            BaseXByNote.Remove(key);
            if (CanvasGroupByNote.TryGetValue(key, out var cg) && cg != null && cg.alpha < 0.999f)
                cg.alpha = 1f;
        }
    }
}
