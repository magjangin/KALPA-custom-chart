using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppKalpaCosmicSymphony;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// <see cref="CustomChartData"/> → 게임의 PatternMap. 시각 보정(채보의 OffsetMs + 설정의 AudioOffsetMs)은
    /// 노트·변속·마디선에 똑같이 더한다(노트만 밀면 마디선과 어긋나 보인다).
    /// </summary>
    public static class PatternMapBuilder
    {
        private const int TailMs = 4000;    // 마지막 노트 뒤로 마디선을 더 긋는 길이
        private const int MinLengthMs = 10000;

        public static PatternMap Build(CustomChartData chart, string laneType, int extraOffsetMs)
        {
            int lanes = ParseLaneCount(laneType);
            int offsetMs = chart.OffsetMs + extraOffsetMs;
            var tempos = OrderedTempos(chart);
            var map = new PatternMap();

            AddTempos(map, tempos, offsetMs);
            AddSpeedChanges(map, chart, offsetMs);
            int lastNoteMs = AddNotes(map, chart, lanes, offsetMs);
            foreach (int bar in BarLines.Build(chart, tempos, Math.Max(lastNoteMs + TailMs, MinLengthMs) - offsetMs))
                if (bar + offsetMs >= 0) map.AddNote(new NoteInfo(bar + offsetMs, 0, Trigger.BAR, 0, 0));

            map.RefreshTime();
            return new PatternMap(map.ToBytes(), lanes == 4 ? "lane_4" : "lane_5", (GamePatternMode)0);
        }

        /// <summary>시간순 변속 목록. 0초에는 늘 BPM이 있다. 같은 시각에 여럿이면 적힌 순서를 지킨다(OrderBy는 안정 정렬).</summary>
        private static List<CustomBpmChange> OrderedTempos(CustomChartData chart)
        {
            var tempos = chart.BpmChanges.OrderBy(b => b.TimeMs).ToList();
            if (tempos.Count == 0 || tempos[0].TimeMs > 0)
                tempos.Insert(0, new CustomBpmChange { TimeMs = 0, Bpm = chart.Bpm > 0 ? chart.Bpm : 120.0, Beat = 4 });
            return tempos;
        }

        private static void AddTempos(PatternMap map, List<CustomBpmChange> tempos, int offsetMs)
        {
            foreach (var tempo in tempos)
            {
                int milliBpm = (int)Math.Round(Math.Clamp(tempo.Bpm, 10.0, 9999.0) * 1000.0);
                map.AddNote(new NoteInfo(Shift(tempo.TimeMs, offsetMs), 0, Trigger.SET_BPM, milliBpm, tempo.Beat > 0 ? tempo.Beat : 4));
            }
        }

        private static void AddSpeedChanges(PatternMap map, CustomChartData chart, int offsetMs)
        {
            foreach (var change in chart.SpeedChanges.OrderBy(s => s.TimeMs))
            {
                int milliSpeed = (int)Math.Round(Math.Clamp(change.Speed, 0.1, 10.0) * 1000.0);
                map.AddNote(new NoteInfo(Shift(change.TimeMs, offsetMs), 0, Trigger.SET_SPEED, milliSpeed, 0));
            }
        }

        /// <summary>0초 이하에 있던 것은 그대로 0초에 둔다. 보정이 양수여도 시작 BPM이 늦게 걸리면 안 된다.</summary>
        private static int Shift(int timeMs, int offsetMs) => timeMs <= 0 ? 0 : Math.Max(0, timeMs + offsetMs);

        /// <returns>마지막 노트(롱노트는 끝)의 시각</returns>
        private static int AddNotes(PatternMap map, CustomChartData chart, int lanes, int offsetMs)
        {
            // 같은 자리에 단노트와 롱노트가 겹치면 긴 쪽을 남긴다
            var ordered = chart.Notes.OrderBy(n => n.TimeMs).ThenBy(n => n.Lane).ThenByDescending(n => n.DurationMs);
            var placed = new HashSet<(int TimeMs, byte Lane)>();
            int lastMs = 0;
            foreach (var note in ordered)
            {
                int timeMs = note.TimeMs + offsetMs;
                byte lane = (byte)Math.Clamp(note.Lane % lanes, 0, lanes - 1);
                if (timeMs < 0 || !placed.Add((timeMs, lane))) continue;

                int durationMs = Math.Max(0, note.DurationMs);
                map.AddNote(new NoteInfo(timeMs, lane, Trigger.NOTE, durationMs, 0));
                lastMs = Math.Max(lastMs, timeMs + durationMs);
            }
            return lastMs;
        }

        public static int ParseLaneCount(string laneType) => laneType != null && laneType.Contains('4') ? 4 : 5;
    }
}
