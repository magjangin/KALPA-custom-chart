using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace KalpaCustomChartMod.Loaders
{
    public static class ChartParsers
    {
        public static CustomChartData ParseFile(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            string content = sr.ReadToEnd();

            if (ext == ".json")
                return ParseJsonText(content);

            if (ext == ".bms" || ext == ".bme" || ext == ".bml")
                return ParseBmsText(content);

            return null;
        }

        public static CustomChartData ParseJsonText(string json)
        {
            var data = JsonConvert.DeserializeObject<CustomChartData>(json) ?? new CustomChartData();
            if (data.Bpm <= 0) data.Bpm = 120.0;
            if (data.Lanes <= 0) data.Lanes = 5;
            if (data.Level <= 0) data.Level = 10;
            data.Notes ??= new List<CustomNote>();
            data.BpmChanges ??= new List<CustomBpmChange>();
            data.SpeedChanges ??= new List<CustomSpeedChange>();
            return data;
        }

        /// <summary>
        /// Tick-based BMS/BME/BML parser supporting both standard 2-digit BMS and 3-digit hwa2/sxtg2 BMS.
        /// Timing: time(s) = tick * 240 / bpm (1 standard 4/4 measure = 1.0 tick).
        /// Supports #BPM, #BPMxx, #PREVIEW, #WAVxxx, #002 measure scale, #003/#008 BPM changes,
        /// 2-digit 51-55 LN, and 3-digit hwa2 hold start (002) / hold end (003) + 4K (16,11,12,13) mapping.
        /// </summary>
        public static CustomChartData ParseBmsText(string content)
        {
            var data = new CustomChartData { Lanes = 5, Level = 10 };
            var extendedBpms = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            var wavDefs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var measureScales = new Dictionary<int, double>();
            var rawDataLines = new List<(int measure, string channel, string body)>();
            var usedChannels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool hasThreeDigitWav = false;
            string previewAudio = "";
            string bgmWavId = "";

            foreach (string rawLine in content.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None))
            {
                string line = rawLine.Trim();
                if (!line.StartsWith("#"))
                    continue;

                int colon = line.IndexOf(':');
                if (colon == 6 && int.TryParse(line.Substring(1, 3), NumberStyles.Integer, CultureInfo.InvariantCulture, out int measure))
                {
                    string channel = line.Substring(4, 2).ToUpperInvariant();
                    string body = line.Substring(7).Trim();

                    if (channel == "02")
                    {
                        if (double.TryParse(body, NumberStyles.Float, CultureInfo.InvariantCulture, out double scale) && scale > 0)
                            measureScales[measure] = scale;
                        continue;
                    }

                    usedChannels.Add(channel);
                    rawDataLines.Add((measure, channel, body));
                }
                else
                {
                    int sp = line.IndexOf(' ');
                    if (sp < 0) continue;

                    string key = line.Substring(1, sp - 1).ToUpperInvariant();
                    string val = line.Substring(sp + 1).Trim();

                    if (key == "TITLE") data.Title = val;
                    else if (key == "ARTIST") data.Artist = val;
                    else if (key == "SUBTITLE" && string.IsNullOrEmpty(data.Charter)) data.Charter = val;
                    else if (key == "AUDIO") data.Audio = val;
                    else if (key == "PREVIEW") previewAudio = val;
                    else if (key == "PLAYLEVEL")
                    {
                        if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int lv) && lv > 0)
                            data.Level = lv;
                    }
                    else if (key == "BPM")
                    {
                        if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double bpm) && bpm > 0)
                            data.Bpm = bpm;
                    }
                    else if (key.StartsWith("BPM") && key.Length >= 5)
                    {
                        if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double bpm) && bpm > 0)
                            extendedBpms[key.Substring(3)] = bpm;
                    }
                    else if (key.StartsWith("WAV") && key.Length >= 5)
                    {
                        string id = key.Substring(3);
                        if (id.Length == 3) hasThreeDigitWav = true;
                        wavDefs[id] = val;
                    }
                }
            }

            int tokenWidth = hasThreeDigitWav ? 3 : 2;
            string emptyToken = tokenWidth == 3 ? "000" : "00";

            // Detect 4K sxtg2 layout (uses channel 16 + 11,12,13 without 14,15)
            bool isSxtg4K = usedChannels.Contains("16") && !usedChannels.Contains("14") && !usedChannels.Contains("15");
            if (isSxtg4K) data.Lanes = 4;

            var events = new List<(int measure, double frac, string channel, string value)>();
            int maxMeasure = 0;

            for (int i = 0; i < rawDataLines.Count; i++)
            {
                var dl = rawDataLines[i];
                if (dl.measure > maxMeasure) maxMeasure = dl.measure;

                int w = (dl.channel == "03" || dl.channel == "08") ? 2 : tokenWidth;
                string zero = w == 3 ? "000" : "00";
                int count = dl.body.Length / w;
                if (count <= 0) continue;

                for (int k = 0; k < count; k++)
                {
                    string val = dl.body.Substring(k * w, w);
                    if (val == zero) continue;

                    if ((dl.channel == "01" || dl.channel == "21") && string.IsNullOrEmpty(bgmWavId))
                        bgmWavId = val;

                    events.Add((dl.measure, (double)k / count, dl.channel, val));
                }
            }

            // Resolve BGM audio file: explicit #AUDIO -> #PREVIEW -> BGM channel WAV (01/21)
            if (string.IsNullOrEmpty(data.Audio) && !string.IsNullOrEmpty(previewAudio))
                data.Audio = previewAudio;
            if (string.IsNullOrEmpty(data.Audio) && !string.IsNullOrEmpty(bgmWavId) && wavDefs.TryGetValue(bgmWavId, out string bgmFile))
                data.Audio = bgmFile;

            var measureStartTick = new double[maxMeasure + 2];
            for (int m = 0; m <= maxMeasure; m++)
            {
                double scale = measureScales.TryGetValue(m, out double s) ? s : 1.0;
                measureStartTick[m + 1] = measureStartTick[m] + scale;
            }

            var tickEvents = new List<(double tick, int priority, string channel, string value)>(events.Count);
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                double scale = measureScales.TryGetValue(e.measure, out double s) ? s : 1.0;
                double tick = measureStartTick[e.measure] + e.frac * scale;
                int priority = (e.channel == "03" || e.channel == "08") ? 0 : 1;
                tickEvents.Add((tick, priority, e.channel, e.value));
            }
            tickEvents.Sort((a, b) =>
            {
                int c = a.tick.CompareTo(b.tick);
                return c != 0 ? c : a.priority.CompareTo(b.priority);
            });

            double curBpm = data.Bpm > 0 ? data.Bpm : 120.0;
            double curTick = 0.0;
            double curTimeSec = 0.0;

            data.BpmChanges.Add(new CustomBpmChange { TimeMs = 0, Bpm = curBpm, Beat = 4 });
            var openLongNotes = new Dictionary<int, int>();

            for (int i = 0; i < tickEvents.Count; i++)
            {
                var ev = tickEvents[i];
                double deltaTick = ev.tick - curTick;
                if (deltaTick > 0)
                {
                    curTimeSec += deltaTick * 240.0 / curBpm;
                    curTick = ev.tick;
                }

                int timeMs = (int)Math.Round(curTimeSec * 1000.0);

                if (ev.channel == "03")
                {
                    if (int.TryParse(ev.value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexBpm) && hexBpm > 0)
                    {
                        curBpm = hexBpm;
                        data.BpmChanges.Add(new CustomBpmChange { TimeMs = timeMs, Bpm = curBpm, Beat = 4 });
                    }
                }
                else if (ev.channel == "08")
                {
                    if (extendedBpms.TryGetValue(ev.value, out double extBpm) && extBpm > 0)
                    {
                        curBpm = extBpm;
                        data.BpmChanges.Add(new CustomBpmChange { TimeMs = timeMs, Bpm = curBpm, Beat = 4 });
                    }
                }
                else if (TryMapTapLane(ev.channel, isSxtg4K, out int tapLane))
                {
                    if (tokenWidth == 3 && ev.value == "002")
                    {
                        // hwa2 hold start
                        openLongNotes[tapLane] = timeMs;
                    }
                    else if (tokenWidth == 3 && ev.value == "003")
                    {
                        // hwa2 hold end
                        if (openLongNotes.TryGetValue(tapLane, out int startMs))
                        {
                            data.Notes.Add(new CustomNote { TimeMs = startMs, Lane = tapLane, DurationMs = Math.Max(0, timeMs - startMs) });
                            openLongNotes.Remove(tapLane);
                        }
                    }
                    else
                    {
                        data.Notes.Add(new CustomNote { TimeMs = timeMs, Lane = tapLane, DurationMs = 0 });
                    }
                }
                else if (TryMapLongLane(ev.channel, isSxtg4K, out int lnLane))
                {
                    if (openLongNotes.TryGetValue(lnLane, out int startMs))
                    {
                        data.Notes.Add(new CustomNote { TimeMs = startMs, Lane = lnLane, DurationMs = Math.Max(0, timeMs - startMs) });
                        openLongNotes.Remove(lnLane);
                    }
                    else
                    {
                        openLongNotes[lnLane] = timeMs;
                    }
                }
            }

            return data;
        }

        private static bool TryMapTapLane(string ch, bool isSxtg4K, out int lane)
        {
            if (isSxtg4K)
            {
                lane = ch switch
                {
                    "16" => 0, "11" => 1, "12" => 2, "13" => 3,
                    _ => -1
                };
                return lane >= 0;
            }

            lane = ch switch
            {
                "11" => 0, "12" => 1, "13" => 2, "14" => 3, "15" => 4,
                "16" => 0, "18" => 3, "19" => 4,
                _ => -1
            };
            return lane >= 0;
        }

        private static bool TryMapLongLane(string ch, bool isSxtg4K, out int lane)
        {
            if (isSxtg4K)
            {
                lane = ch switch
                {
                    "56" => 0, "51" => 1, "52" => 2, "53" => 3,
                    _ => -1
                };
                return lane >= 0;
            }

            lane = ch switch
            {
                "51" => 0, "52" => 1, "53" => 2, "54" => 3, "55" => 4,
                "56" => 0, "58" => 3, "59" => 4,
                _ => -1
            };
            return lane >= 0;
        }
    }
}
