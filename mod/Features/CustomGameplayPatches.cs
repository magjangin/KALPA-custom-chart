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
    /// FMOD custom BGM & preview playback, audio timeline sync, and Save Guard.
    /// </summary>
    public static class CustomGameplayPatches
    {
        private static bool IsActiveCustomPlay => HwaSongEntry.IsCustomTrackId(CustomTrackRegistry.ActiveCustomTrackId);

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

                if (ModConfig.CinemaMode)
                    CustomCinema.ApplyCinemaModeUi(__instance);
            }
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Setup))]
        private static class Patch_NotePanelLogic_Setup
        {
            private static void Prefix(ControlIngameNotePanelLogic __instance, ref PatternMap patternMap, string laneType, ref bool autoMode)
            {
                ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));

                if (CustomTrackRegistry.ActiveCustomMapId == 0 || CustomTrackRegistry.ActiveCustomTrackId == 0)
                {
                    var scene = UnityEngine.Object.FindObjectOfType<SceneGamePlay>();
                    if (scene != null)
                        EnsureCustomContextFromScene(scene);
                }

                if (ModConfig.AutoPlay || ModConfig.CinemaMode)
                {
                    if (IsInSceneGamePlay(__instance))
                        autoMode = true;
                    else
                        MelonLogger.Msg("[AutoPlay] Ignored: only normal play blocks record upload (not ghost, multiplayer, practice or tutorial).");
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
        private static bool IsInSceneGamePlay(ControlIngameNotePanelLogic logic)
        {
            var scenePanel = UnityEngine.Object.FindObjectOfType<SceneGamePlay>()?.ControlIngameBase?.ControlIngameNotePanelLogic;
            return scenePanel != null && logic != null && scenePanel.Pointer == logic.Pointer;
        }

        // Time of the input AddInput is handling right now (ms), or null outside of it (e.g. a hold that Seek completes).
        private static int? _currentInputMs;

        [HarmonyPatch(typeof(IngameLogic), nameof(IngameLogic.AddInput))]
        private static class Patch_IngameLogic_AddInput
        {
            private static void Prefix(int timeMilliSeconds) => _currentInputMs = timeMilliSeconds;
            private static void Postfix() => _currentInputMs = null;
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

        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventDescription), nameof(Il2CppFMOD.Studio.EventDescription.getLength))]
        private static class Patch_EventDescription_GetLength
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventDescription __instance, out int length, ref Il2CppFMOD.RESULT __result)
            {
                length = 0;
                if (!IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                length = CustomAudioManager.BgmLengthMs > 0 ? (int)CustomAudioManager.BgmLengthMs : 180000;
                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventInstance), nameof(Il2CppFMOD.Studio.EventInstance.getPlaybackState))]
        private static class Patch_EventInstance_GetPlaybackState
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventInstance __instance, out Il2CppFMOD.Studio.PLAYBACK_STATE state, ref Il2CppFMOD.RESULT __result)
            {
                state = Il2CppFMOD.Studio.PLAYBACK_STATE.STOPPED;
                if (!IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                state = CustomAudioManager.IsBgmPlaying()
                    ? Il2CppFMOD.Studio.PLAYBACK_STATE.PLAYING
                    : Il2CppFMOD.Studio.PLAYBACK_STATE.STOPPED;
                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventInstance), nameof(Il2CppFMOD.Studio.EventInstance.getTimelinePosition))]
        private static class Patch_EventInstance_GetTimelinePosition
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventInstance __instance, out int position, ref Il2CppFMOD.RESULT __result)
            {
                position = 0;
                if (!IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                if (!CustomAudioManager.IsBgmChannelActive && CustomAudioManager.IsBgmLoaded && !CustomAudioManager.IsBgmPaused)
                    CustomAudioManager.PlayBgm(false);

                if (CustomAudioManager.TryGetBgmPositionMs(out int posMs))
                    position = posMs > 0 ? posMs : 1;
                else
                    position = 1;

                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        /// <summary>
        /// The game stops its music with setPitch(0) (pause, game over, leaving) and starts it again with setPitch(1), which on resume
        /// comes after the 3 s rewind. A custom song's event handle is empty, so the same calls drive our music and video here.
        /// </summary>
        [HarmonyPatch(typeof(Il2CppFMOD.Studio.EventInstance), nameof(Il2CppFMOD.Studio.EventInstance.setPitch))]
        private static class Patch_EventInstance_SetPitch
        {
            private static bool Prefix(ref Il2CppFMOD.Studio.EventInstance __instance, float pitch, ref Il2CppFMOD.RESULT __result)
            {
                if (!PlayState.IsPlaying || !IsActiveCustomPlay || __instance.handle != IntPtr.Zero)
                    return true;

                // Other empty handles (a missing sound effect) also get pitch 1: they must not start the music while the game is stopped.
                if (pitch <= 0f)
                    SetCustomPlaybackPaused(true);
                else if (CustomAudioManager.IsBgmPaused && !PlayState.IsPaused && !PlayState.IsRewinding)
                    SetCustomPlaybackPaused(false);

                __result = Il2CppFMOD.RESULT.OK;
                return false;
            }
        }

        private static void SetCustomPlaybackPaused(bool paused)
        {
            if (CustomAudioManager.IsBgmChannelActive)
                CustomAudioManager.SetBgmPaused(paused);

            if (CustomCinema.IsActive)
                CustomCinema.SetPaused(paused);
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.Play))]
        private static class Patch_NotePanelLogic_Play
        {
            private static void Postfix(bool isResume)
            {
                if (isResume) return; // the setPitch(1) that follows starts the music again

                if (IsActiveCustomPlay && CustomAudioManager.IsBgmLoaded && !CustomAudioManager.IsBgmChannelActive)
                    CustomAudioManager.PlayBgm(false);

                if (CustomCinema.IsActive)
                    CustomCinema.Play(false);
            }
        }

        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.PauseGame))]
        private static class Patch_NotePanelLogic_PauseGame
        {
            private static void Postfix()
            {
                SetCustomPlaybackPaused(true);
                PlayState.ReleaseAllLanes(); // a key let go while paused sends no event
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.SetPause))]
        private static class Patch_SceneGamePlay_SetPause
        {
            // Pausing only: Patch_EventInstance_SetPitch starts the music again.
            private static void Postfix(bool pause)
            {
                if (pause) SetCustomPlaybackPaused(true);
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.SetBgmPause))]
        private static class Patch_SoundManager_SetBgmPause
        {
            private static void Postfix(bool __0)
            {
                if (_suppressStopPreview)
                    return;

                if (CustomAudioManager.IsBgmChannelActive)
                    CustomAudioManager.SetBgmPaused(__0);

                if (CustomCinema.IsActive)
                    CustomCinema.SetPaused(__0);
            }
        }

        /// <summary>
        /// The game's own sync runs for custom songs too: it reads the position through EventInstance.getTimelinePosition, which is
        /// patched above. Do not recompute playTime here - its type and the correction formula change with game updates.
        /// </summary>
        [HarmonyPatch(typeof(ControlIngameNotePanelLogic), nameof(ControlIngameNotePanelLogic.SetPlayTimeFromAudioSync))]
        private static class Patch_NotePanelLogic_AudioSync
        {
            private static bool Prefix()
            {
                if (!IsActiveCustomPlay || !CustomAudioManager.IsBgmChannelActive)
                    return true;

                // Once the music has ended the patched position reads 1 ms and the game would rewind the chart: let playTime run on.
                if (!CustomAudioManager.TryGetBgmPositionMs(out int posMs))
                    return false;

                if (CustomCinema.IsActive)
                    CustomCinema.SyncWithAudioTime(posMs);
                return true;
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

        private static bool _skipBgmGain;

        /// <summary>
        /// BgmVolumeDb. Every play scene reads its music volume here (official songs through GetSfx, segment resume, and
        /// CustomAudioManager.PlayBgm), while menu music, song previews and hit sounds use other volumes.
        /// </summary>
        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.GetPlayBGMVolume))]
        private static class Patch_SoundManager_GetPlayBGMVolume
        {
            private static void Postfix(ref float __result)
            {
                if (_skipBgmGain) return;

                // Ghost and multiplayer scenes load their music before anything else reloads the config. Never reload during play:
                // turning AutoPlay off halfway would also lift the record block.
                if (!PlayState.IsPlaying)
                    ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));
                float gain = ModConfigParser.DecibelsToGain(ModConfig.BgmVolumeDb);
                if (gain == 1f) return;

                float original = __result;
                __result = original * gain;
                if (ModConfig.DebugLog)
                    MelonLogger.Msg($"[BgmVolume] {original:0.###} -> {__result:0.###} ({ModConfig.BgmVolumeDb:0.##} dB)");
            }
        }

        /// <summary>The game's own play-music volume, for the song-select preview.</summary>
        internal static float GetPlayBgmVolumeWithoutGain()
        {
            _skipBgmGain = true;
            try { return SoundManager.GetPlayBGMVolume(); }
            finally { _skipBgmGain = false; }
        }

        private static bool _suppressStopPreview;

        private static void StopAllOfficialFmodPreviewsAndBgm()
        {
            _suppressStopPreview = true;
            try
            {
                SoundManager.StopPreview(true);
                SoundManager.SetBgmPause(true);

                var sm = SoundManager.singleton;
                if (sm != null)
                {
                    try { sm.bgm.stop(Il2CppFMOD.Studio.STOP_MODE.IMMEDIATE); } catch { }
                    var previews = sm.preview;
                    if (previews != null)
                    {
                        for (int i = 0; i < previews.Length; i++)
                        {
                            try { previews[i].stop(Il2CppFMOD.Studio.STOP_MODE.IMMEDIATE); } catch { }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                _suppressStopPreview = false;
            }
        }

        // Song-select preview audio hooks (prevent overlapping with official FMOD preview or menu BGM)
        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.PlayPreviewSound))]
        private static class Patch_SoundManager_PlayPreview
        {
            private static bool Prefix(string soundName)
            {
                if (!CustomTrackRegistry.TryGetSongByPreviewKey(soundName, out var song))
                {
                    CustomAudioManager.StopPreview();
                    return true;
                }

                StopAllOfficialFmodPreviewsAndBgm();
                CustomAudioManager.PlayPreview(song.PreviewAudioPath);
                return false;
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.StopPreview))]
        private static class Patch_SoundManager_StopPreview
        {
            private static void Postfix()
            {
                if (!_suppressStopPreview)
                    CustomAudioManager.StopPreview();
            }
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.SetPreviewPause))]
        private static class Patch_SoundManager_SetPreviewPause
        {
            private static void Postfix(bool pause) => CustomAudioManager.SetPreviewPaused(pause);
        }

        [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.SetPreviewVolume))]
        private static class Patch_SoundManager_SetPreviewVolume
        {
            private static void Postfix(float volume) => CustomAudioManager.SetPreviewVolume(volume);
        }

        // Save Guard: never upload records or overwrite official records on custom songs or when ModConfig.ShouldBlockRecord
        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.IsCanSendApiPlayEnd))]
        private static class Patch_SaveGuard_ApiPlayEnd
        {
            private static bool Prefix(ref bool __result)
            {
                if (!IsActiveCustomPlay && !ModConfig.ShouldBlockRecord) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.IsCanSavePlayRecord))]
        private static class Patch_SaveGuard_SavePlayRecord
        {
            private static bool Prefix(ref bool __result)
            {
                if (!IsActiveCustomPlay && !ModConfig.ShouldBlockRecord) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.SinglePlayEnd))]
        private static class Patch_SceneGamePlay_SinglePlayEnd
        {
            private static void Prefix() => CustomMarathon.OnPlayCompletedNormally();
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.Exit))]
        private static class Patch_SceneGamePlay_Exit
        {
            private static void Prefix() => CustomMarathon.OnPlayAbortedOrExited();
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.AbandonAsync))]
        private static class Patch_SceneGamePlay_AbandonAsync
        {
            private static void Prefix() => CustomMarathon.OnPlayAbortedOrExited();
        }

        [HarmonyPatch(typeof(ScenePlayResult), nameof(ScenePlayResult.OnInit))]
        private static class Patch_ScenePlayResult_OnInit
        {
            private static void Postfix(ScenePlayResult __instance) => CustomMarathon.OnResultShown(__instance);
        }

        [HarmonyPatch(typeof(ScenePlayResult), nameof(ScenePlayResult.MoveSceneToPlayList))]
        private static class Patch_ScenePlayResult_MoveSceneToPlayList
        {
            private static bool Prefix() => !CustomMarathon.TryContinue();
        }

        [HarmonyPatch(typeof(ScenePlayResult), nameof(ScenePlayResult.MoveSceneToPlayListAsync))]
        private static class Patch_ScenePlayResult_MoveSceneToPlayListAsync
        {
            private static bool Prefix(ref Il2CppSystem.Collections.IEnumerator __result)
            {
                if (!CustomMarathon.TryContinue())
                    return true;
                __result = new Il2CppSystem.Collections.Generic.List<Il2CppSystem.Object>().GetEnumerator().Cast<Il2CppSystem.Collections.IEnumerator>();
                return false;
            }
        }

        [HarmonyPatch(typeof(ControlIngameNote), nameof(ControlIngameNote.Setup))]
        private static class Patch_ControlIngameNote_Setup
        {
            private static void Postfix(ControlIngameNote __instance) => CustomNoteSkin.ApplyToNote(__instance);
        }
    }
}
