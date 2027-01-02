using System;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.UI;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Shared runtime state for in-game overlays (JudgmentBar, KeyViewer) and NoteEffects.
    /// </summary>
    public static class PlayState
    {
        public static bool IsPlaying { get; set; }
        public static int LaneCount { get; set; } = 5;
        public static readonly bool[] LanePressed = new bool[8];
        private static readonly float[] DefaultRangeMs = { 42f, 84f, 126f, 170f };
        public static readonly float[] RangeMs = { 42f, 84f, 126f, 170f };
        private static readonly System.Collections.Generic.List<float> RangeBuffer = new(8);
        public static ControlIngameNotePanelLogic ActivePanelLogic { get; set; }

        /// <summary>True while the pause menu or the game over screen is up.</summary>
        public static bool IsPaused => ActivePanelLogic != null && ActivePanelLogic.IsPaused;

        /// <summary>True during the 3 s rewind after "resume": the chart moves but the music has not started yet.</summary>
        public static bool IsRewinding => ActivePanelLogic != null && ActivePanelLogic.isResumeAnimating;

        public static void BeginPlay(ControlIngameNotePanelLogic logic, string laneType)
        {
            ActivePanelLogic = logic;
            int cfgLanes = logic?.config != null ? logic.config.LaneCount : 0;
            LaneCount = cfgLanes is 4 or 5
                ? cfgLanes
                : (!string.IsNullOrEmpty(laneType) && laneType.Contains("4") ? 4 : 5);
            ReleaseAllLanes();
            IsPlaying = true;
            UpdateRangesFromConfig(logic?.ingameLogic?.config);
            JudgmentBar.Reset();
            KeyViewer.ResetBindings();
            NoteEffects.ResetSession(LaneCount);
        }

        public static void EndPlay()
        {
            IsPlaying = false;
            ActivePanelLogic = null;
            ReleaseAllLanes();
            JudgmentBar.Reset();
            Overlay.HideAll();
        }

        public static void ReleaseAllLanes() => Array.Clear(LanePressed, 0, LanePressed.Length);

        public static void SetLanePressed(int lane, bool down)
        {
            if (lane >= 0 && lane < LanePressed.Length)
                LanePressed[lane] = down;
        }

        public static void UpdateRangesFromConfig(IngameLogicConfig config)
        {
            Array.Copy(DefaultRangeMs, RangeMs, DefaultRangeMs.Length);
            if (config?.gradeConfigs == null || config.gradeConfigs.Length == 0)
                return;

            RangeBuffer.Clear();
            for (int i = 0; i < config.gradeConfigs.Length; i++)
            {
                var g = config.gradeConfigs[i];
                if (g != null && g.RangeTimeMilliseconds > 0)
                    RangeBuffer.Add(g.RangeTimeMilliseconds);
            }
            if (RangeBuffer.Count == 0) return;
            RangeBuffer.Sort();

            for (int i = 0; i < RangeMs.Length; i++)
                RangeMs[i] = i < RangeBuffer.Count ? RangeBuffer[i] : RangeBuffer[RangeBuffer.Count - 1];
        }
    }
}
