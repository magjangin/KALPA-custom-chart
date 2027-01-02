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
    public static partial class CustomGameplayPatches
    {
        private static void ReloadConfig() => ModConfig.ReloadIfChanged(msg => MelonLogger.Msg(msg));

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
                    ReloadConfig();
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
                LoadBgm(scene, song);

                if (song.HasVideo && ModConfig.EnableCinema && !CustomCinema.IsActive)
                    CustomCinema.Prepare(scene, song);
            }
        }

        private static void LoadBgm(SceneGamePlay scene, HwaSongEntry song)
        {
            if (CustomAudioManager.IsBgmLoaded || !CustomAudioManager.LoadBgm(song.AudioPath)) return;
            if (scene != null && CustomAudioManager.BgmLengthMs > 0)
            {
                scene.audioLengthInt = (int)CustomAudioManager.BgmLengthMs;
                scene.audioLength = CustomAudioManager.BgmLengthMs / 1000f;
            }
            MelonLogger.Msg($"[CustomGameplay] Loaded custom BGM for '{song.Title}' ({CustomAudioManager.BgmLengthMs} ms).");
        }

        [HarmonyPatch(typeof(SceneGamePlay), nameof(SceneGamePlay.OnInit))]
        private static class Patch_SceneGamePlay_OnInit
        {
            private static void Postfix(SceneGamePlay __instance)
            {
                ReloadConfig();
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
                ReloadConfig();
                EnsureCustomContextFromScene(__instance, track);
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

                LoadBgm(__instance, song);
                if (!CustomAudioManager.IsBgmLoaded)
                    MelonLogger.Warning($"[CustomGameplay] No audio file for '{song.Title}' (AudioPath='{song.AudioPath}').");

                ReloadConfig();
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
                ReloadConfig();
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
                ReloadConfig();

                if (CustomTrackRegistry.ActiveCustomMapId == 0 || CustomTrackRegistry.ActiveCustomTrackId == 0)
                {
                    var scene = UnityEngine.Object.FindObjectOfType<SceneGamePlay>();
                    if (scene != null)
                        EnsureCustomContextFromScene(scene);
                }

                autoMode = DecideAutoMode(__instance, autoMode);
                if (CustomTrackRegistry.TryGetMapById(CustomTrackRegistry.ActiveCustomMapId, out var song, out var slot))
                {
                    patternMap = PatternMapBuilder.Build(slot.Data, laneType, ModConfig.AudioOffsetMs);
                    MelonLogger.Msg($"[CustomGameplay] Injected '{song.Title}' ({slot.Format}, {slot.Data.Notes.Count} notes, {laneType}, auto={autoMode}, cinema={song.HasVideo && ModConfig.EnableCinema}).");
                }
            }

            private static bool DecideAutoMode(ControlIngameNotePanelLogic panel, bool original)
            {
                if (IsInSceneGamePlay(panel)) return original || ModConfig.AutoPlay;

                string versus = VersusSceneName();
                if (ModConfig.AutoPlay)
                    MelonLogger.Msg($"[AutoPlay] {versus ?? "연습·튜토리얼"}에서는 오토 플레이가 자동으로 꺼집니다. 일반 플레이에서는 다시 켜집니다.");
                return versus == null && original; // these scenes upload the result, so nothing may play for the user here
            }

            private static void Postfix(ControlIngameNotePanelLogic __instance, string laneType)
            {
                PlayState.BeginPlay(__instance, laneType); // reads the original judgment ranges, so it has to run first
                if (ModConfig.AllPerfect && IsInSceneGamePlay(__instance))
                    ApplyAllPerfect(__instance.ingameLogic);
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
