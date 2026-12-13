using System;
using HarmonyLib;
using Il2CppKalpaCosmicSymphony;
using Il2CppKalpaCosmicSymphony.Helper;
using Il2CppKalpaCosmicSymphony.Models;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using MelonLoader;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Injects custom Pack, Track, and Map entries from {GameDir}\hwa\ into Global.User
    /// right before ScenePlayList initializes (avoiding ICF-folded auto-property setter hooks).
    /// </summary>
    public static class CustomSongListPatches
    {
        /// <summary>
        /// Tab category key. ControlPlayListScrollView.SetFilterTrack looks the category up with
        /// Pack.PackItemKey == CategoryPath and resets CategoryPath to "ALL" when no pack matches,
        /// so the key MUST equal the injected pack's PackItemKey (the tab title still shows "CUSTOM").
        /// </summary>
        public const string CustomCategoryKey = HwaSongEntry.CustomPrefix + "PACK";

        public static void EnsureInjected()
        {
            if (CustomTrackRegistry.Songs.Count == 0)
                return;

            User user = null;
            try { user = Global.User; } catch { }
            if (user == null)
                return;

            try
            {
                if (user.Packs != null)
                {
                    var packs = new Il2CppSystem.Collections.Generic.List<Pack>(user.Packs);
                    bool hasPack = false;
                    for (int i = 0; i < packs.Count; i++)
                    {
                        if (packs[i] != null && packs[i].PackID == HwaSongEntry.CustomPackId)
                        {
                            hasPack = true;
                            break;
                        }
                    }

                    if (!hasPack)
                    {
                        packs.Add(CustomTrackRegistry.CreateCustomPack());
                        user.Packs = packs.Cast<Il2CppSystem.Collections.Generic.IEnumerable<Pack>>();
                        MelonLogger.Msg("[CustomSongList] Injected 'CUSTOM' pack into Global.User.Packs.");
                    }
                }

                if (user.Tracks != null)
                {
                    var existing = new Il2CppSystem.Collections.Generic.List<Track>(user.Tracks);
                    bool alreadyInjected = false;
                    for (int i = 0; i < existing.Count; i++)
                    {
                        if (existing[i] != null && HwaSongEntry.IsCustomTrackId(existing[i].TrackID))
                        {
                            alreadyInjected = true;
                            break;
                        }
                    }

                    if (!alreadyInjected)
                    {
                        var customTracks = CustomTrackRegistry.CreateCustomTracks();
                        for (int i = 0; i < customTracks.Count; i++)
                            existing.Add(customTracks[i]);

                        user.Tracks = existing.Cast<Il2CppSystem.Collections.Generic.IEnumerable<Track>>();
                        MelonLogger.Msg($"[CustomSongList] Injected {customTracks.Count} custom track(s) into Global.User.Tracks.");
                    }
                }

                if (user.Maps != null)
                {
                    var existingMaps = new Il2CppSystem.Collections.Generic.List<Map>(user.Maps);
                    bool alreadyMaps = false;
                    for (int i = 0; i < existingMaps.Count; i++)
                    {
                        if (existingMaps[i] != null && HwaSongEntry.IsCustomMapId(existingMaps[i].MapID))
                        {
                            alreadyMaps = true;
                            break;
                        }
                    }

                    if (!alreadyMaps)
                    {
                        var customMaps = CustomTrackRegistry.CreateCustomMaps(existingMaps);
                        for (int i = 0; i < customMaps.Count; i++)
                            existingMaps.Add(customMaps[i]);

                        user.Maps = existingMaps.Cast<Il2CppSystem.Collections.Generic.IEnumerable<Map>>();
                        MelonLogger.Msg($"[CustomSongList] Injected {customMaps.Count} custom map(s) into Global.User.Maps.");
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomSongList] EnsureInjected failed: {ex}");
            }
        }

        [HarmonyPatch(typeof(SceneLobby), nameof(SceneLobby.OnInit))]
        private static class Patch_SceneLobby_OnInit
        {
            private static void Postfix() => EnsureInjected();
        }

        [HarmonyPatch(typeof(ScenePlayList), nameof(ScenePlayList.OnInit))]
        private static class Patch_ScenePlayList_OnInit
        {
            private static void Prefix() => EnsureInjected();
        }

        [HarmonyPatch(typeof(User), nameof(User.GetTrackUnlock))]
        private static class Patch_User_GetTrackUnlock
        {
            private static bool Prefix(long trackID, ref bool __result)
            {
                if (!HwaSongEntry.IsCustomTrackId(trackID)) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(User), nameof(User.GetItemUnlocked), new[] { typeof(string) })]
        private static class Patch_User_GetItemUnlocked_Key
        {
            private static bool Prefix(string itemKey, ref bool __result)
            {
                if (!HwaSongEntry.IsCustomKey(itemKey)) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(User), nameof(User.GetItemUnlocked), new[] { typeof(long) })]
        private static class Patch_User_GetItemUnlocked_Id
        {
            private static bool Prefix(long itemID, ref bool __result)
            {
                if (itemID >= 0) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(PlayListHelper), nameof(PlayListHelper.IsTrackUnlock))]
        private static class Patch_PlayListHelper_IsTrackUnlock
        {
            private static bool Prefix(Track track, ref bool __result)
            {
                if (track == null || !HwaSongEntry.IsCustomTrackId(track.TrackID)) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(PlayListHelper), nameof(PlayListHelper.GetDefaultFilterList))]
        private static class Patch_PlayListHelper_GetDefaultFilterList
        {
            private static void Postfix(Il2CppSystem.Collections.Generic.List<string> __result)
            {
                if (__result == null || CustomTrackRegistry.Songs.Count == 0)
                    return;

                var existingKeys = new System.Text.StringBuilder();
                for (int i = 0; i < __result.Count; i++)
                {
                    if (i > 0) existingKeys.Append(", ");
                    existingKeys.Append(__result[i]);
                    if (__result[i] == CustomCategoryKey)
                        return;
                }

                // Append CUSTOM at the END. ControlHorizonTabCategory.InitCategoryItemAsync falls back to
                // index 0 when the saved category key is not in the list (and SetCategoryListToPlayList removes
                // some keys after this postfix), so inserting at the front made CUSTOM the highlighted tab while
                // the scroll view kept filtering by 'ALL'. Appending never shifts any original index.
                __result.Add(CustomCategoryKey);
                MelonLogger.Msg($"[CustomSongList] Added 'CUSTOM' tab at end (keys=[{existingKeys}], total={__result.Count}).");
            }
        }

        [HarmonyPatch(typeof(PlayListHelper), nameof(PlayListHelper.GetCategoryTitle))]
        private static class Patch_PlayListHelper_GetCategoryTitle
        {
            private static bool Prefix(string categoryKey, ref string __result)
            {
                if (categoryKey != CustomCategoryKey) return true;
                __result = "CUSTOM";
                return false;
            }
        }

        [HarmonyPatch(typeof(ControlHorizonTabCategoryItemBase), nameof(ControlHorizonTabCategoryItemBase.SetCategoryText))]
        private static class Patch_TabItem_SetCategoryText
        {
            private static void Postfix(ControlHorizonTabCategoryItemBase __instance, string categoryKey)
            {
                if (categoryKey == CustomCategoryKey && __instance != null && __instance.TMPUITitle != null)
                {
                    __instance.TMPUITitle.text = "CUSTOM";
                }
            }
        }

        [HarmonyPatch(typeof(ControlPlayListScrollView), nameof(ControlPlayListScrollView.GetPlayListTrackList))]
        private static class Patch_ScrollView_GetPlayListTrackList
        {
            private static void Postfix(Il2CppSystem.Collections.Generic.List<Track> __result)
            {
                if (__result == null || CustomTrackRegistry.Songs.Count == 0)
                    return;

                EnsureInjected();

                var presentIds = new System.Collections.Generic.HashSet<long>();
                for (int i = 0; i < __result.Count; i++)
                {
                    if (__result[i] != null)
                        presentIds.Add(__result[i].TrackID);
                }

                int added = 0;
                var user = Global.User;
                if (user != null && user.Tracks != null)
                {
                    var allTracks = new Il2CppSystem.Collections.Generic.List<Track>(user.Tracks);
                    for (int i = 0; i < allTracks.Count; i++)
                    {
                        var t = allTracks[i];
                        if (t != null && HwaSongEntry.IsCustomTrackId(t.TrackID) && !presentIds.Contains(t.TrackID))
                        {
                            __result.Add(t);
                            presentIds.Add(t.TrackID);
                            added++;
                        }
                    }
                }

                MelonLogger.Msg($"[CustomSongList] GetPlayListTrackList: total={__result.Count}, ensuredCustomAdded={added}.");
            }
        }

        private static string _lastSelectedCategory = "";

        [HarmonyPatch(typeof(ControlPlayListScrollView), nameof(ControlPlayListScrollView.SetScrollCategory))]
        private static class Patch_ScrollView_SetScrollCategory
        {
            private static void Prefix(string categoryKey)
            {
                _lastSelectedCategory = categoryKey ?? "";
            }
        }

        [HarmonyPatch(typeof(ControlPlayListScrollView), nameof(ControlPlayListScrollView.RefreshScrollByCategroy))]
        private static class Patch_ScrollView_RefreshScrollByCategory
        {
            private static void Prefix(string categoryKey)
            {
                _lastSelectedCategory = categoryKey ?? "";
            }
        }

        [HarmonyPatch(typeof(ControlPlayListScrollView), nameof(ControlPlayListScrollView.SetCategoryAndTrackID))]
        private static class Patch_ScrollView_SetCategoryAndTrackID
        {
            private static void Prefix(string categoryKey)
            {
                _lastSelectedCategory = categoryKey ?? "";
            }
        }

        [HarmonyPatch(typeof(ControlHorizonTabCategory), nameof(ControlHorizonTabCategory.SetSelectCategoryItem))]
        private static class Patch_TabCategory_SetSelectCategoryItem
        {
            private static void Postfix(ControlHorizonTabCategory __instance, ControlHorizonTabCategoryItemBase controlHorizonTabCategoryItem, bool isActionInvoke)
            {
                if (!KalpaCustomChartMod.Managers.ModConfig.DebugLog) return;
                string key = null;
                try { key = controlHorizonTabCategoryItem?.CategoryKey; } catch { }
                string cur = null;
                try { cur = __instance?.CurrentKey; } catch { }
                MelonLogger.Msg($"[CustomSongList] Tab selected: item='{key}', currentKey='{cur}', invoke={isActionInvoke}.");
            }
        }

        [HarmonyPatch(typeof(ControlPlayListScrollView), nameof(ControlPlayListScrollView.SetFilterTrack))]
        private static class Patch_ScrollView_SetFilterTrack
        {
            private static void Postfix(ControlPlayListScrollView __instance)
            {
                if (__instance == null || CustomTrackRegistry.Songs.Count == 0)
                    return;

                var source = __instance.GetPlayListTrackByLaneCount();
                int customInSource = 0;
                if (source != null)
                {
                    for (int i = 0; i < source.Count; i++)
                    {
                        var it = source[i];
                        if (it != null && it.Track != null && HwaSongEntry.IsCustomTrackId(it.Track.TrackID))
                            customInSource++;
                    }
                }

                bool isCustomTab = __instance.CategoryPath == CustomCategoryKey;
                if (isCustomTab && source != null && __instance.categoryPlayListItemInfoList != null)
                {
                    __instance.CategoryPath = CustomCategoryKey;
                    __instance.categoryPlayListItemInfoList.Clear();
                    for (int i = 0; i < source.Count; i++)
                    {
                        var item = source[i];
                        if (item != null && item.Track != null && HwaSongEntry.IsCustomTrackId(item.Track.TrackID))
                            __instance.categoryPlayListItemInfoList.Add(item);
                    }
                }

                int catCount = __instance.categoryPlayListItemInfoList != null ? __instance.categoryPlayListItemInfoList.Count : -1;
                MelonLogger.Msg($"[CustomSongList] SetFilterTrack: cat='{__instance.CategoryPath}' (last='{_lastSelectedCategory}'), lane={__instance.currentLaneType}, source={source?.Count ?? -1} (custom={customInSource}), filtered={catCount}.");
            }
        }

        [HarmonyPatch(typeof(PlayListTrack), nameof(PlayListTrack.Refresh))]
        private static class Patch_PlayListTrack_Refresh
        {
            private static void Postfix(PlayListTrack __instance)
            {
                var track = __instance?.Track;
                if (track == null || !CustomTrackRegistry.TryGetSongByTrackId(track.TrackID, out var song))
                    return;

                if (__instance.Difficultys != null)
                {
                    __instance.Difficultys.Clear();
                    for (int m = 0; m < 3; m++)
                    {
                        var slot = song.Charts[Math.Min(m, song.Charts.Count - 1)];
                        __instance.Difficultys.Add(slot.Difficulty);
                    }
                }

                FillEmptyRecords(__instance.Records, track.TrackID);
                FillEmptyRecords(__instance.LunaticRecords, track.TrackID);
                __instance.PlayListLockType = PlayListLockType.UNLOCK;
            }

            private static void FillEmptyRecords(Il2CppSystem.Collections.Generic.List<UserBestRecord> list, long trackId)
            {
                if (list == null) return;
                list.Clear();
                for (byte m = 0; m < 3; m++)
                {
                    var rec = new UserBestRecord(Il2CppInterop.Runtime.IL2CPP.il2cpp_object_new(
                        Il2CppInterop.Runtime.Il2CppClassPointerStore<UserBestRecord>.NativeClassPtr));
                    rec._TrackID_k__BackingField = trackId;
                    rec._PackID_k__BackingField = HwaSongEntry.CustomPackId;
                    rec._Mode_k__BackingField = m;
                    rec._RecordFileName_k__BackingField = "";
                    list.Add(rec);
                }
            }
        }

        [HarmonyPatch(typeof(PlayListHelper), nameof(PlayListHelper.IsTrackStoryLock))]
        private static class Patch_PlayListHelper_IsTrackStoryLock
        {
            private static bool Prefix(Track track, ref bool __result)
            {
                if (track == null || !HwaSongEntry.IsCustomTrackId(track.TrackID)) return true;
                __result = false;
                return false;
            }
        }
    }
}
