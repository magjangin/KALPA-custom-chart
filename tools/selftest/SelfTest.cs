using System.Globalization;
using System.Text;
using HarmonyLib;
using Il2CppGameBase.UI;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Features;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(KalpaSelfTest.Probe), "KalpaSelfTest", "1.0.0", "화영왕")]
[assembly: MelonGame("QueseraGames", "KALPA CosmicSymphony")]

namespace KalpaSelfTest
{
    /// <summary>
    /// 실기 점검 도구. 환경 변수 KALPA_CC_SELFTEST=1 일 때만 움직인다.
    /// KALPA_CC_SELFTEST_DIR 폴더의 cmd.txt 를 0.2초마다 읽어 한 줄씩 실행하고(읽은 뒤 지움) 결과를 로그에 [SelfTest] 로 남긴다.
    ///   state            지금 장면 이름
    ///   key              타이틀의 "아무 키나 누르기"
    ///   list             곡 목록으로 이동
    ///   start N          커스텀 곡 N번(0부터)을 목록에서 고르고 게임의 시작 함수로 시작. 커스텀 곡이 아니면 거부한다.
    ///   hide             떠 있는 안내 팝업을 닫지 않고 가린다(닫으면 "본 것"으로 저장된다)
    ///   rec NAME / stop  노트마다 매 프레임 그려진 위치·길이·투명도를 NAME.csv 로 기록 / 저장
    ///   pause / resume   일시정지 / 해제
    ///   next             결과 화면에서 목록으로(마라톤이면 다음 곡)
    /// </summary>
    public class Probe : MelonMod
    {
        private static bool _on;
        private static string _dir;
        private static float _nextPoll;
        private static StringBuilder _rec;
        private static string _recName;
        private static int _frame;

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
            if (!_on || Time.unscaledTime < _nextPoll) return;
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
                case "key": Find<SceneLobby>().PressAnyKey(); return "ok";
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
                case "hide": PopupManager.HideAllPopup(); return "팝업을 닫지 않고 가림";
                case "rec": _rec = new StringBuilder("frame,ms,panelY,top,pps,id,lane,noteMs,x,y,h,alpha,status,drawn,audioMs,playMs\n"); _recName = a[1]; _frame = 0; return "기록 시작";
                case "stop": return Save();
                case "pause": Find<SceneGamePlay>().SetPause(true); return "ok";
                case "resume": Find<SceneGamePlay>().UnPause(); return "ok";
                case "next": MelonCoroutines.Start(Il2CppRoutine(Find<ScenePlayResult>())); return "ok";
                default: return "모르는 명령";
            }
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
                if (i < 5 || cur == null || cur.TrackID != id) continue;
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
