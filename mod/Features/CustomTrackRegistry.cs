using System;
using System.Collections.Generic;
using System.IO;
using Il2CppInterop.Runtime;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.Models;
using KalpaCustomChartMod.Loaders;
using MelonLoader;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Maintains custom Pack, Track, and Map models built from {GameDir}\hwa\ and maps
    /// TrackID / MapID / CoverKey / AudioKey / PreviewKey back to HwaSongEntry.
    /// </summary>
    public static class CustomTrackRegistry
    {
        public static string HwaRoot { get; private set; } = "";
        public static List<HwaSongEntry> Songs { get; private set; } = new();

        private static readonly Dictionary<long, HwaSongEntry> ByTrackId = new();
        private static readonly Dictionary<long, (HwaSongEntry song, HwaChartSlot slot)> ByMapId = new();
        private static readonly Dictionary<string, HwaSongEntry> ByCoverKey = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, HwaSongEntry> ByPreviewKey = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, (HwaSongEntry song, HwaChartSlot slot)> ByMapFile = new(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<long, Track> InjectedTracks = new();
        private static readonly Dictionary<long, List<Map>> InjectedMapsByTrack = new();

        public static long ActiveCustomTrackId { get; set; } = 0;
        public static long ActiveCustomMapId { get; set; } = 0;

        public static void Initialize(string gameDir)
        {
            HwaRoot = Path.Combine(gameDir, "hwa");
            Rescan();
        }

        public static void Rescan()
        {
            Songs = HwaScanner.Scan(HwaRoot, msg => MelonLogger.Msg(msg));
            ByTrackId.Clear();
            ByMapId.Clear();
            ByCoverKey.Clear();
            ByPreviewKey.Clear();
            ByMapFile.Clear();

            for (int i = 0; i < Songs.Count; i++)
            {
                var song = Songs[i];
                ByTrackId[song.TrackId] = song;
                ByCoverKey[song.CoverKey] = song;
                ByPreviewKey[song.PreviewKey] = song;

                var charts4K = GetChartsForLane(song, "4K");
                var charts5K = GetChartsForLane(song, "5K");
                for (byte mode = 0; mode < 3; mode++)
                {
                    if (charts5K.Count > 0)
                    {
                        var slot5K = charts5K[Math.Min(mode, charts5K.Count - 1)];
                        long mapId5K = MakeMapId(i, is5K: true, mode);
                        string mapKey5K = MakeMapKey(song.FolderName, is5K: true, mode);
                        ByMapId[mapId5K] = (song, slot5K);
                        ByMapFile[mapKey5K] = (song, slot5K);
                    }
                    if (charts4K.Count > 0)
                    {
                        var slot4K = charts4K[Math.Min(mode, charts4K.Count - 1)];
                        long mapId4K = MakeMapId(i, is5K: false, mode);
                        string mapKey4K = MakeMapKey(song.FolderName, is5K: false, mode);
                        ByMapId[mapId4K] = (song, slot4K);
                        ByMapFile[mapKey4K] = (song, slot4K);
                    }
                }
                string chartSummary = song.Charts.Count > 0
                    ? $"{song.Charts[0].Data.Notes.Count}N, {song.Charts[0].LaneType}, Lv.{song.Charts[0].Difficulty}"
                    : "none";
                MelonLogger.Msg($"[CustomTrackRegistry]   '{song.Title}' - {song.Artist} | BPM={song.MinBpm} | Charts={song.Charts.Count} ({chartSummary}) | Audio='{Path.GetFileName(song.AudioPath)}' | Jacket='{Path.GetFileName(song.JacketPath)}'");
            }

            MelonLogger.Msg($"[CustomTrackRegistry] Indexed {Songs.Count} custom song(s) from '{HwaRoot}'.");
        }

        public static bool TryGetSongByTrackId(long trackId, out HwaSongEntry song) => ByTrackId.TryGetValue(trackId, out song);
        public static bool TryGetMapById(long mapId, out HwaSongEntry song, out HwaChartSlot slot)
        {
            if (ByMapId.TryGetValue(mapId, out var pair))
            {
                song = pair.song;
                slot = pair.slot;
                return true;
            }
            song = null;
            slot = null;
            return false;
        }
        public static bool TryGetMapByFile(string filename, out HwaSongEntry song, out HwaChartSlot slot)
        {
            if (!string.IsNullOrEmpty(filename) && ByMapFile.TryGetValue(filename, out var pair))
            {
                song = pair.song;
                slot = pair.slot;
                return true;
            }
            song = null;
            slot = null;
            return false;
        }
        public static bool TryGetSongByCoverKey(string key, out HwaSongEntry song) => ByCoverKey.TryGetValue(key ?? "", out song);
        public static bool TryGetSongByPreviewKey(string key, out HwaSongEntry song) => ByPreviewKey.TryGetValue(key ?? "", out song);

        public static Pack CreateCustomPack()
        {
            var pack = new Pack(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<Pack>.NativeClassPtr));
            pack.PackID = HwaSongEntry.CustomPackId;
            pack.Title = "CUSTOM";
            pack.PackItemKey = CustomSongListPatches.CustomCategoryKey;
            pack.State = Pack.StateType.RELEASED;
            pack.PackObtainCategory = (PackObtainCategory)0;
            pack.Order = 9999;
            return pack;
        }

        public static List<Track> CreateCustomTracks()
        {
            var list = new List<Track>(Songs.Count);
            for (int i = 0; i < Songs.Count; i++)
            {
                var song = Songs[i];
                var track = new Track(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<Track>.NativeClassPtr));
                track.TrackID = song.TrackId;
                track.TrackItemKey = song.TrackItemKey;
                track.Title = song.Title;
                track.LocalizedTitle = "";
                track.TitleSuffix = "";
                track.MinBPM = song.MinBpm;
                track.MaxBPM = song.MaxBpm;
                track.Artist = new Artist(song.TrackId, song.Artist);
                track.PackID = HwaSongEntry.CustomPackId;
                track.State = StateType.RELEASED;
                track.StageNum = 0;
                track.ThumbnailFileName = song.CoverKey;
                track.CoverFileName = song.CoverKey;
                track.BlurredCoverFileName = song.CoverKey;
                track.AudioFileName = song.AudioKey;
                track.AudioPreviewFileName = song.PreviewKey;
                track.MidiFileName = "";
                track.Duration = "02:00";
                track.Column = new Il2CppSystem.Collections.Generic.List<string>();
                track.SegmentMilliseconds = new Il2CppSystem.Collections.Generic.List<int>().Cast<Il2CppSystem.Collections.Generic.IEnumerable<int>>();
                track.CreatedAtTicks = DateTime.UtcNow.Ticks;
                track.PlayVisualPartsSetType = (TrackPlayVisualPartsSetType)0;
                track.OrderString = song.Title;
                InjectedTracks[song.TrackId] = track;
                list.Add(track);
            }
            return list;
        }

        public static bool TryGetInjectedTrackAndMap(long trackId, string preferredLaneType, byte preferredMode, out Track track, out Map map)
        {
            track = null;
            map = null;
            if (!InjectedTracks.TryGetValue(trackId, out track) || track == null)
                return false;
            if (!InjectedMapsByTrack.TryGetValue(trackId, out var maps) || maps.Count == 0)
                return false;

            string lane = string.IsNullOrEmpty(preferredLaneType) ? "lane_4" : preferredLaneType;
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i].LaneType == lane && maps[i].Mode == preferredMode)
                {
                    map = maps[i];
                    return true;
                }
            }
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i].LaneType == lane)
                {
                    map = maps[i];
                    return true;
                }
            }
            map = maps[0];
            return true;
        }

        public static List<Map> CreateCustomMaps(Il2CppSystem.Collections.Generic.List<Map> officialMaps = null)
        {
            byte[] modes = DetectOfficialModes(officialMaps);
            InjectedMapsByTrack.Clear();
            var list = new List<Map>(Songs.Count * 6);
            for (int i = 0; i < Songs.Count; i++)
            {
                var song = Songs[i];
                var charts4K = GetChartsForLane(song, "4K");
                var charts5K = GetChartsForLane(song, "5K");
                var trackMaps = new List<Map>(modes.Length * ((charts4K.Count > 0 ? 1 : 0) + (charts5K.Count > 0 ? 1 : 0)));
                InjectedMapsByTrack[song.TrackId] = trackMaps;
                for (int m = 0; m < modes.Length; m++)
                {
                    byte mode = modes[m];
                    if (charts5K.Count > 0)
                    {
                        var slot5K = charts5K[Math.Min(m, charts5K.Count - 1)];
                        long mapId5K = MakeMapId(i, is5K: true, m);
                        string key5K = MakeMapKey(song.FolderName, is5K: true, m);
                        ByMapId[mapId5K] = (song, slot5K);
                        ByMapFile[key5K] = (song, slot5K);
                        var map5K = BuildMapModel(mapId5K, song.TrackId, key5K, mode, slot5K.Difficulty, "lane_5");
                        trackMaps.Add(map5K);
                        list.Add(map5K);
                    }
                    if (charts4K.Count > 0)
                    {
                        var slot4K = charts4K[Math.Min(m, charts4K.Count - 1)];
                        long mapId4K = MakeMapId(i, is5K: false, m);
                        string key4K = MakeMapKey(song.FolderName, is5K: false, m);
                        ByMapId[mapId4K] = (song, slot4K);
                        ByMapFile[key4K] = (song, slot4K);
                        var map4K = BuildMapModel(mapId4K, song.TrackId, key4K, mode, slot4K.Difficulty, "lane_4");
                        trackMaps.Add(map4K);
                        list.Add(map4K);
                    }
                }
            }
            return list;
        }

        private static long MakeMapId(int songIndex, bool is5K, int modeIndex)
            => -((songIndex + 1) * 10L + (is5K ? 0 : 5) + modeIndex);

        private static string MakeMapKey(string folderName, bool is5K, int modeIndex)
            => $"{HwaSongEntry.CustomPrefix}MAP_{folderName}_{(is5K ? "5K" : "4K")}_{modeIndex}";

        private static List<HwaChartSlot> GetChartsForLane(HwaSongEntry song, string laneLabel)
        {
            var matched = new List<HwaChartSlot>();
            for (int i = 0; i < song.Charts.Count; i++)
            {
                if (string.Equals(song.Charts[i].LaneType, laneLabel, StringComparison.OrdinalIgnoreCase))
                    matched.Add(song.Charts[i]);
            }
            return matched;
        }

        private static byte[] DetectOfficialModes(Il2CppSystem.Collections.Generic.List<Map> officialMaps)
        {
            if (officialMaps != null)
            {
                var byTrack = new Dictionary<long, List<byte>>();
                for (int i = 0; i < officialMaps.Count; i++)
                {
                    var m = officialMaps[i];
                    if (m == null || m.TrackID <= 0 || m.LaneType != "lane_4") continue;
                    if (!byTrack.TryGetValue(m.TrackID, out var ml))
                    {
                        ml = new List<byte>();
                        byTrack[m.TrackID] = ml;
                    }
                    if (!ml.Contains(m.Mode)) ml.Add(m.Mode);
                    if (ml.Count >= 3)
                    {
                        ml.Sort();
                        MelonLogger.Msg($"[CustomTrackRegistry] Detected official difficulty modes: [{string.Join(", ", ml)}]");
                        return new[] { ml[0], ml[1], ml[2] };
                    }
                }
            }
            return new byte[] { 0, 1, 2 };
        }

        private static Map BuildMapModel(long mapId, long trackId, string mapFileName, byte mode, byte difficulty, string laneType)
        {
            var map = new Map(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<Map>.NativeClassPtr));
            map._MapID_k__BackingField = mapId;
            map._TrackID_k__BackingField = trackId;
            map._MapFileName_k__BackingField = mapFileName;
            map._MapItemKey_k__BackingField = mapFileName;
            map._Mode_k__BackingField = mode;
            map._Difficulty_k__BackingField = difficulty;
            map._IsSpeedChange_k__BackingField = false;
            map._LaneType_k__BackingField = laneType;
            map._State_k__BackingField = Map.StateType.RELEASED;
            return map;
        }
    }
}
