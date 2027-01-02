using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>
    /// 읽은 BMS를 시간순으로 훑어 노트·변속·마디선 시각을 만든다.
    /// 시각(초) = 틱 × 240 / BPM (4/4 한 마디 = 1틱). 정지(#STOPxx, 1 = 4/4 마디의 1/192)는 그 자리의 노트를 놓은 뒤에 시간을 민다.
    /// </summary>
    internal sealed class BmsTimeline
    {
        private enum Step { Tempo, Bar, Note, Stop } // 같은 자리에서 처리하는 순서

        private enum HoldRole { None, Start, End }

        private readonly record struct Event(double Tick, Step Step, int Order, string Channel, string Value);

        private const double DefaultBpm = 120.0;

        private readonly BmsReader _bms;
        private readonly CustomChartData _chart;
        private readonly bool _isFourLane;
        private readonly bool _holdIdsByNumber;
        private readonly Dictionary<string, HoldRole> _holdRoles;
        private readonly LongNotePairs _lanes;
        private int _unknownStops;

        public static CustomChartData Build(BmsReader bms) => new BmsTimeline(bms).Run();

        private BmsTimeline(BmsReader bms)
        {
            _bms = bms;
            // sxtg2 형식의 4레인 배치: 16·11·12·13을 쓰고 14·15는 쓰지 않는다
            _isFourLane = bms.Channels.Contains("16") && !bms.Channels.Contains("14") && !bms.Channels.Contains("15");
            _holdRoles = BuildHoldRoles(bms.Wavs);
            _holdIdsByNumber = bms.IdWidth == 3 && _holdRoles.Count == 0;
            _chart = new CustomChartData
            {
                Title = bms.Title,
                Artist = bms.Artist,
                Charter = bms.Subtitle,
                Level = bms.Level > 0 ? bms.Level : 10,
                Lanes = _isFourLane ? 4 : 5,
                Bpm = bms.Bpm > 0 ? bms.Bpm : DefaultBpm,
                BarTimesMs = new List<int>(),
            };
            _lanes = new LongNotePairs(_chart.Notes);
        }

        private CustomChartData Run()
        {
            double bpm = _chart.Bpm, tick = 0, seconds = 0;
            _chart.BpmChanges.Add(new CustomBpmChange { TimeMs = 0, Bpm = bpm, Beat = 4 });
            string firstMusic = null;

            foreach (var ev in CollectEvents())
            {
                seconds += Math.Max(0, ev.Tick - tick) * 240.0 / bpm;
                tick = Math.Max(tick, ev.Tick);
                int timeMs = (int)Math.Round(seconds * 1000.0);

                switch (ev.Step)
                {
                    case Step.Tempo:
                        if (!TryGetTempo(ev, out double changed)) break;
                        bpm = changed;
                        _chart.BpmChanges.Add(new CustomBpmChange { TimeMs = timeMs, Bpm = bpm, Beat = 4 });
                        break;
                    case Step.Bar:
                        _chart.BarTimesMs.Add(timeMs);
                        break;
                    case Step.Stop:
                        if (_bms.Stops.TryGetValue(ev.Value, out double length)) seconds += length / 192.0 * 240.0 / bpm;
                        else _unknownStops++;
                        break;
                    default:
                        if (IsMusicChannel(ev.Channel)) firstMusic = RememberMusic(ev.Value, timeMs, firstMusic);
                        else PlaceNote(ev, timeMs);
                        break;
                }
            }

            _lanes.CloseOpenNotes();
            _chart.Audio = FirstNonEmpty(_bms.Audio, _bms.Preview, firstMusic);
            AddNotices();
            return _chart;
        }

        private List<Event> CollectEvents()
        {
            var startTick = new double[_bms.LastMeasure + 2];
            for (int m = 0; m <= _bms.LastMeasure; m++)
                startTick[m + 1] = startTick[m] + MeasureScale(m);

            var events = new List<Event>(_bms.Objects.Count + startTick.Length);
            foreach (double tick in startTick)
                events.Add(new Event(tick, Step.Bar, events.Count, "", ""));
            foreach (var o in _bms.Objects)
            {
                var step = o.Channel switch { "03" or "08" => Step.Tempo, "09" => Step.Stop, _ => Step.Note };
                events.Add(new Event(startTick[o.Measure] + o.Fraction * MeasureScale(o.Measure), step, events.Count, o.Channel, o.Value));
            }
            events.Sort((a, b) =>
            {
                int c = a.Tick.CompareTo(b.Tick);
                if (c == 0) c = a.Step.CompareTo(b.Step);
                return c != 0 ? c : a.Order.CompareTo(b.Order);
            });
            return events;
        }

        private double MeasureScale(int measure) => _bms.MeasureScales.TryGetValue(measure, out double scale) ? scale : 1.0;

        private bool TryGetTempo(Event ev, out double bpm)
        {
            if (ev.Channel == "08") return _bms.Bpms.TryGetValue(ev.Value, out bpm);
            bool ok = int.TryParse(ev.Value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int hex) && hex > 0;
            bpm = hex;
            return ok;
        }

        // 01은 표준 BGM 채널, 21은 STARGAZER·sxtg2 차트가 곡 음원을 놓는 채널
        private static bool IsMusicChannel(string channel) => channel is "01" or "21";

        private string RememberMusic(string id, int timeMs, string first)
        {
            if (!_bms.Wavs.TryGetValue(id, out string file)) return first;
            _chart.MusicStartsMs.TryAdd(Path.GetFileNameWithoutExtension(file), timeMs);
            return first ?? file;
        }

        private void PlaceNote(Event ev, int timeMs)
        {
            if (TryMapLane(ev.Channel[1], out int lane))
            {
                if (ev.Channel[0] == '5')
                {
                    _lanes.Toggle(lane, timeMs);
                    return;
                }
                if (ev.Channel[0] != '1') return;

                if (ev.Value == _bms.LongNoteEndId) _lanes.ExtendLastTap(lane, timeMs);
                else switch (RoleOf(ev.Value))
                {
                    case HoldRole.Start: _lanes.Start(lane, timeMs); break;
                    case HoldRole.End: _lanes.End(lane, timeMs); break;
                    default: _lanes.Tap(lane, timeMs); break;
                }
            }
        }

        /// <summary>채널 둘째 자리 → 레인. 5레인은 16(스크래치)을 첫 레인에, 18·19를 넷째·다섯째 레인에 놓는다.</summary>
        private bool TryMapLane(char column, out int lane)
        {
            lane = _isFourLane
                ? column switch { '6' => 0, '1' => 1, '2' => 2, '3' => 3, _ => -1 }
                : column switch { '1' or '6' => 0, '2' => 1, '3' => 2, '4' or '8' => 3, '5' or '9' => 4, _ => -1 };
            return lane >= 0;
        }

        /// <summary>롱노트는 키음 이름으로 가린다. 이름을 알 수 없는 3자리 형식은 번호 002·003이 시작·끝이다.</summary>
        private HoldRole RoleOf(string id)
        {
            if (_holdIdsByNumber) return id switch { "002" => HoldRole.Start, "003" => HoldRole.End, _ => HoldRole.None };
            return _holdRoles.TryGetValue(id, out var role) ? role : HoldRole.None;
        }

        private static Dictionary<string, HoldRole> BuildHoldRoles(Dictionary<string, string> wavs)
        {
            var roles = new Dictionary<string, HoldRole>(StringComparer.OrdinalIgnoreCase);
            foreach (var (id, file) in wavs)
            {
                var role = RoleOfFile(file);
                if (role != HoldRole.None) roles[id] = role;
            }
            return roles;
        }

        // 형제 모드(DEFLATE·PIU·STARGAZER·PLATiNA)와 같은 이름을 받는다. 바꿀 때 함께 고칠 것.
        private static readonly string[] HoldStartNames = { "홀드시작", "hold시작", "holdstart", "longstart", "长条开始", "长按开始", "ホールド開始" };
        private static readonly string[] HoldEndNames = { "홀드끝", "hold끝", "holdend", "longend", "长条结束", "长按结束", "ホールド終了" };

        private static HoldRole RoleOfFile(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
            // sxtg2·STARTRAIL 채보는 "Hold.wav" / "Hold end.wav"로 적는다(시작 쪽에 시작이라는 말이 없다)
            if (name is "hold" or "홀드" || ContainsAny(name, HoldStartNames)) return HoldRole.Start;
            return ContainsAny(name, HoldEndNames) ? HoldRole.End : HoldRole.None;
        }

        private static bool ContainsAny(string name, string[] words)
        {
            foreach (string word in words)
                if (name.Contains(word, StringComparison.Ordinal)) return true;
            return false;
        }

        private static string FirstNonEmpty(params string[] values)
        {
            foreach (string value in values)
                if (!string.IsNullOrEmpty(value)) return value;
            return "";
        }

        private void AddNotices()
        {
            if (_bms.BranchNotice != null) _chart.Notices.Add(_bms.BranchNotice);
            if (_unknownStops > 0) _chart.Notices.Add($"#STOPxx 정의가 없는 정지(09) {_unknownStops}개를 무시합니다");
            if (_lanes.Unpaired > 0) _chart.Notices.Add($"짝이 맞지 않는 롱노트 {_lanes.Unpaired}개(끝 없는 시작은 단노트로, 시작 없는 끝은 무시)");
        }
    }
}
