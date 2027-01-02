using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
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
    /// Everything runs once per frame after ControlIngameNotePanelLogic.Update, because ControlIngameNote.UpdateNote is an event
    /// callback (note state changes), not a per-frame one, and a note's own anchoredPosition.y never changes while it falls:
    /// the game scrolls the parent panel instead.
    /// </summary>
    public static class NoteEffects
    {
        private static readonly float[] LaneChaosMultipliers = new float[8];
        private static int _sessionSeed = 1;

        /// <summary>One pooled note object. The pool is created per play, so these live until the next ResetSession.</summary>
        private sealed class TrackedNote
        {
            public PanelNoteInfo Info; // chart note currently shown by this object
            public ControlIngameNote Note;
            public RectTransform Rect;
            public CanvasGroup Group; // resolved the first time a lane cover touches this note
            public IntPtr Logic; // IngameLogic this note belongs to (ghost-play panels own a different one)
            public bool Shown;
            public float Alpha; // last value written, -1 = not written yet

            public int Seed;
            public float Factor = 1f; // NoteSpeedChaos
            public bool Moved; // Written* hold what this class wrote last
            public Vector2 BasePos, BaseSize; // what the game wrote last
            public Vector2 WrittenPos, WrittenSize;
        }

        private static readonly Dictionary<IntPtr, TrackedNote> Notes = new();

        private static HarmonyLib.Harmony _dynamicHarmony;
        private static bool _attached;
        private static bool _errorLogged;

        private static bool _motionUsed; // sway / chaos was on at some point in this play
        private static int _spawnOffsetField = -1; // byte offset of ControlIngameNoteLogic.offsetTimeMilliseconds (-1 = not looked up, 0 = missing)
        private static int _writtenSpawnOffset;
        private static bool _spawnOffsetWritten;

        public static void SyncPatchState()
        {
            bool needed = ModConfig.AnyNoteVisualEffect;
            if (needed == _attached)
                return;

            try
            {
                _dynamicHarmony ??= new HarmonyLib.Harmony("KalpaCustomChartMod.NoteEffects");
                if (needed)
                {
                    Attach(typeof(ControlIngameNote), nameof(ControlIngameNote.Show), nameof(Show_Postfix));
                    Attach(typeof(ControlIngameNote), nameof(ControlIngameNote.Hide), nameof(Hide_Postfix));
                    Attach(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Update), nameof(PanelUpdate_Postfix));
                }
                else
                {
                    _dynamicHarmony.UnpatchSelf();
                }

                _attached = needed;
                if (ModConfig.DebugLog)
                    MelonLogger.Msg($"[NoteEffects] Dynamic hooks attached: {_attached}.");
            }
            catch (Exception ex)
            {
                // Do not stay half attached: the next play starts over from a clean state.
                try { _dynamicHarmony?.UnpatchSelf(); } catch { }
                _attached = false;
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
            Notes.Clear();
            _motionUsed = false;
            _spawnOffsetWritten = false;
            SyncPatchState();

            _sessionSeed = unchecked(Environment.TickCount ^ 0x5F3759DF);
            for (int i = 0; i < LaneChaosMultipliers.Length; i++)
            {
                LaneChaosMultipliers[i] = NoteCoverMath.ComputeChaosMultiplier(
                    _sessionSeed + i * 7919,
                    ModConfig.NoteSpeedChaosMin,
                    ModConfig.NoteSpeedChaosMax);
            }
        }

        /// <summary>A pooled note was handed to a new chart note: start tracking it.</summary>
        private static void Show_Postfix(ControlIngameNote __instance, PanelNoteInfo panelNoteInfo)
        {
            if (__instance is null || !PlayState.IsPlaying) return;
            try
            {
                IntPtr key = __instance.Pointer;
                if (!Notes.TryGetValue(key, out var note))
                {
                    Notes[key] = note = new TrackedNote
                    {
                        Note = __instance,
                        Rect = __instance.rect ?? __instance.RectMainRoot,
                        Logic = __instance.ingameLogic?.Pointer ?? IntPtr.Zero,
                        Alpha = ModConfig.AnyLaneCover ? -1f : 1f, // without a lane cover, do not add a CanvasGroup just to write 1
                    };
                }
                note.Info = panelNoteInfo;
                note.Moved = false; // the game has just placed it
                note.Shown = true;

                if (!ModConfig.NoteSway && !ModConfig.NoteSpeedChaos) return;
                var info = panelNoteInfo?.TargetNote;
                if (info is null) return;
                int lane = info.Lane;
                note.Seed = unchecked(info.TimeMilliseconds * 31 + lane * 131 + _sessionSeed);
                note.Factor = ModConfig.NoteSpeedChaosPerLane && lane >= 0 && lane < LaneChaosMultipliers.Length
                    ? LaneChaosMultipliers[lane]
                    : NoteCoverMath.ComputeChaosMultiplier(note.Seed, ModConfig.NoteSpeedChaosMin, ModConfig.NoteSpeedChaosMax);
            }
            catch (Exception ex) { WarnOnce(ex); }
        }

        /// <summary>
        /// Once per frame, after the game moved the panel and (re)placed held notes: move and fade every visible note by its real
        /// distance to the judgment line.
        /// </summary>
        private static void PanelUpdate_Postfix(ControlIngameNotePanelLogic __instance)
        {
            if (__instance is null || !PlayState.IsPlaying) return;
            try
            {
                bool cover = ModConfig.AnyLaneCover;
                bool sway = ModConfig.NoteSway;
                bool chaos = ModConfig.NoteSpeedChaos;
                _motionUsed |= sway || chaos;
                if (_motionUsed) SyncSpawnOffset(__instance.controlIngameNoteLogic, chaos);
                if (Notes.Count == 0) return;

                RectTransform panel = __instance.ControlIngameBase?.GetRectNotePanel();
                if (panel is null) return;

                // topPos = viewport height above the judgment line; notes spawn once their distance drops below it.
                float laneHeight = __instance.topPos;
                float panelY = panel.anchoredPosition.y;
                var ingame = __instance.ingameLogic;
                IntPtr logic = ingame?.Pointer ?? IntPtr.Zero;
                float songSec = sway && ingame is not null ? ingame.TimeMilliseconds * 0.001f : 0f; // stands still while paused
                float pixelsPerSec = sway ? __instance.GetPixelPerSecond() : 0f;

                foreach (var note in Notes.Values)
                {
                    if (!note.Shown || note.Logic != logic || note.Rect == null || note.Note == null) continue;

                    Vector2 pos = note.Rect.anchoredPosition;
                    if (_motionUsed)
                        pos = Move(note, pos, panelY, chaos ? note.Factor : 1f, sway, songSec, pixelsPerSec);

                    float alpha = cover ? CoverAlpha(note, NoteCoverMath.DistanceToJudgmentLine(pos.y, panelY), laneHeight) : 1f;
                    SetAlpha(note, alpha);
                }
            }
            catch (Exception ex) { WarnOnce(ex); }
        }

        /// <summary>
        /// Draws the note where NoteSpeedChaos / NoteSway want it and returns that position. The game only writes a note's rect when its
        /// state changes (every frame while held), so anything that differs from our last write is a fresh value from the game.
        /// </summary>
        private static Vector2 Move(TrackedNote note, Vector2 pos, float panelY, float factor, bool sway, float songSec, float pixelsPerSec)
        {
            Vector2 size = note.Rect.sizeDelta;
            if (!note.Moved || !IsOwnWrite(pos, note.WrittenPos)) note.BasePos = pos;
            if (!note.Moved || !IsOwnWrite(size, note.WrittenSize)) note.BaseSize = size;

            float head = NoteCoverMath.DistanceToJudgmentLine(note.BasePos.y, panelY);
            Vector2 newPos = note.BasePos;
            Vector2 newSize = note.BaseSize;
            if (factor != 1f)
            {
                newPos.y += NoteCoverMath.ApplySpeed(head, factor) - head;
                newSize.y = NoteCoverMath.ScaledLength(head, note.BaseSize.y, factor);
            }
            if (sway)
            {
                newPos.x += NoteCoverMath.ComputeSwayOffset(
                    songSec,
                    pixelsPerSec > 0f ? head / pixelsPerSec : 0f,
                    note.Seed,
                    ModConfig.NoteSwayAmplitude,
                    ModConfig.NoteSwaySpeed,
                    ModConfig.NoteSwayDamping,
                    ModConfig.NoteSwayDampingTime);
            }

            if (!Same(newPos, pos)) note.Rect.anchoredPosition = newPos;
            if (!Same(newSize, size)) note.Rect.sizeDelta = newSize;
            // Unity hands a written rect back slightly rounded, so remember what it returns, not what was asked for.
            note.WrittenPos = note.Rect.anchoredPosition;
            note.WrittenSize = note.Rect.sizeDelta;
            note.Moved = true;
            return newPos;
        }

        private static bool Same(Vector2 a, Vector2 b) => a.x == b.x && a.y == b.y;

        /// <summary>
        /// Positions count from the start of the song (hundreds of thousands of px), where a float is only good to a fraction of a px.
        /// Mistaking our own rounded value for a fresh one would apply the factor again every frame and throw the note off the lane.
        /// </summary>
        private static bool IsOwnWrite(Vector2 current, Vector2 written)
            => Math.Abs(current.x - written.x) < 0.5f && Math.Abs(current.y - written.y) < 0.5f;

        /// <summary>
        /// Shows notes early enough for the slowest NoteSpeedChaos factor. The game rewrites this value at the end of every running
        /// Update but not while paused, hence the check against our own last write.
        /// </summary>
        private static void SyncSpawnOffset(ControlIngameNoteLogic noteLogic, bool chaos)
        {
            if (noteLogic is null) return;
            if (_spawnOffsetField < 0)
            {
                // Read the (top, bottom) tuple in place: the interop getter would box a new object every frame.
                IntPtr field = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<ControlIngameNoteLogic>.NativeClassPtr, "offsetTimeMilliseconds");
                _spawnOffsetField = field != IntPtr.Zero ? (int)IL2CPP.il2cpp_field_get_offset(field) : 0;
                if (_spawnOffsetField == 0)
                    MelonLogger.Warning("[NoteEffects] offsetTimeMilliseconds not found: slowed notes will pop up inside the lane.");
            }
            if (!chaos || _spawnOffsetField == 0) return;

            int current = Marshal.ReadInt32(noteLogic.Pointer, _spawnOffsetField);
            if (_spawnOffsetWritten && current == _writtenSpawnOffset) return;
            _writtenSpawnOffset = NoteCoverMath.WidenSpawnOffset(current, ModConfig.NoteSpeedChaosMin);
            _spawnOffsetWritten = true;
            if (_writtenSpawnOffset != current) noteLogic.SetOffsetTimeMillisecondsTop(_writtenSpawnOffset);
        }

        private static void SetAlpha(TrackedNote note, float alpha)
        {
            if (alpha == note.Alpha) return; // most notes are fully visible or fully hidden: skip the IL2CPP call
            note.Group ??= note.Note.GetComponent<CanvasGroup>() ?? note.Note.gameObject.AddComponent<CanvasGroup>();
            note.Group.alpha = alpha;
            note.Alpha = alpha;
        }

        /// <param name="head">Drawn distance of the note head, so the cover stays in place when NoteSpeedChaos moves the note.</param>
        private static float CoverAlpha(TrackedNote note, float head, float laneHeight)
        {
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
            if (falling >= 1f || note.Info is null || note.Info.Status != IngameNoteInfoStatus.PRESS)
                return falling;

            // While held the game shrinks the note from below: sizeDelta.y is the length left up to the tail.
            return NoteCoverMath.ComputeHeldAlpha(
                head,
                head + note.Rect.sizeDelta.y,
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

        private static void WarnOnce(Exception ex)
        {
            if (_errorLogged) return;
            _errorLogged = true;
            MelonLogger.Warning($"[NoteEffects] Note effects failed, notes are drawn as the game draws them: {ex.Message}");
        }

        private static void Hide_Postfix(ControlIngameNote __instance)
        {
            if (__instance is null) return;
            try
            {
                if (!Notes.TryGetValue(__instance.Pointer, out var note)) return;
                note.Shown = false;
                SetAlpha(note, 1f);
            }
            catch (Exception ex) { WarnOnce(ex); }
        }
    }
}
