using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using Il2CppFMOD;
using Il2CppFMODUnity;
using Il2CppGameBase.UI;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// 무인 점검(config.txt SmokeTest=1, 기본 꺼짐). 첫 화면 → 타이틀 → 곡 목록 → 커스텀 곡 자동 연주 → 결과 화면까지 게임 함수로 스스로
    /// 넘어가고 로그에 "[SmokeTest] PASS" 또는 "FAIL" 한 줄을 남긴다. 판정된 노트는 UserData\playtest-notes.txt에 "레인 시각(ms) 판정"
    /// 줄로 남겨 tools/selftest/charttest.py가 따로 계산한 시각과 대조한다. 소리는 나지 않고, 기록은 커스텀 곡이라 저장되지 않는다.
    /// </summary>
    internal static class SmokeTest
    {
        // charttest.py가 만드는 시험 곡 폴더. 없으면 hwa의 첫 곡부터 차례로 고른다.
        private const string TestSongFolder = "000 charttest";
        private const float TickSeconds = 0.25f, ScreenTimeoutSeconds = 120f, PlayTimeoutSeconds = 900f;

        // 타이틀에서 로비로 넘어가는 동안 곡 데이터를 읽는다. 그 전에 목록으로 가면 빈 목록이 뜬다.
        private const float LobbySeconds = 3.5f, ListSeconds = 30f, SelectSeconds = 10f;
        private const int ListReadyTicks = 6; // 목록에 곡이 뜬 채로 1.5초

        private const int MissGrade = 9; // 게임의 판정 번호(0~3)와 겹치지 않는 값

        private enum Step { Title, Lobby, List, Select, Playing, Done }

        private static readonly Dictionary<(int Lane, int Ms), int> Judged = new();
        private static Queue<HwaSongEntry> _songs;
        private static HwaSongEntry _song;
        private static float _enteredAt, _nextTick;
        private static int _listTicks, _selectTicks;
        private static Step _step;
        private static bool _muted, _played;

        public static void Begin(HarmonyLib.Harmony harmony)
        {
            try
            {
                harmony.Patch(AccessTools.Method(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.IngameLogic_OnNoteHit)),
                    postfix: new HarmonyMethod(typeof(SmokeTest), nameof(AfterNoteHit)));
                harmony.Patch(AccessTools.Method(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.IngameLogic_OnNoteMiss)),
                    postfix: new HarmonyMethod(typeof(SmokeTest), nameof(AfterNoteMiss)));
                _songs = new Queue<HwaSongEntry>(CustomTrackRegistry.Songs.OrderByDescending(song => song.FolderName == TestSongFolder));
                MelonLogger.Msg("[SmokeTest] 무인 점검을 시작합니다. 소리 없이 커스텀 곡 하나를 자동 연주합니다.");
                if (_songs.Count == 0) Finish(false, "커스텀 곡이 없음(hwa 폴더에 곡을 넣어 주세요)");
            }
            catch (Exception ex)
            {
                Finish(false, $"준비 실패: {ex}");
            }
        }

        public static void Update()
        {
            if (!_muted) Mute();
            float now = Time.unscaledTime;
            if (now < _nextTick || _step == Step.Done) return;
            _nextTick = now + TickSeconds;
            try
            {
                Application.runInBackground = true;
                Advance(SceneManager.GetCurrentScene()?.GetIl2CppType().Name, now - _enteredAt);
            }
            catch (Exception ex)
            {
                Finish(false, $"{_step} 단계에서 예외: {ex}");
            }
        }

        private static void Advance(string scene, float stayed)
        {
            switch (_step)
            {
                case Step.Title when scene == nameof(SceneLobby):
                    if (PressAnyKey()) Enter(Step.Lobby);
                    break;
                case Step.Title:
                    SkipIntro();
                    break;
                case Step.Lobby when stayed > LobbySeconds:
                    SceneManager.SceneTo<ScenePlayList>(SceneParameters.Empty.Cast<ISceneParameters>(), true);
                    Enter(Step.List);
                    break;
                case Step.List when scene == nameof(ScenePlayList):
                    // 탭이 만들어지기 전에 곡을 고르면 게임 안에서 예외가 난다. 시간만 재면 느린 PC에서 걸린다.
                    _listTicks = IsListShown() ? _listTicks + 1 : 0;
                    if (_listTicks < ListReadyTicks && stayed < ListSeconds) break;
                    // 안내 팝업은 닫으면 "본 것"으로 저장되므로 가리기만 한다.
                    PopupManager.HideAllPopup();
                    PopupManager.Instance.Blinder?.SetActive(false);
                    NextSong();
                    break;
                case Step.Select:
                    SelectSong(stayed);
                    break;
                case Step.Playing:
                    _played |= PlayState.IsPlaying;
                    if (_played && scene == nameof(ScenePlayResult)) FinishPlay();
                    break;
            }

            if (_step != Step.Done && stayed > (_played ? PlayTimeoutSeconds : ScreenTimeoutSeconds))
                Finish(false, $"{_step} 단계에서 더 나아가지 못함(화면: {scene ?? "없음"})");
        }

        private static void Enter(Step step)
        {
            _step = step;
            _enteredAt = Time.unscaledTime;
        }

        private static void SkipIntro()
        {
            var init = UnityEngine.Object.FindObjectOfType<SceneInit>();
            if (init == null) return;
            init.noticeSkip = true;
            init.isPVSkip = true;
            if (init.isPVSkipReady) init.ControlTimeline.StopTimeline();
        }

        // 타이틀이 준비되기 전에 누르면 게임 안에서 예외가 난다. 받아들여질 때까지 다시 누른다.
        private static bool PressAnyKey()
        {
            try
            {
                UnityEngine.Object.FindObjectOfType<SceneLobby>().PressAnyKey();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool IsListShown()
        {
            try
            {
                return UnityEngine.Object.FindObjectOfType<ScenePlayList>()?.CurrentPlayListTrackPC?.Track != null;
            }
            catch (Exception)
            {
                return false; // 화면이 아직 만들어지는 중
            }
        }

        private static void NextSong()
        {
            if (_songs.Count == 0)
            {
                Finish(false, "곡 목록에서 고를 수 있는 커스텀 곡이 없음(목록의 키 수 탭이 곡과 다르면 곡이 나오지 않습니다)");
                return;
            }

            var list = UnityEngine.Object.FindObjectOfType<ScenePlayList>();
            var view = list?.ControlPlayListScrollViewPC;
            if (view == null) return;
            _song = _songs.Dequeue();
            _selectTicks = 0;
            view.SetCategoryAndTrackID(CustomSongListPatches.CustomCategoryKey, _song.TrackId);
            Enter(Step.Select);
        }

        private static void SelectSong(float stayed)
        {
            if (++_selectTicks <= 4) return; // 목록이 옮겨 갈 틈
            var list = UnityEngine.Object.FindObjectOfType<ScenePlayList>();
            if (list == null) return;
            var current = list.CurrentPlayListTrackPC?.Track;
            if (current != null && current.TrackID == _song.TrackId)
            {
                Enter(Step.Playing);
                list.GameStart();
            }
            else if (stayed > SelectSeconds)
            {
                NextSong();
            }
            else if (current != null && _selectTicks % 4 == 0)
            {
                // 이미 CUSTOM 탭이면 위 함수가 곡을 옮기지 않는다. 목록을 한 칸씩 내린다.
                var view = list.ControlPlayListScrollViewPC;
                view.StartCoroutine(view.MoveNextItem());
            }
        }

        private static void FinishPlay()
        {
            File.WriteAllLines(Path.Combine(MelonEnvironment.UserDataDirectory, "playtest-notes.txt"),
                Judged.Select(note => string.Create(CultureInfo.InvariantCulture, $"{note.Key.Lane} {note.Key.Ms} {note.Value}")));
            int notBest = Judged.Values.Count(grade => grade != 0);
            Finish(Judged.Count > 0 && notBest == 0, $"'{_song.Title}' 연주를 마침, 판정된 노트 {Judged.Count}개, 최고 판정이 아닌 노트 {notBest}개");
        }

        private static void Finish(bool ok, string detail)
        {
            _step = Step.Done;
            string line = $"[SmokeTest] {(ok ? "PASS" : "FAIL")} — {detail}";
            if (ok) MelonLogger.Msg(line);
            else MelonLogger.Error(line);
        }

        // FMOD 마스터 음소거. 게임 설정에는 저장되지 않는다.
        private static void Mute()
        {
            if (!RuntimeManager.IsInitialized) return;
            if (RuntimeManager.CoreSystem.getMasterChannelGroup(out ChannelGroup master) == RESULT.OK)
                _muted = master.setMute(true) == RESULT.OK;
        }

        // 롱노트는 누름·유지·뗌이 여러 번 오므로 노트마다 가장 나쁜 판정 하나만 남긴다. 0이 최고 판정이다.
        private static void AfterNoteHit(IngameLogic.NoteHitEventArgs e) => Record(e, e?.GradeIndex ?? 0);

        // 놓친 노트는 판정 이벤트로 오지 않는다.
        private static void AfterNoteMiss(IngameLogic.NoteMissEventArgs e) => Record(e, MissGrade);

        private static void Record(IngameLogic.NoteEventArgs e, int grade)
        {
            var note = e?.NoteInfo;
            if (note == null) return;
            var key = (note.Lane, note.TimeMilliseconds);
            Judged[key] = Math.Max(grade, Judged.GetValueOrDefault(key));
        }
    }
}
