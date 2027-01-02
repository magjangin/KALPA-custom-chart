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
    /// <summary>판정: 키 입력·판정바·AllPerfect, 일반 플레이 화면인지 가리기.</summary>
    public static partial class CustomGameplayPatches
    {
        /// <summary>
        /// The game invokes this through a delegate for every lane event, autoplay included. Do not hook
        /// ControlIngameNotePanelLogic.PressAction instead: it is inlined when one frame has 2 or more inputs.
        /// </summary>
        [HarmonyPatch(typeof(ControlIngameActionManager), nameof(ControlIngameActionManager.ActionPress))]
        private static class Patch_IngameActionManager_ActionPress
        {
            private static void Postfix(int lane, bool isPress) => PlayState.SetLanePressed(lane, isPress);
        }

        /// <summary>
        /// IngameLogic.Hit is inlined into AddInput and Seek (build 27654747), so a patch on it never runs. AllPerfect therefore widens
        /// the best grade up to the last range that still counts as a hit; index 3 is the game's "too early / too late" miss.
        /// The game's config objects are static and shared, so this play gets its own copy.
        /// </summary>
        private static void ApplyAllPerfect(IngameLogic logic)
        {
            try
            {
                var original = logic?.config;
                var grades = original?.gradeConfigs;
                if (grades == null || grades.Length == 0)
                    return;

                int widest = 0;
                for (int i = 0; i < grades.Length && i < MissGradeIndex; i++)
                    widest = Math.Max(widest, grades[i].RangeTimeMilliseconds);

                var copy = new Il2CppReferenceArray<IngameLogicConfig.GradeConfig>(grades.Length);
                for (int i = 0; i < grades.Length; i++)
                {
                    var g = grades[i];
                    copy[i] = new IngameLogicConfig.GradeConfig(i == 0 ? widest : g.RangeTimeMilliseconds, g.ScoreMultiply, g.PreserveCombo)
                    {
                        _Positive_k__BackingField = g.Positive,
                    };
                }
                logic.config = new IngameLogicConfig(copy, original.MaxBaseScore);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[AllPerfect] Could not change the judgment ranges: {ex.Message}");
            }
        }

        private const int MissGradeIndex = 3;

        /// <summary>
        /// AutoPlay and AllPerfect only work here: ghost and multiplayer scenes upload results without going through the save guard below.
        /// Compare the panel itself. Its own ControlIngameBase is still null in a Setup prefix.
        /// </summary>
        private static bool IsInSceneGamePlay(ControlIngameNotePanelLogic logic)
        {
            var scenePanel = UnityEngine.Object.FindObjectOfType<SceneGamePlay>()?.ControlIngameBase?.ControlIngameNotePanelLogic;
            return scenePanel != null && logic != null && scenePanel.Pointer == logic.Pointer;
        }

        /// <summary>Name of the ghost or multiplayer scene that is open, or null.</summary>
        private static string VersusSceneName()
            => UnityEngine.Object.FindObjectOfType<SceneMultiPlay>() != null ? "멀티 플레이"
             : UnityEngine.Object.FindObjectOfType<SceneGhostPlay>() != null ? "고스트 플레이"
             : null;

        // Time of the input AddInput is handling right now (ms), or null outside of it (e.g. a hold that Seek completes).
        private static int? _currentInputMs;

        [HarmonyPatch(typeof(IngameLogic), nameof(IngameLogic.AddInput))]
        private static class Patch_IngameLogic_AddInput
        {
            private static void Prefix(int timeMilliSeconds) => _currentInputMs = timeMilliSeconds;
            private static void Finalizer() => _currentInputMs = null; // AddInput이 예외로 끝나도 남지 않게
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.IngameLogic_OnNoteHit))]
        private static class Patch_NotePanelLogic_OnNoteHit
        {
            private static void Postfix(IngameLogic.NoteHitEventArgs e)
            {
                // Skip intermediate long-note hold ticks so JudgmentBar tracks actual hit/release timing
                if (!ModConfig.EnableJudgmentBar || e == null || (e.LongIng && !e.LongEnd))
                    return;

                // For a press the event already carries input time - note time. For a release it carries 0.
                int deltaMs = e.TimeMilliseconds;
                if (e.LongEnd)
                {
                    var note = e.NoteInfo;
                    if (_currentInputMs == null || note == null)
                        return;
                    deltaMs = _currentInputMs.Value - (note.TimeMilliseconds + note.ParameterA);
                }
                JudgmentBar.RegisterHit(deltaMs, e.GradeIndex);
            }
        }
    }
}
