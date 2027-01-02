using System;
using System.Collections.Generic;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// 레인별로 노트를 놓고 롱노트의 시작과 끝을 짝짓는다. 롱노트는 세 가지로 적힌다:
    /// 키음 이름(hold 시작/끝), 롱노트 채널(5x)의 오브젝트 쌍, #LNOBJ 끝 표식.
    /// </summary>
    internal sealed class LongNotePairs
    {
        private readonly List<CustomNote> _notes;
        private readonly Dictionary<int, int> _openHolds = new();    // 레인 → 시작 시각(키음 이름)
        private readonly Dictionary<int, int> _openChannels = new(); // 레인 → 시작 시각(5x 채널)
        private readonly Dictionary<int, CustomNote> _lastTaps = new(); // 레인 → #LNOBJ가 늘릴 수 있는 직전 단노트

        public int Unpaired { get; private set; }

        public LongNotePairs(List<CustomNote> notes) => _notes = notes;

        public void Tap(int lane, int timeMs) => _lastTaps[lane] = Add(lane, timeMs, 0);

        public void Start(int lane, int timeMs)
        {
            _lastTaps.Remove(lane);
            if (_openHolds.TryGetValue(lane, out int previous)) AddOrphan(lane, previous);
            _openHolds[lane] = timeMs;
        }

        public void End(int lane, int timeMs)
        {
            _lastTaps.Remove(lane);
            if (_openHolds.Remove(lane, out int start)) Add(lane, start, timeMs - start);
            else Unpaired++;
        }

        public void Toggle(int lane, int timeMs)
        {
            _lastTaps.Remove(lane);
            if (_openChannels.Remove(lane, out int start)) Add(lane, start, timeMs - start);
            else _openChannels[lane] = timeMs;
        }

        public void ExtendLastTap(int lane, int timeMs)
        {
            if (_lastTaps.Remove(lane, out var tap)) tap.DurationMs = Math.Max(0, timeMs - tap.TimeMs);
            else Unpaired++;
        }

        /// <summary>끝이 없는 롱노트는 단노트로 남긴다. 버리면 그 자리에 노트가 없는 채로 플레이된다.</summary>
        public void CloseOpenNotes()
        {
            foreach (var (lane, start) in _openHolds) AddOrphan(lane, start);
            foreach (var (lane, start) in _openChannels) AddOrphan(lane, start);
            _openHolds.Clear();
            _openChannels.Clear();
        }

        private void AddOrphan(int lane, int startMs)
        {
            Add(lane, startMs, 0);
            Unpaired++;
        }

        private CustomNote Add(int lane, int timeMs, int durationMs)
        {
            var note = new CustomNote { TimeMs = timeMs, Lane = lane, DurationMs = Math.Max(0, durationMs) };
            _notes.Add(note);
            return note;
        }
    }
}
