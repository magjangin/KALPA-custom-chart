using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Il2CppGameBase;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using MelonLoader;
using UnityEngine;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// Loads and caches PNG/JPG jackets from {GameDir}\hwa\ as Unity Sprites and intercepts
    /// TrackCoverManager & LoadAssetTrackCover for custom keys ("CUSTOM_COVER_*").
    /// </summary>
    public static class CustomJackets
    {
        private static readonly Dictionary<string, Sprite> Cache = new(StringComparer.OrdinalIgnoreCase);

        public static Sprite GetOrLoadSprite(string coverKey)
        {
            if (string.IsNullOrEmpty(coverKey) || !HwaSongEntry.IsCustomKey(coverKey))
                return null;

            if (Cache.TryGetValue(coverKey, out var cached) && cached != null)
                return cached;

            if (!CustomTrackRegistry.TryGetSongByCoverKey(coverKey, out var song))
                return null;

            Sprite sprite = LoadFromFile(song.JacketPath) ?? CreatePlaceholderSprite();
            if (sprite != null)
                Cache[coverKey] = sprite;
            return sprite;
        }

        private static Sprite LoadFromFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            try
            {
                byte[] bytes;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var ms = new MemoryStream())
                {
                    fs.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!UnityEngine.Il2CppImageConversionManager.LoadImage(tex, bytes, false))
                    return null;

                tex.hideFlags = HideFlags.HideAndDontSave;
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                sp.hideFlags = HideFlags.HideAndDontSave;
                return sp;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomJackets] Failed to load '{path}': {ex.Message}");
                return null;
            }
        }

        private static Sprite CreatePlaceholderSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var col = new Color(0.14f, 0.22f, 0.36f, 1f);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, col);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            var sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        [HarmonyPatch(typeof(TrackCoverManager), nameof(TrackCoverManager.IsTrackCoverLoaded))]
        private static class Patch_IsTrackCoverLoaded
        {
            private static bool Prefix(string filename, ref bool __result)
            {
                if (!HwaSongEntry.IsCustomKey(filename)) return true;
                __result = GetOrLoadSprite(filename) != null;
                return false;
            }
        }

        [HarmonyPatch(typeof(TrackCoverManager), nameof(TrackCoverManager.GetTrackCoverSprite))]
        private static class Patch_GetTrackCoverSprite
        {
            private static bool Prefix(string filename, ref Sprite sprite, ref bool __result)
            {
                if (!HwaSongEntry.IsCustomKey(filename)) return true;
                sprite = GetOrLoadSprite(filename);
                __result = sprite != null;
                return false;
            }
        }

        [HarmonyPatch(typeof(TrackCoverManager), nameof(TrackCoverManager.LoadTrackCover))]
        private static class Patch_LoadTrackCover
        {
            private static bool Prefix(TrackCoverManager __instance, string filename, ref Il2CppSystem.Collections.IEnumerator __result)
            {
                if (!HwaSongEntry.IsCustomKey(filename)) return true;
                var sp = GetOrLoadSprite(filename);
                if (sp != null)
                {
                    TrackCoverManager.AddTrackCover(filename, sp);
                    TrackCoverManager.AddSkipClearKey(filename);
                }
                __result = new Il2CppSystem.Collections.ArrayList().GetEnumerator();
                return false;
            }
        }

        private static void ApplyRowThumbnail(ControlPlayListItem item)
        {
            var track = item?.CurrentPlayListTrackPC?.Track;
            if (track == null || !HwaSongEntry.IsCustomTrackId(track.TrackID))
                return;

            var sp = GetOrLoadSprite(track.CoverFileName);
            if (sp != null && item.ImageTrackThumbnail != null)
            {
                item.ImageTrackThumbnail.sprite = sp;
                item.ImageTrackThumbnail.color = Color.white;
            }
        }

        [HarmonyPatch(typeof(ControlPlayListItem), nameof(ControlPlayListItem.Setup))]
        private static class Patch_PlayListItem_Setup
        {
            private static void Postfix(ControlPlayListItem __instance) => ApplyRowThumbnail(__instance);
        }

        [HarmonyPatch(typeof(ControlPlayListItem), nameof(ControlPlayListItem.RefreshUI))]
        private static class Patch_PlayListItem_RefreshUI
        {
            private static void Postfix(ControlPlayListItem __instance) => ApplyRowThumbnail(__instance);
        }

        [HarmonyPatch(typeof(ControlPlayListItem._LoadTrackThumbnailAsync_d__53), nameof(ControlPlayListItem._LoadTrackThumbnailAsync_d__53.MoveNext))]
        private static class Patch_PlayListItem_LoadTrackThumbnailAsync_MoveNext
        {
            private static bool Prefix(ControlPlayListItem._LoadTrackThumbnailAsync_d__53 __instance, ref bool __result)
            {
                var item = __instance?.__4__this;
                var track = item?.CurrentPlayListTrackPC?.Track;
                if (track == null || !HwaSongEntry.IsCustomTrackId(track.TrackID))
                    return true;

                ApplyRowThumbnail(item);
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(LoadAssetTrackCover), nameof(LoadAssetTrackCover.TryLoadAssetFromPool))]
        private static class Patch_LoadAssetTrackCover
        {
            private static bool Prefix(LoadAssetTrackCover __instance, ref Sprite result, ref bool __result)
            {
                if (__instance == null || !HwaSongEntry.IsCustomKey(__instance.Key))
                    return true;

                result = GetOrLoadSprite(__instance.Key);
                __result = result != null;
                return false;
            }
        }
    }
}
