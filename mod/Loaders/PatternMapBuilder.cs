using System;
using System.Collections.Generic;
using Il2CppKalpaCosmicSymphony;

namespace KalpaCustomChartMod.Loaders
{
    public static class PatternMapBuilder
    {
        public static PatternMap Build(CustomChartData chart, string laneType, int extraOffsetMs)
        {
            int targetLanes = ParseLaneCount(laneType);
            var map = new PatternMap();

            var bpms = new List<CustomBpmChange>();
            if (chart.BpmChanges != null && chart.BpmChanges.Count > 0)
            {
                bpms.AddRange(chart.BpmChanges);
                bpms.Sort((a, b) => a.TimeMs.CompareTo(b.TimeMs));
            }
            if (bpms.Count == 0 || bpms[0].TimeMs > 0)
            {
                bpms.Insert(0, new CustomBpmChange { TimeMs = 0, Bpm = chart.Bpm > 0 ? chart.Bpm : 120.0, Beat = 4 });
            }

            for (int i = 0; i < bpms.Count; i++)
            {
                var b = bpms[i];
                int t = Math.Max(0, b.TimeMs);
                int milliBpm = (int)Math.Round(Math.Clamp(b.Bpm, 10.0, 9999.0) * 1000.0);
                int beat = b.Beat > 0 ? b.Beat : 4;
                map.AddNote(new NoteInfo(t, 0, Trigger.SET_BPM, milliBpm, beat));
            }

            if (chart.SpeedChanges != null && chart.SpeedChanges.Count > 0)
            {
                var speeds = new List<CustomSpeedChange>(chart.SpeedChanges);
                speeds.Sort((a, b) => a.TimeMs.CompareTo(b.TimeMs));
                for (int i = 0; i < speeds.Count; i++)
                {
                    var sc = speeds[i];
                    int t = Math.Max(0, sc.TimeMs);
                    int paramA = (int)Math.Round(Math.Clamp(sc.Speed, 0.1, 10.0) * 1000.0);
                    map.AddNote(new NoteInfo(t, 0, Trigger.SET_SPEED, paramA, 0));
                }
            }

            int totalOffset = chart.OffsetMs + extraOffsetMs;
            int maxNoteTimeMs = 0;
            var notes = new List<CustomNote>(chart.Notes);
            notes.Sort((a, b) =>
            {
                int c = a.TimeMs.CompareTo(b.TimeMs);
                return c != 0 ? c : a.Lane.CompareTo(b.Lane);
            });

            var seen = new HashSet<(int timeMs, byte lane)>();
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                int t = n.TimeMs + totalOffset;
                if (t < 0) continue;

                byte lane = (byte)Math.Clamp(n.Lane % targetLanes, 0, targetLanes - 1);
                if (!seen.Add((t, lane))) continue;

                int dur = Math.Max(0, n.DurationMs);
                map.AddNote(new NoteInfo(t, lane, Trigger.NOTE, dur, 0));

                int endT = t + dur;
                if (endT > maxNoteTimeMs) maxNoteTimeMs = endT;
            }

            double baseBpm = bpms[0].Bpm > 0 ? bpms[0].Bpm : 120.0;
            double barMs = (60000.0 / baseBpm) * 4.0;
            int barLimit = Math.Max(maxNoteTimeMs + 4000, 10000);
            if (barMs >= 200.0)
            {
                for (double t = 0; t <= barLimit; t += barMs)
                    map.AddNote(new NoteInfo((int)Math.Round(t), 0, Trigger.BAR, 0, 0));
            }

            map.RefreshTime();
            string normalizedLane = targetLanes == 4 ? "lane_4" : "lane_5";
            var bytes = map.ToBytes();
            return new PatternMap(bytes, normalizedLane, (GamePatternMode)0);
        }

        public static int ParseLaneCount(string laneType)
        {
            if (!string.IsNullOrEmpty(laneType) && laneType.Contains("4"))
                return 4;
            return 5;
        }
    }
}
