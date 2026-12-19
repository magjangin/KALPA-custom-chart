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
    /// Dynamically patches the game ONLY when at least one visual challenge effect
    /// is enabled in config.txt — guaranteeing literally 0 IL2CPP->managed trampoline overhead during normal play.
    ///
    /// Lane cover (Sudden / Hidden / Fade) runs once per frame after ControlIngameNotePanelLogic.Update, because
    /// ControlIngameNote.UpdateNote is an event callback (note state changes), not a per-frame one, and a note's own
    /// anchoredPosition.y never changes while it falls: the game scrolls the parent panel instead.
    /// </summary>
    public static class NoteEffects
    {
        private static readonly float[] LaneChaosMultipliers = new float[8];
        private static int _sessionSeed = 1;
        private static readonly Dictionary<IntPtr, float> BaseXByNote = new();

        /// <summary>One pooled note object. The pool is created per play, so these live until the next ResetSession.</summary>
        private sealed class NoteCover
        {
            public PanelNoteInfo Info; // chart note currently shown by this object
            public RectTransform Rect;
            public CanvasGroup Group;
            public IntPtr Logic; // IngameLogic this note belongs to (ghost-play panels own a different one)
            public bool Shown;
            public float Alpha = -1f; // last value written, -1 = not written yet
        }

        private static readonly Dictionary<IntPtr, NoteCover> Covers = new();

        [Flags]
        private enum Hooks
        {
            None = 0,
            Motion = 1, // NoteSway / NoteSpeedChaos
            Cover = 2,  // Sudden / Hidden / FadeIn / FadeOut
        }

        private static HarmonyLib.Harmony _dynamicHarmony;
        private static Hooks _attached;
        private static bool _coverErrorLogged;

        public static void SyncPatchState()
        {
            Hooks needed = Hooks.None;
            if (ModConfig.NoteSway || ModConfig.NoteSpeedChaos) needed |= Hooks.Motion;
            if (ModConfig.AnyLaneCover) needed |= Hooks.Cover;
            if (needed == _attached)
                return;

            try
            {
                _dynamicHarmony ??= new HarmonyLib.Harmony("KalpaCustomChartMod.NoteEffects");
                if (_attached != Hooks.None)
                {
                    _dynamicHarmony.UnpatchSelf();
                    _attached = Hooks.None;
                }

                if ((needed & Hooks.Motion) != 0)
                    Attach(typeof(ControlIngameNote), nameof(ControlIngameNote.UpdateNote), nameof(UpdateNote_Postfix));
                if ((needed & Hooks.Cover) != 0)
                {
                    Attach(typeof(ControlIngameNote), nameof(ControlIngameNote.Show), nameof(Show_Postfix));
                    Attach(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Update), nameof(PanelUpdate_Postfix));
                }
                if (needed != Hooks.None)
                    Attach(typeof(ControlIngameNote), nameof(ControlIngameNote.Hide), nameof(Hide_Postfix));

                _attached = needed;
                if (ModConfig.DebugLog)
                    MelonLogger.Msg($"[NoteEffects] Dynamic hooks: {_attached}.");
            }
            catch (Exception ex)
            {
                // Do not stay half attached: the next play starts over from a clean state.
                try { _dynamicHarmony?.UnpatchSelf(); } catch { }
                _attached = Hooks.None;
                MelonLogger.Warning($"[NoteEffects] SyncPatchState failed: {ex.Message}");
            }
        }

        private static void Attach(Type target, string method, string postfix)
        {
            MethodInfo original = AccessTools.Method(target, method)
                ?? throw new MissingMethodException(target.Name, method);
            _dynamicHarmony.Patch(original, postfix: new HarmonyMethod(AccessTools.Method(typeof(NoteEffects), postfix)));
        }

        public static void ResetSession(int laneCount)
        {
            BaseXByNote.Clear();
            Covers.Clear();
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
            if (__instance == null || !PlayState.IsPlaying || !(ModConfig.NoteSway || ModConfig.NoteSpeedChaos))
                return;

            try
            {
                var rt = __instance.rect != null ? __instance.rect : __instance.RectMainRoot;
                if (rt == null) return;

                var info = __instance.panelNoteInfo?.TargetNote;
                if (info == null) return;

                IntPtr key = __instance.Pointer;
                Vector2 pos = rt.anchoredPosition;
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

                rt.anchoredPosition = pos;
            }
            catch
            {
                // Never disrupt note rendering loop
            }
        }

        /// <summary>A pooled note was handed to a new chart note: start tracking it for the per-frame lane cover.</summary>
        private static void Show_Postfix(ControlIngameNote __instance, PanelNoteInfo panelNoteInfo)
        {
            if (__instance is null || !PlayState.IsPlaying) return;
            try
            {
                IntPtr key = __instance.Pointer;
                if (!Covers.TryGetValue(key, out var cover))
                {
                    Covers[key] = cover = new NoteCover
                    {
                        Rect = __instance.rect ?? __instance.RectMainRoot,
                        Group = __instance.GetComponent<CanvasGroup>() ?? __instance.gameObject.AddComponent<CanvasGroup>(),
                        Logic = __instance.ingameLogic?.Pointer ?? IntPtr.Zero,
                    };
                }
                cover.Info = panelNoteInfo;
                cover.Shown = true;
            }
            catch (Exception ex) { WarnCoverOnce(ex); }
        }

        /// <summary>
        /// Once per frame, after the game moved the panel and (re)placed held notes: fade every visible note by its real
        /// distance to the judgment line.
        /// </summary>
        private static void PanelUpdate_Postfix(ControlIngameNotePanelLogic __instance)
        {
            if (__instance is null || !PlayState.IsPlaying || Covers.Count == 0) return;
            try
            {
                bool active = ModConfig.AnyLaneCover;
                RectTransform panel = __instance.ControlIngameBase?.GetRectNotePanel();
                if (panel is null) return;

                // topPos = viewport height above the judgment line; notes spawn once their distance drops below it.
                float laneHeight = __instance.topPos;
                float panelY = panel.anchoredPosition.y;
                IntPtr logic = __instance.ingameLogic?.Pointer ?? IntPtr.Zero;

                foreach (var cover in Covers.Values)
                {
                    if (!cover.Shown || cover.Logic != logic) continue;
                    float alpha = active ? CoverAlpha(cover, panelY, laneHeight) : 1f;
                    if (alpha == cover.Alpha) continue; // most notes are fully visible or fully hidden: skip the IL2CPP call
                    cover.Group.alpha = alpha;
                    cover.Alpha = alpha;
                }
            }
            catch (Exception ex) { WarnCoverOnce(ex); }
        }

        private static float CoverAlpha(NoteCover cover, float panelY, float laneHeight)
        {
            float head = NoteCoverMath.DistanceToJudgmentLine(cover.Rect.anchoredPosition.y, panelY);
            float falling = NoteCoverMath.ComputeAlpha(
                head,
                laneHeight,
                ModConfig.Sudden,
                ModConfig.Hidden,
                ModConfig.LaneCoverSoftness,
                ModConfig.FadeIn,
                ModConfig.FadeInStart,
                ModConfig.FadeInLength,
                ModConfig.FadeOut,
                ModConfig.FadeOutStart,
                ModConfig.FadeOutLength);

            // The held formula never yields less than the falling one, so a fully visible note needs no state read.
            if (falling >= 1f || cover.Info is null || cover.Info.Status != IngameNoteInfoStatus.PRESS)
                return falling;

            // While held the game shrinks the note from below: sizeDelta.y is the length left up to the tail.
            return NoteCoverMath.ComputeHeldAlpha(
                head,
                head + cover.Rect.sizeDelta.y,
                laneHeight,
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

        private static void WarnCoverOnce(Exception ex)
        {
            if (_coverErrorLogged) return;
            _coverErrorLogged = true;
            MelonLogger.Warning($"[NoteEffects] Sudden/Hidden/Fade failed, notes are drawn as the game draws them: {ex.Message}");
        }

        private static void Hide_Postfix(ControlIngameNote __instance)
        {
            if (__instance is null) return;
            try
            {
                IntPtr key = __instance.Pointer;
                BaseXByNote.Remove(key);
                if (!Covers.TryGetValue(key, out var cover)) return;
                cover.Shown = false;
                if (cover.Alpha == 1f) return;
                cover.Group.alpha = 1f;
                cover.Alpha = 1f;
            }
            catch (Exception ex) { WarnCoverOnce(ex); }
        }
    }
}
