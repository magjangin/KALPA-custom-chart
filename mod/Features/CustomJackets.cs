using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Il2CppGameBase;
using Il2CppInterop.Runtime.InteropTypes;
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

        public static void ClearCache()
        {
            foreach (var sp in Cache.Values)
            {
                if (sp == null) continue;
                var tex = sp.texture;
                UnityEngine.Object.Destroy(sp);
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            Cache.Clear();
        }

        private static Sprite LoadFromFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            Texture2D tex = null;
            try
            {
                byte[] bytes;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length == 0)
                        return null;
                    using var ms = new MemoryStream((int)Math.Min(fs.Length, int.MaxValue));
                    fs.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!UnityEngine.Il2CppImageConversionManager.LoadImage(tex, bytes, false))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }

                var sp = CreateSpriteFromTexture(tex, tex.width, tex.height);
                tex = null; // CreateSpriteFromTexture가 실패 시 텍스처를 직접 정리한다
                return sp;
            }
            catch (Exception ex)
            {
                if (tex != null) UnityEngine.Object.Destroy(tex);
                MelonLogger.Warning($"[CustomJackets] Failed to load '{path}': {ex.Message}");
                return null;
            }
        }

        private static Sprite CreatePlaceholderSprite()
        {
            Texture2D tex = null;
            try
            {
                tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var col = new Color(0.14f, 0.22f, 0.36f, 1f);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                        tex.SetPixel(x, y, col);
                tex.Apply();
                var sp = CreateSpriteFromTexture(tex, 4, 4);
                tex = null;
                return sp;
            }
            catch (Exception ex)
            {
                if (tex != null) UnityEngine.Object.Destroy(tex);
                MelonLogger.Warning($"[CustomJackets] Failed to create placeholder sprite: {ex.Message}");
                return null;
            }
        }

        private static Sprite CreateSpriteFromTexture(Texture2D tex, float width, float height)
        {
            tex.hideFlags = HideFlags.HideAndDontSave;
            var sp = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            if (sp == null)
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }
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

        /// <summary>
        /// The compiler numbers this coroutine class (_LoadTrackThumbnailAsync_d__NN) and the number moves when the game updates
        /// (53 on build 27370358, 51 on 27654747), so it is looked up by name prefix instead of being referenced at compile time.
        /// </summary>
        [HarmonyPatch]
        private static class Patch_PlayListItem_LoadTrackThumbnailAsync_MoveNext
        {
            private const string TypePrefix = "_LoadTrackThumbnailAsync_d__";

            private static MethodInfo _moveNext;
            private static PropertyInfo _owner;

            private static bool Prepare()
            {
                if (_moveNext != null) return true;

                foreach (var type in typeof(ControlPlayListItem).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!type.Name.StartsWith(TypePrefix, StringComparison.Ordinal)) continue;

                    var moveNext = type.GetMethod("MoveNext", Type.EmptyTypes);
                    var owner = type.GetProperty("__4__this");
                    if (moveNext == null || owner?.PropertyType != typeof(ControlPlayListItem)) continue;

                    _owner = owner;
                    _moveNext = moveNext;
                    return true;
                }

                MelonLogger.Warning($"[CustomJackets] ControlPlayListItem.{TypePrefix}* not found: custom jackets may be missing in the song list.");
                return false;
            }

            private static MethodBase TargetMethod() => _moveNext;

            private static bool Prefix(Il2CppObjectBase __instance, ref bool __result)
            {
                var item = __instance == null ? null : _owner.GetValue(__instance) as ControlPlayListItem;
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
