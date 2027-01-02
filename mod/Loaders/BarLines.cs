using System;
using System.Collections.Generic;

namespace KalpaCustomChartMod.Loaders
{
    /// <summary>마디선 시각. BMS는 실제 마디 시작을, JSON은 변속 구간마다 박자 수를 따라 긋는다.</summary>
    internal static class BarLines
    {
        private const double MinBarMs = 200.0; // 이보다 촘촘하면(극단적인 BPM) 선이 화면을 덮으므로 긋지 않는다

        public static List<int> Build(CustomChartData chart, IReadOnlyList<CustomBpmChange> tempos, int untilMs)
        {
            var bars = new List<int>();
            double from = 0;
            if (chart.BarTimesMs is { Count: > 0 } measured)
            {
                for (int i = 0; i + 1 < measured.Count; i++)
                    if (measured[i] <= untilMs && measured[i + 1] - measured[i] >= MinBarMs) bars.Add(measured[i]);
                from = measured[measured.Count - 1];
                AddEvery(bars, from, double.PositiveInfinity, BarMs(tempos[tempos.Count - 1]), untilMs);
                return bars;
            }

            for (int i = 0; i < tempos.Count; i++)
            {
                double until = i + 1 < tempos.Count ? tempos[i + 1].TimeMs : double.PositiveInfinity;
                AddEvery(bars, tempos[i].TimeMs, until, BarMs(tempos[i]), untilMs);
            }
            return bars;
        }

        private static double BarMs(CustomBpmChange tempo) => 60000.0 / tempo.Bpm * (tempo.Beat > 0 ? tempo.Beat : 4);

        private static void AddEvery(List<int> bars, double from, double until, double barMs, int lastMs)
        {
            if (!(barMs >= MinBarMs)) return;
            for (double t = from; t < until && t <= lastMs; t += barMs)
                bars.Add((int)Math.Round(t));
        }
    }
}
