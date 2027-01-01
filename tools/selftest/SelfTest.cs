using System.Globalization;
using System.Text;
using HarmonyLib;
using Il2CppFMOD;
using Il2CppFMODUnity;
using Il2CppGameBase.UI;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[assembly: MelonInfo(typeof(KalpaSelfTest.Probe), "KalpaSelfTest", "1.0.0", "화영왕")]
[assembly: MelonGame("QueseraGames", "KALPA CosmicSymphony")]

namespace KalpaSelfTest
{
    /// <summary>
    /// 실기 점검 도구. 환경 변수 KALPA_CC_SELFTEST=1 일 때만 움직인다.
    /// KALPA_CC_SELFTEST_DIR 폴더의 cmd.txt 를 0.2초마다 읽어 한 줄씩 실행하고(읽은 뒤 지움) 결과를 로그에 [SelfTest] 로 남긴다.
    ///   state            지금 장면 이름
    ///   skip             시작 안내와 소개 영상 건너뛰기(SceneLobby 가 될 때까지 기다린 뒤 key)
    ///   key              타이틀의 "아무 키나 누르기"
    ///   list             곡 목록으로 이동
    ///   start N          커스텀 곡 N번(0부터)을 목록에서 고르고 게임의 시작 함수로 시작. 커스텀 곡이 아니면 거부한다.
    ///   hide             떠 있는 안내 팝업을 닫지 않고 가린다(닫으면 "본 것"으로 저장된다)
    ///   rec NAME / stop  노트마다 매 프레임 그려진 위치·길이·투명도를 NAME.csv 로 기록 / 저장
    ///   pause / resume   일시정지 / 해제
    ///   next             결과 화면에서 목록으로(마라톤이면 다음 곡)
    ///   cinema           시네마 영상의 재생 상태와 음악과의 시각 차이, 화면에서 차지하는 자리, 배경 밝기 층
    ///   keys             마지막으로 물은 뒤 레인마다 키뷰어가 켜진 횟수, 켜진 프레임 수, 가장 길게 켜진 시간(ms)
    ///   gear             감상 모드의 기어·글자 숨기기를 지금 다시 부른다
    ///   tree N           플레이 화면의 층 구조를 N단계까지 tree.txt 로 저장(투명도, 캔버스, 렌더러 표시)
    ///   alpha V 경로     그 층(캔버스 뿌리부터 / 로 이은 경로)의 투명도를 V 로 바꿔 본다
    ///   quit             게임 종료
    /// 화면은 창 밖에서 PrintWindow 로 찍는다(tools/selftest/drive.py). ScreenCapture 는 인터롭에서 MissingMethodException 이 난다.
    /// 켜져 있는 동안 소리는 나지 않는다(FMOD 마스터 음소거, 저장되지 않음).
    /// </summary>
    public class Probe : MelonMod
    {
        private static bool _on;
        private static string _dir;
        private static float _nextPoll;
        private static StringBuilder _rec;
        private static string _recName;
        private static int _frame;
        private static bool _muted;
        private static readonly int[] KeyOns = new int[8], KeyFrames = new int[8];
        private static readonly float[] KeySince = new float[8], KeyLongest = new float[8];
        private static readonly bool[] KeyWas = new bool[8];

        private sealed class Seen { public ControlIngameNote Note; public PanelNoteInfo Info; public int Time, Lane, Id; public CanvasGroup Group; public bool Shown; }
        private static readonly Dictionary<IntPtr, Seen> Notes = new();
        private static int _ids;

        public override void OnInitializeMelon()
        {
            _on = Environment.GetEnvironmentVariable("KALPA_CC_SELFTEST") == "1";
            _dir = Environment.GetEnvironmentVariable("KALPA_CC_SELFTEST_DIR");
            if (!_on || string.IsNullOrEmpty(_dir)) { _on = false; return; }
            Directory.CreateDirectory(_dir);
            HarmonyInstance.Patch(AccessTools.Method(typeof(ControlIngameNote), nameof(ControlIngameNote.Show)), postfix: new HarmonyMethod(typeof(Probe), nameof(AfterShow)) { priority = HarmonyLib.Priority.Last });
            HarmonyInstance.Patch(AccessTools.Method(typeof(ControlIngameNote), nameof(ControlIngameNote.Hide)), postfix: new HarmonyMethod(typeof(Probe), nameof(AfterHide)) { priority = HarmonyLib.Priority.Last });
            HarmonyInstance.Patch(AccessTools.Method(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Update)), postfix: new HarmonyMethod(typeof(Probe), nameof(AfterUpdate)) { priority = HarmonyLib.Priority.Last });
            Say("ready");
        }

        private static void Say(string s) => MelonLogger.Msg("[SelfTest] " + s);

        public override void OnUpdate()
        {
            if (!_on) return;
            if (!_muted) Mute();
            if (PlayState.IsPlaying) CountKeys();
            if (Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + 0.2f;
            Application.runInBackground = true;
            string path = Path.Combine(_dir, "cmd.txt");
            if (!File.Exists(path)) return;
            string[] lines;
            try { lines = File.ReadAllLines(path); File.Delete(path); } catch (IOException) { return; }
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try { Say(line.Trim() + " -> " + Run(line.Trim().Split(' '))); }
                catch (Exception ex) { Say(line + " -> 실패: " + ex); }
            }
        }

        private static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindObjectOfType<T>();

        private static string Run(string[] a)
        {
            switch (a[0])
            {
                case "state":
                {
                    var s = SceneManager.GetCurrentScene();
                    var play = Find<SceneGamePlay>();
                    return $"{s?.GetIl2CppType().Name ?? "없음"} playing={PlayState.IsPlaying} t={PlayState.ActivePanelLogic?.ingameLogic?.TimeMilliseconds} paused={play?.isPaused?.Value} 추적={Notes.Count}";
                }
                case "skip":
                {
                    var init = Find<SceneInit>();
                    if (init == null) return "첫 화면이 아님";
                    init.noticeSkip = true; init.isPVSkip = true; if (init.isPVSkipReady) init.ControlTimeline.StopTimeline();
                    return $"안내={init.isInputSkipReady} 영상={init.isPVSkipReady}";
                }
                case "key": Find<SceneLobby>().PressAnyKey(); return "ok";
                case "list" when Find<SceneInit>() != null: return "아직 첫 화면이라 이동하지 않음(준비가 덜 돼 빈 목록이 뜬다)";
                case "list": SceneManager.SceneTo<ScenePlayList>(SceneParameters.Empty.Cast<ISceneParameters>(), true); return "ok";
                case "start":
                {
                    Notes.Clear();
                    var list = Find<ScenePlayList>();
                    if (list == null) return "곡 목록이 아님";
                    long id = CustomTrackRegistry.Songs[int.Parse(a[1])].TrackId;
                    if (!HwaSongEntryIsCustom(id)) return "커스텀 곡이 아님";
                    list.ControlPlayListScrollViewPC.SetCategoryAndTrackID(CustomSongListPatches.CustomCategoryKey, id);
                    MelonCoroutines.Start(StartWhenSelected(list, id));
                    return "곡 " + id;
                }
                case "hide": PopupManager.HideAllPopup(); PopupManager.Instance.Blinder?.SetActive(false); return "팝업을 닫지 않고 가림";
                case "rec": _rec = new StringBuilder("frame,ms,panelY,top,pps,id,lane,noteMs,x,y,h,alpha,status,drawn,audioMs,playMs\n"); _recName = a[1]; _frame = 0; return "기록 시작";
                case "stop": return Save();
                case "pause": Find<SceneGamePlay>().ForcePause(); return "ok"; // SetPause만 부르면 isPaused가 그대로라 재개가 안 된다
                case "resume": Find<SceneGamePlay>().IngamePause.OnEventResume(); return "ok"; // UnPause만 부르면 일시정지 창이 남는다
                case "gear": CustomCinema.ApplyCinemaModeUi(Find<SceneGamePlay>()); return $"감상 모드={ModConfig.CinemaMode}";
                case "next": MelonCoroutines.Start(Il2CppRoutine(Find<ScenePlayResult>())); return "ok";
                case "cinema": return CinemaState();
                case "keys":
                {
                    string r = string.Join(" | ", Enumerable.Range(0, Math.Clamp(PlayState.LaneCount, 4, 5)).Select(i => $"{i + 1}번 {KeyOns[i]}회 {KeyFrames[i]}프레임 최장 {KeyLongest[i] * 1000f:F0}"));
                    Array.Clear(KeyOns, 0, 8); Array.Clear(KeyFrames, 0, 8); Array.Clear(KeyLongest, 0, 8);
                    return r;
                }
                case "tree":
                {
                    var sb = new StringBuilder();
                    Tree(sb, Find<SceneGamePlay>().ControlIngameBase.UI.transform.root, 0, int.Parse(a[1]));
                    File.WriteAllText(Path.Combine(_dir, "tree.txt"), sb.ToString());
                    return "tree.txt";
                }
                case "alpha":
                {
                    var t = Find<SceneGamePlay>().ControlIngameBase.UI.transform.root.Find(string.Join(' ', a.Skip(2)));
                    if (t == null) return "없는 경로";
                    var g = t.GetComponent<CanvasGroup>();
                    if (g == null) g = t.gameObject.AddComponent<CanvasGroup>();
                    float old = g.alpha; g.alpha = float.Parse(a[1], CultureInfo.InvariantCulture);
                    return $"{old} -> {g.alpha}";
                }
                case "quit": Application.Quit(); return "종료";
                default: return "모르는 명령";
            }
        }

        private static void Mute()
        {
            if (!RuntimeManager.IsInitialized) return;
            if (RuntimeManager.CoreSystem.getMasterChannelGroup(out ChannelGroup master) != RESULT.OK) return;
            _muted = master.setMute(true) == RESULT.OK;
            if (_muted) Say("무음");
        }

        private static void Tree(StringBuilder sb, Transform t, int depth, int max)
        {
            var g = t.GetComponent<CanvasGroup>();
            var c = t.GetComponent<Canvas>();
            var graphic = t.GetComponent<Graphic>();
            sb.Append(' ', depth * 2).Append(t.name).Append(t.gameObject.activeInHierarchy ? "" : " [꺼짐]");
            if (g != null) sb.Append(CultureInfo.InvariantCulture, $" 그룹={g.alpha:F2}{(g.ignoreParentGroups ? "(부모 무시)" : "")}");
            if (c != null) sb.Append($" 캔버스={c.renderMode}/{c.sortingOrder}{(c.overrideSorting ? "(따로)" : "")}");
            if (graphic != null) sb.Append(CultureInfo.InvariantCulture, $" {graphic.GetIl2CppType().Name}={graphic.color.a:F2}");
            var drawn = t.GetComponent<Renderer>();
            if (drawn != null) sb.Append($" {drawn.GetIl2CppType().Name}");
            sb.Append('\n');
            if (depth < max) for (int i = 0; i < t.childCount; i++) Tree(sb, t.GetChild(i), depth + 1, max);
        }

        private static void CountKeys()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < 8; i++)
            {
                bool down = PlayState.LanePressed[i];
                if (down && !KeyWas[i]) { KeyOns[i]++; KeySince[i] = now; }
                if (down) { KeyFrames[i]++; KeyLongest[i] = Math.Max(KeyLongest[i], now - KeySince[i]); }
                KeyWas[i] = down;
            }
        }

        private static T Field<T>(string name) where T : class => AccessTools.Field(typeof(CustomCinema), name).GetValue(null) as T;

        private static string CinemaState()
        {
            var player = Field<VideoPlayer>("_player"); var image = Field<RawImage>("_rawImage");
            if (player == null || image == null) return "영상 없음";
            int audio = CustomAudioManager.TryGetBgmPositionMs(out int ms) ? ms : -1;
            var rect = image.rectTransform; var size = rect.rect; var parent = rect.parent;
            var ui = Find<SceneGamePlay>()?.ControlIngameBase?.UI; var dim = ui?.ImageBackgroundBrightness;
            return string.Format(CultureInfo.InvariantCulture,
                "준비={0} 재생={1} {2}x{3} 영상={4:F3}s/{5:F2}s 음악={6}ms 차이={7:F0}ms 크기={8:F0}x{9:F0} 부모='{10}' 순서={11}/{12} 밝기층={13} 밝기설정={14}",
                player.isPrepared, player.isPlaying, player.width, player.height, player.time, player.length, audio, player.time * 1000.0 - audio,
                size.width, size.height, parent?.name, rect.GetSiblingIndex() + 1, parent?.childCount,
                dim == null ? "없음" : $"{dim.gameObject.activeInHierarchy} 불투명도={dim.color.a.ToString("F2", CultureInfo.InvariantCulture)}", Global.User?.UserSettingInfo?.BackgroundBrightness);
        }

        private static bool HwaSongEntryIsCustom(long id) => KalpaCustomChartMod.Loaders.HwaSongEntry.IsCustomTrackId(id);

        private static System.Collections.IEnumerator Il2CppRoutine(ScenePlayResult r)
        {
            r.StartCoroutine(r.MoveSceneToPlayListAsync());
            yield break;
        }

        private static System.Collections.IEnumerator StartWhenSelected(ScenePlayList list, long id)
        {
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForSeconds(0.2f);
                var cur = list.CurrentPlayListTrackPC?.Track;
                if (i < 5 || cur == null) continue;
                if (cur.TrackID != id)
                {
                    // 이미 CUSTOM 탭이면 위 함수가 곡을 옮기지 않는다. 목록을 한 칸씩 내린다.
                    var view = list.ControlPlayListScrollViewPC;
                    if (i % 4 == 0) view.StartCoroutine(view.MoveNextItem());
                    continue;
                }
                Say($"고른 곡: {cur.TrackID}, 시작");
                list.GameStart();
                yield break;
            }
            Say("곡이 골라지지 않아 시작하지 않음: " + list.CurrentPlayListTrackPC?.Track?.TrackID);
        }

        private static string Save()
        {
            if (_rec == null) return "기록 없음";
            File.WriteAllText(Path.Combine(_dir, _recName + ".csv"), _rec.ToString());
            string r = $"{_recName}.csv {_frame}프레임"; _rec = null; return r;
        }

        private static void AfterShow(ControlIngameNote __instance, PanelNoteInfo panelNoteInfo)
        {
            if (!_on || __instance is null) return;
            if (!Notes.TryGetValue(__instance.Pointer, out var n)) Notes[__instance.Pointer] = n = new Seen();
            n.Note = __instance; n.Info = panelNoteInfo; n.Shown = true; n.Id = ++_ids; n.Group = null;
            var t = panelNoteInfo?.TargetNote;
            n.Time = t?.TimeMilliseconds ?? -1; n.Lane = t?.Lane ?? 0;
        }

        private static void AfterHide(ControlIngameNote __instance)
        {
            if (_on && __instance is not null && Notes.TryGetValue(__instance.Pointer, out var n)) n.Shown = false;
        }

        private static void AfterUpdate(ControlIngameNotePanelLogic __instance)
        {
            if (!_on || !PlayState.IsPlaying) return;
            if (_rec == null) return;
            var inv = CultureInfo.InvariantCulture;
            var panel = __instance.ControlIngameBase?.GetRectNotePanel();
            if (panel is null) return;
            int ms = __instance.ingameLogic.TimeMilliseconds; float py = panel.anchoredPosition.y; float pps = __instance.GetPixelPerSecond();
            int audio = CustomAudioManager.TryGetBgmPositionMs(out int a) ? a : -1;
            _frame++;
            foreach (var n in Notes.Values)
            {
                if (!n.Shown || n.Note == null) continue;
                var r = n.Note.rect; var p = r.anchoredPosition;
                n.Group ??= n.Note.GetComponent<CanvasGroup>();
                float alpha = n.Group is null ? 1f : n.Group.alpha;
                _rec.Append(string.Format(inv, "{0},{1},{2:F3},{3:F2},{4:F2},{5},{6},{7},{8:F3},{9:F3},{10:F3},{11:F3},{12},{13:F3},{14},{15:F3}\n",
                    _frame, ms, py, __instance.topPos, pps, n.Id, n.Lane, n.Time, p.x, p.y, r.sizeDelta.y, alpha, (int)(n.Info?.Status ?? 0), p.y + py, audio, __instance.playTime * 1000.0));
            }
        }
    }
}
