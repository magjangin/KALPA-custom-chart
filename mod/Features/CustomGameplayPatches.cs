using System;
using HarmonyLib;
using Il2CppGameBase;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.Api;
using Il2CppKalpaCosmicSymphony.Models;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using MelonLoader;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Hooks chart loading (ApiDownloadTrackMapBinary / ControlIngameNotePanelLogic.Setup),
    /// play-scene lifecycle, judgment collection, AllPerfect, and custom note skins.
    /// Audio/preview hooks live in CustomAudioPatches; Save Guard and Marathon hooks live in CustomGuardAndMarathonPatches.
    /// </summary>
    public static class CustomGameplayPatches
    {
        internal static bool IsActiveCustomPlay => HwaSongEntry.IsCustomTrackId(CustomTrackRegistry.ActiveCustomTrackId);

        [HarmonyPatch(typeof(WebRequest), nameof(WebRequest.Send))]
        private static class Patch_WebRequest_Send
        {
            private static bool Prefix(WebRequest __instance, Il2CppSystem.Action<WebResponse> onFinished, ref Il2CppSystem.Collections.IEnumerator __result)
            {
                var mapApi = __instance?.TryCast<ApiDownloadTrackMapBinary>();
                if (mapApi == null || !CustomTrackRegistry.TryGetMapByFile(mapApi.filename, out var song, out var slot))
                    return true;

                try
                {
                    ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));
                    var patternMap = PatternMapBuilder.Build(slot.Data, slot.LaneType, ModConfig.AudioOffsetMs);
                    Il2CppStructArray<byte> bytes = patternMap.ToBytes();

                    mapApi.Data = bytes;
                    mapApi.IsCache = true;
                    mapApi.isDone = true;
                    mapApi.isDownloading = false;

                    var resp = new WebResponse(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<WebResponse>.NativeClassPtr));
                    resp._IsNetworkSucceed_k__BackingField = true;
                    resp._IsSucceed_k__BackingField = true;
                    resp._ResponseCode_k__BackingField = 200;
                    resp._State_k__BackingField = 0;
                    mapApi.Response = resp;

                    onFinished?.Invoke(resp);
                    __result = new Il2CppSystem.Collections.ArrayList().GetEnumerator();

                    if (ModConfig.DebugLog)
                        MelonLogger.Msg($"[CustomGameplay] Supplied local PatternMap bytes ({bytes.Length} B) for '{song.Title}'.");
                    return false;
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"[CustomGameplay] Local ApiDownloadTrackMapBinary supply failed: {ex}");
                    return true;
                }
            }
        }

        private static void EnsureCustomContextFromScene(SceneGamePlay scene, Track trackOverride = null)
        {
            Track t = trackOverride ?? scene?.track;
            long tid = t != null ? t.TrackID : 0;
            long mid = scene?.map != null ? scene.map.MapID : (scene != null ? scene.mapID : 0);

            if (tid != 0)
                CustomTrackRegistry.ActiveCustomTrackId = tid;
            if (mid != 0)
                CustomTrackRegistry.ActiveCustomMapId = mid;

            if (tid != 0 && CustomTrackRegistry.TryGetSongByTrackId(tid, out var song))
            {
                CustomAudioManager.StopPreview();
                if (!CustomAudioManager.IsBgmLoaded && CustomAudioManager.LoadBgm(song.AudioPath))
                {
                    if (scene != null && CustomAudioManager.BgmLengthMs > 0)
                    {
                        scene.audioLengthInt = (int)CustomAudioManager.BgmLengthMs;
                        scene.audioLength = CustomAudioManager.BgmLengthMs / 1000f;
                    }
                    MelonLogger.Msg($"[CustomGameplay] Loaded custom BGM for '{song.Title}' ({CustomAudioManager.BgmLengthMs} ms, trackId={tid}, mapId={mid}).");
                }

                if (song.HasVideo && ModConfig.EnableCinema && !CustomCinema.IsActive)
                    CustomCinema.Prepare(scene, song);
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.OnInit))]
        private static class Patch_SceneGamePlay_OnInit
        {
            private static void Postfix(SceneGamePlay __instance)
            {
                ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));
                CustomAudioManager.UnloadBgm();
                CustomTrackRegistry.ActiveCustomTrackId = 0;
                CustomTrackRegistry.ActiveCustomMapId = 0;
                EnsureCustomContextFromScene(__instance);
                CustomNoteSkin.PrepareForPlay();

                HwaSongEntry song = null;
                bool isCustom = CustomTrackRegistry.ActiveCustomTrackId != 0 &&
                                CustomTrackRegistry.TryGetSongByTrackId(CustomTrackRegistry.ActiveCustomTrackId, out song);
                CustomMarathon.OnPlayStarting(__instance, song, isCustom);
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.Load))]
        private static class Patch_SceneGamePlay_Load
        {
            private static void Prefix(SceneGamePlay __instance, Track track)
            {
                ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));
                EnsureCustomContextFromScene(__instance, track);
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.LoadBank))]
        private static class Patch_SoundManager_LoadBank
        {
            private static bool Prefix(string key)
            {
                if (!string.IsNullOrEmpty(key) && key.Contains(HwaSongEntry.CustomPrefix, StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.UnloadBank))]
        private static class Patch_SoundManager_UnloadBank
        {
            private static bool Prefix(string key)
            {
                if (!string.IsNullOrEmpty(key) && key.Contains(HwaSongEntry.CustomPrefix, StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.GetSfx))]
        private static class Patch_SoundManager_GetSfx
        {
            private static bool Prefix(string soundName, ref Il2CppFMOD.Studio.EventInstance __result)
            {
                if (!string.IsNullOrEmpty(soundName) && soundName.Contains(HwaSongEntry.CustomPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    __result = default;
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(ControlIngamePlayVisualPartsManager), nameof(ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync))]
        private static class Patch_PlayVisualPartsManager_LoadSet
        {
            private static void Prefix(ControlIngamePlayVisualPartsManager __instance)
            {
                if (__instance == null || !ModConfig.EnableCinema)
                    return;

                if (CustomTrackRegistry.TryGetSongByTrackId(CustomTrackRegistry.ActiveCustomTrackId, out var song) && song.HasVideo)
                {
                    __instance.AddNotLoadPlayVisualPartsType(PlayVisualPartsType.BACKGROUND);
                    if (ModConfig.DebugLog)
                        MelonLogger.Msg($"[CustomCinema] Skipped default PlayVisualParts BACKGROUND for '{song.Title}'.");
                }
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.LoadPlayBGM))]
        private static class Patch_SceneGamePlay_LoadPlayBGM
        {
            private static bool Prefix(SceneGamePlay __instance, Track track)
            {
                CustomAudioManager.UnloadBgm();
                CustomTrackRegistry.ActiveCustomTrackId = track != null ? track.TrackID : 0;
                CustomTrackRegistry.ActiveCustomMapId = __instance != null ? __instance.mapID : 0;

                if (track == null || !CustomTrackRegistry.TryGetSongByTrackId(track.TrackID, out var song))
                    return true;

                CustomAudioManager.StopPreview();

                if (!CustomAudioManager.IsBgmLoaded && CustomAudioManager.LoadBgm(song.AudioPath))
                {
                    if (__instance != null && CustomAudioManager.BgmLengthMs > 0)
                    {
                        __instance.audioLengthInt = (int)CustomAudioManager.BgmLengthMs;
                        __instance.audioLength = CustomAudioManager.BgmLengthMs / 1000f;
                    }
                    MelonLogger.Msg($"[CustomGameplay] Custom BGM ready for '{song.Title}' ({CustomAudioManager.BgmLengthMs} ms).");
                }
                else if (!CustomAudioManager.IsBgmLoaded)
                {
                    MelonLogger.Warning($"[CustomGameplay] No audio file for '{song.Title}' (AudioPath='{song.AudioPath}').");
                }

                ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));
                CustomCinema.Prepare(__instance, song);

                // Skip SoundManager.LoadBank(track.AudioFileName) for custom tracks
                return false;
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.InitUI))]
        private static class Patch_SceneGamePlay_InitUI
        {
            private static void Postfix(SceneGamePlay __instance)
            {
                ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));
                EnsureCustomContextFromScene(__instance);

                if (CustomTrackRegistry.TryGetSongByTrackId(CustomTrackRegistry.ActiveCustomTrackId, out var song) &&
                    song.HasVideo && ModConfig.EnableCinema)
                {
                    if (!CustomCinema.IsActive)
                        CustomCinema.Prepare(__instance, song);
                    else
                        CustomCinema.EnsureLayerOrder();
                }
                else if (ModConfig.DebugLog && __instance?.ControlIngameBase?.UI != null)
                {
                    CustomCinema.DumpPlaySceneHierarchy(__instance.ControlIngameBase.UI);
                }
            }
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Setup))]
        private static class Patch_NotePanelLogic_Setup
        {
            private static void Prefix(ControlIngameNotePanelLogic __instance, ref PatternMap patternMap, string laneType, ref bool autoMode)
            {
                ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));

                SceneGamePlay scene = null;
                if (CustomTrackRegistry.ActiveCustomMapId == 0 || CustomTrackRegistry.ActiveCustomTrackId == 0)
                {
                    scene = UnityEngine.Object.FindObjectOfType<SceneGamePlay>();
                    if (scene != null)
                        EnsureCustomContextFromScene(scene);
                }

                if (IsInSceneGamePlay(__instance, scene))
                {
                    if (ModConfig.AutoPlay)
                        autoMode = true;
                }
                else
                {
                    string versus = VersusSceneName();
                    if (versus != null)
                        autoMode = false; // these scenes upload the result, so nothing may play for the user here
                    if (ModConfig.AutoPlay)
                        MelonLogger.Msg($"[AutoPlay] {versus ?? "연습·튜토리얼"}에서는 오토 플레이가 자동으로 꺼집니다. 일반 플레이에서는 다시 켜집니다.");
                }

                if (CustomTrackRegistry.TryGetMapById(CustomTrackRegistry.ActiveCustomMapId, out var song, out var slot))
                {
                    patternMap = PatternMapBuilder.Build(slot.Data, laneType, ModConfig.AudioOffsetMs);
                    MelonLogger.Msg($"[CustomGameplay] Injected '{song.Title}' ({slot.Format}, {slot.Data.Notes.Count} notes, {laneType}, auto={autoMode}, cinema={song.HasVideo && ModConfig.EnableCinema}).");
                }
            }

            private static void Postfix(ControlIngameNotePanelLogic __instance, string laneType)
            {
                PlayState.BeginPlay(__instance, laneType); // reads the original judgment ranges, so it has to run first
                if (ModConfig.AllPerfect && IsInSceneGamePlay(__instance))
                    ApplyAllPerfect(__instance.ingameLogic);
            }
        }

        /// <summary>
        /// The game invokes this through a delegate for every lane event, autoplay included. Do not hook
        /// ControlIngameNotePanelLogic.PressAction instead: it is inlined when one frame has 2 or more inputs.
        /// </summary>
        [HarmonyPatch(typeof(ControlIngameActionManager), nameof(ControlIngameActionManager.ActionPress))]
        private static class Patch_IngameActionManager_ActionPress
        {
            private static void Postfix(int lane, bool isPress) => PlayState.SetLanePressed(lane, isPress);
        }

        /// <summary>
        /// IngameLogic.Hit is inlined into AddInput and Seek (build 27654747), so a patch on it never runs. AllPerfect therefore widens
        /// the best grade up to the last range that still counts as a hit; index 3 is the game's "too early / too late" miss.
        /// The game's config objects are static and shared, so this play gets its own copy.
        /// </summary>
        private static void ApplyAllPerfect(IngameLogic logic)
        {
            try
            {
                var original = logic?.config;
                var grades = original?.gradeConfigs;
                if (grades == null || grades.Length == 0)
                    return;

                int widest = 0;
                for (int i = 0; i < grades.Length && i < MissGradeIndex; i++)
                    widest = Math.Max(widest, grades[i].RangeTimeMilliseconds);

                var copy = new Il2CppReferenceArray<IngameLogicConfig.GradeConfig>(grades.Length);
                for (int i = 0; i < grades.Length; i++)
                {
                    var g = grades[i];
                    copy[i] = new IngameLogicConfig.GradeConfig(i == 0 ? widest : g.RangeTimeMilliseconds, g.ScoreMultiply, g.PreserveCombo)
                    {
                        _Positive_k__BackingField = g.Positive,
                    };
                }
                logic.config = new IngameLogicConfig(copy, original.MaxBaseScore);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[AllPerfect] Could not change the judgment ranges: {ex.Message}");
            }
        }

        private const int MissGradeIndex = 3;

        /// <summary>
        /// AutoPlay and AllPerfect only work here: ghost and multiplayer scenes upload results without going through the save guard below.
        /// Compare the panel itself. Its own ControlIngameBase is still null in a Setup prefix.
        /// </summary>
        private static bool IsInSceneGamePlay(ControlIngameNotePanelLogic logic, SceneGamePlay cachedScene = null)
        {
            var scene = cachedScene ?? UnityEngine.Object.FindObjectOfType<SceneGamePlay>();
            var scenePanel = scene?.ControlIngameBase?.ControlIngameNotePanelLogic;
            return scenePanel != null && logic != null && scenePanel.Pointer == logic.Pointer;
        }

        /// <summary>Name of the ghost or multiplayer scene that is open, or null.</summary>
        private static string VersusSceneName()
            => UnityEngine.Object.FindObjectOfType<SceneMultiPlay>() != null ? "멀티 플레이"
             : UnityEngine.Object.FindObjectOfType<SceneGhostPlay>() != null ? "고스트 플레이"
             : null;

        // Time of the input AddInput is handling right now (ms), or null outside of it (e.g. a hold that Seek completes).
        private static int? _currentInputMs;

        [HarmonyPatch(typeof(IngameLogic), nameof(IngameLogic.AddInput))]
        private static class Patch_IngameLogic_AddInput
        {
            private static void Prefix(int timeMilliSeconds) => _currentInputMs = timeMilliSeconds;
            private static void Finalizer() => _currentInputMs = null;
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.IngameLogic_OnNoteHit))]
        private static class Patch_NotePanelLogic_OnNoteHit
        {
            private static void Postfix(IngameLogic.NoteHitEventArgs e)
            {
                // Skip intermediate long-note hold ticks so JudgmentBar tracks actual hit/release timing
                if (!ModConfig.EnableJudgmentBar || e == null || (e.LongIng && !e.LongEnd))
                    return;

                // For a press the event already carries input time - note time. For a release it carries 0.
                int deltaMs = e.TimeMilliseconds;
                if (e.LongEnd)
                {
                    var note = e.NoteInfo;
                    if (_currentInputMs == null || note == null)
                        return;
                    deltaMs = _currentInputMs.Value - (note.TimeMilliseconds + note.ParameterA);
                }
                JudgmentBar.RegisterHit(deltaMs, e.GradeIndex);
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.UnLoadPlayBGM))]
        private static class Patch_SceneGamePlay_UnLoadPlayBGM
        {
            private static void Postfix()
            {
                CustomAudioManager.UnloadBgm();
                CustomCinema.Cleanup();
                PlayState.EndPlay();
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.OnClose))]
        private static class Patch_SceneGamePlay_OnClose
        {
            private static void Postfix()
            {
                CustomAudioManager.UnloadBgm();
                CustomCinema.Cleanup();
                PlayState.EndPlay();
                CustomTrackRegistry.ActiveCustomTrackId = 0;
                CustomTrackRegistry.ActiveCustomMapId = 0;
            }
        }

        [HarmonyPatch(typeof(ControlIngameNote), nameof(ControlIngameNote.Setup))]
        private static class Patch_ControlIngameNote_Setup
        {
            private static void Postfix(ControlIngameNote __instance) => CustomNoteSkin.ApplyToNote(__instance);
        }
    }
}
