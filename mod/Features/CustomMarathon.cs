using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Il2CppGameBase.UI;
using Il2CppInterop.Runtime;
using Il2CppKalpaCosmicSymphony.Models;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// [커스텀 곡 마라톤]: 커스텀 곡을 시작하면 나머지 커스텀 곡을 무작위 순서로 대기열에 넣고,
    /// 결과창(ScenePlayResult)에서 목록으로 나갈 때(Enter 등) 또는 CustomMarathonAutoNext초 후
    /// 다음 커스텀 곡을 바로 시작합니다. 결과창에서 Esc를 누르면 마라톤을 중단합니다.
    /// </summary>
    public static class CustomMarathon
    {
        private static readonly List<HwaSongEntry> Queue = new();
        private static int _played;
        private static int _total;
        private static string _preferredLaneType = "lane_4";
        private static byte _preferredMode = 0;

        private static SceneParameters _templateParams;
        private static string _trackParamKey;
        private static string _mapParamKey;
        private static string _mapIdParamKey;

        private static bool _startingNext;
        private static bool _transitioning;
        private static bool _completedNormally;
        private static float _resultShownAt = -1f;
        private static bool _autoAdvanced;
        private static bool _escReadFailed;

        private static readonly Color BannerBack = Overlay.Rgba(0.05f, 0.05f, 0.08f, 0.78f);
        private static readonly Color BannerText = Overlay.Rgba(1f, 1f, 1f, 0.95f);
        private static int _bannerSecond = -1;
        private static string _banner = "";

        public static bool IsActive { get; private set; }
        public static bool IsShowingResultBanner => IsActive && _resultShownAt >= 0f;

        private static void ResetRoundState()
        {
            _transitioning = false;
            _completedNormally = false;
            _resultShownAt = -1f;
            _autoAdvanced = false;
            _bannerSecond = -1;
            _banner = "";
        }

        /// <summary>Called when SceneGamePlay loads a song.</summary>
        public static void OnPlayStarting(SceneGamePlay scene, HwaSongEntry song, bool isCustom)
        {
            ResetRoundState();

            if (scene != null && isCustom)
            {
                CaptureTemplateParameters(scene);
                if (scene.map != null)
                {
                    _preferredLaneType = string.IsNullOrEmpty(scene.map.LaneType) ? "lane_4" : scene.map.LaneType;
                    _preferredMode = scene.map.Mode;
                }
            }

            if (_startingNext)
            {
                _startingNext = false;
                return;
            }

            IsActive = false;
            Queue.Clear();
            if (!ModConfig.CustomMarathon || !isCustom || song == null)
                return;

            var all = CustomTrackRegistry.Songs;
            if (all == null || all.Count < 2)
                return;

            for (int i = 0; i < all.Count; i++)
            {
                var candidate = all[i];
                if (candidate != null && candidate.TrackId != song.TrackId)
                    Queue.Add(candidate);
            }

            var rng = System.Random.Shared;
            for (int i = Queue.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (Queue[i], Queue[j]) = (Queue[j], Queue[i]);
            }

            _played = 1;
            _total = Queue.Count + 1;
            IsActive = Queue.Count > 0;
            if (IsActive)
                MelonLogger.Msg($"[Marathon] '{song.Title}'부터 시작: 커스텀 곡 {_total}곡");
        }

        public static void OnPlayCompletedNormally()
        {
            if (IsActive)
                _completedNormally = true;
        }

        public static void OnResultShown(ScenePlayResult resultScene)
        {
            _transitioning = false;
            if (!IsActive) return;

            long trackId = resultScene?.track?.TrackID ?? 0; // 0 = 결과창이 아직 곡을 채우지 않음
            if (!_completedNormally || (trackId != 0 && !HwaSongEntry.IsCustomTrackId(trackId)))
            {
                Abort(); // 중간에 나가거나 실패했거나, 커스텀 곡의 결과창이 아니다
                return;
            }

            _resultShownAt = Time.time;
            _autoAdvanced = false;
            _bannerSecond = -1;
            _banner = "";
        }

        public static void OnPlayAbortedOrExited()
        {
            if (IsActive && !_completedNormally && !_startingNext)
                Abort();
        }

        public static void Abort()
        {
            IsActive = false;
            _startingNext = false;
            ResetRoundState();
            Queue.Clear();
        }

        /// <summary>
        /// Called when leaving ScenePlayResult back to ScenePlayList.
        /// Returns true if the next marathon song was launched instead.
        /// </summary>
        public static bool TryContinue()
        {
            if (!IsActive) return false;
            if (_transitioning) return true;

            if (_resultShownAt < 0f)
            {
                Abort();
                return false;
            }

            if (Queue.Count == 0)
            {
                MelonLogger.Msg("[Marathon] 커스텀 곡을 모두 플레이함, 곡 목록으로 돌아감");
                Abort();
                return false;
            }

            if (!TryTakeNextSong(out var nextSong, out var nextTrack, out var nextMap))
            {
                MelonLogger.Msg("[Marathon] 남은 커스텀 곡이 없어 곡 목록으로 돌아감");
                Abort();
                return false;
            }

            if (!TryBuildNextParameters(nextTrack, nextMap, out var sp))
            {
                MelonLogger.Warning("[Marathon] SceneParameters 구성에 실패해 마라톤을 종료하고 목록으로 돌아갑니다.");
                Abort();
                return false;
            }

            _played++;
            _transitioning = true;
            _startingNext = true;
            _resultShownAt = -1f;
            _completedNormally = false;

            try
            {
                MelonLogger.Msg($"[Marathon] 다음 곡 ({_played}/{_total}): '{nextSong.Title}'");
                SceneManager.SceneTo<SceneGamePlay>(sp.Cast<ISceneParameters>(), true);
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Marathon] 다음 곡 씬 전환 실패: {ex.Message}");
                Abort();
                return false;
            }
        }

        /// <summary>대기열에서 지금도 칠 수 있는 첫 곡을 꺼낸다. 그사이 지워진 곡은 건너뛰고 전체 수에서 뺀다.</summary>
        private static bool TryTakeNextSong(out HwaSongEntry song, out Track track, out Map map)
        {
            while (Queue.Count > 0)
            {
                song = Queue[0];
                Queue.RemoveAt(0);
                if (song != null && IsStillPlayable(song) &&
                    CustomTrackRegistry.TryGetInjectedTrackAndMap(song.TrackId, _preferredLaneType, _preferredMode, out track, out map) &&
                    track != null && map != null)
                    return true;
                _total--;
            }
            song = null;
            track = null;
            map = null;
            return false;
        }

        public static void Update(float now)
        {
            if (!IsActive || _resultShownAt < 0f || _transitioning) return;

            try
            {
                var kb = Keyboard.current;
                if (kb?.escapeKey?.wasPressedThisFrame == true)
                {
                    Abort();
                    MelonLogger.Msg("[Marathon] 결과 화면에서 Esc로 중단");
                    return;
                }
            }
            catch (Exception ex)
            {
                if (!_escReadFailed)
                {
                    _escReadFailed = true;
                    MelonLogger.Warning($"[Marathon] Esc 입력을 읽지 못해 Esc 중단을 쓸 수 없음: {ex.Message}");
                }
            }

            float auto = ModConfig.CustomMarathonAutoNext;
            if (auto > 0f && Queue.Count > 0 && !_autoAdvanced && now - _resultShownAt >= auto)
            {
                _autoAdvanced = true;
                TryContinue();
            }
        }

        public static void Draw(float now)
        {
            if (!IsShowingResultBanner) return;

            float autoNext = Queue.Count > 0 ? ModConfig.CustomMarathonAutoNext : 0f;
            int second = autoNext > 0f ? (int)MathF.Ceiling(Math.Max(0f, autoNext - (now - _resultShownAt))) : -1;
            if (second != _bannerSecond || _banner.Length == 0)
            {
                _bannerSecond = second;
                if (Queue.Count > 0)
                {
                    string next = Queue[0]?.Title ?? "?";
                    _banner = $"MARATHON {_played}/{_total}  ·  NEXT: {next}  ·  [Enter] next  [Esc] stop{(second >= 0 ? $"  ·  auto {second}s" : "")}";
                }
                else
                {
                    _banner = $"MARATHON {_played}/{_total}  ·  COMPLETE  ·  [Enter] menu  [Esc] stop";
                }
            }

            var box = new Box(Overlay.ScreenWidth / 2f - 340f, 18f, 680f, 34f);
            Overlay.Rect(box, BannerBack);
            Overlay.Label(box, _banner, BannerText, 16, TextAnchor.MiddleCenter, outline: true);
        }

        private static bool IsStillPlayable(HwaSongEntry song)
        {
            try
            {
                if (!string.IsNullOrEmpty(song.AudioPath) && File.Exists(song.AudioPath) && song.Charts != null)
                {
                    for (int i = 0; i < song.Charts.Count; i++)
                    {
                        var chart = song.Charts[i];
                        if (chart != null && !string.IsNullOrEmpty(chart.FilePath) && File.Exists(chart.FilePath))
                            return true;
                    }
                }

                MelonLogger.Warning($"[Marathon] 곡 파일이 사라져 건너뜀: '{song.Title}'");
                return false;
            }
            catch
            {
                return true;
            }
        }

        private static void CaptureTemplateParameters(SceneGamePlay scene)
        {
            try
            {
                var sp = scene.GetDefaultSceneParameters();
                if (sp == null || sp.parameters == null) return;

                _templateParams = sp;
                long currentMapId = scene.mapID;

                foreach (var kv in sp.parameters)
                {
                    if (kv.Value == null) continue;
                    if (kv.Value.TryCast<Track>() != null)
                        _trackParamKey = kv.Key;
                    else if (kv.Value.TryCast<Map>() != null)
                        _mapParamKey = kv.Key;
                    else if (_mapIdParamKey == null)
                    {
                        try
                        {
                            long v = kv.Value.Unbox<long>();
                            if (v == currentMapId)
                                _mapIdParamKey = kv.Key;
                        }
                        catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                if (ModConfig.DebugLog)
                    MelonLogger.Warning($"[Marathon] CaptureTemplateParameters failed: {ex.Message}");
            }
        }

        private static bool TryBuildNextParameters(Track nextTrack, Map nextMap, out SceneParameters sp)
        {
            sp = null;
            if (_templateParams == null || _templateParams.parameters == null) return false;
            if (string.IsNullOrEmpty(_trackParamKey) || string.IsNullOrEmpty(_mapParamKey)) return false;

            try
            {
                var next = new SceneParameters();
                foreach (var kv in _templateParams.parameters)
                    next.AddData(kv.Key, kv.Value);

                next.parameters[_trackParamKey] = nextTrack.Cast<Il2CppSystem.Object>();
                next.parameters[_mapParamKey] = nextMap.Cast<Il2CppSystem.Object>();
                if (!string.IsNullOrEmpty(_mapIdParamKey))
                {
                    IntPtr buf = Marshal.AllocHGlobal(sizeof(long));
                    try
                    {
                        Marshal.WriteInt64(buf, nextMap.MapID);
                        IntPtr boxedPtr = IL2CPP.il2cpp_value_box(Il2CppClassPointerStore<long>.NativeClassPtr, buf);
                        next.parameters[_mapIdParamKey] = new Il2CppSystem.Object(boxedPtr);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buf);
                    }
                }

                sp = next;
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Marathon] TryBuildNextParameters failed: {ex.Message}");
                return false;
            }
        }
    }
}
