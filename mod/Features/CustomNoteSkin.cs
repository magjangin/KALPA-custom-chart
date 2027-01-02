using System;
using System.Collections.Generic;
using System.IO;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// [커스텀 노트 스킨]: {GameDir}\CustomNotes\ 폴더의 PNG로 ControlIngameNote의 스프라이트를 교체합니다.
    /// 지원 파일명:
    ///   - Note.png / Short.png / Head.png (기본 노트 머리)
    ///   - Odd.png / Even.png (홀/짝 레인 전용, Sixtar Gate 호환 Blue.png / Red.png / Gate.png 폴백 지원)
    ///   - Hold.png / Body.png / Long.png (롱노트 몸통)
    ///   - Tail.png (롱노트 꼬리)
    /// </summary>
    public static class CustomNoteSkin
    {
        private static readonly Dictionary<string, Sprite> Sprites = new(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<IntPtr> SkinnedNotes = new();
        private static readonly string[] TailKeywords = { "tail", "end", "cap" };
        private static readonly string[] BodyKeywords = { "body", "hold", "line", "bar", "middle", "mid" };
        private static long _lastFolderStamp = -1;
        private static bool _loggedHierarchy;

        public static string FolderPath { get; private set; } = "";
        public static bool HasAnySprite => Sprites.Count > 0;

        public static void Initialize(string gameDir)
        {
            FolderPath = Path.Combine(gameDir, "CustomNotes");
            try
            {
                Directory.CreateDirectory(FolderPath);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomNoteSkin] Failed to create CustomNotes folder: {ex.Message}");
            }
        }

        public static void PrepareForPlay()
        {
            SkinnedNotes.Clear();
            _loggedHierarchy = false;

            if (!ModConfig.CustomNotes)
                return;

            long stamp = ComputeFolderStamp();
            if (stamp != _lastFolderStamp)
            {
                ReloadSprites();
                _lastFolderStamp = stamp;
            }
        }

        public static void ApplyToNote(ControlIngameNote note)
        {
            if (!ModConfig.CustomNotes || note == null || Sprites.Count == 0)
                return;

            IntPtr ptr = note.Pointer;
            if (ptr != IntPtr.Zero && !SkinnedNotes.Add(ptr))
                return;

            try
            {
                Sprite oddHead = ResolveHeadSprite(isOdd: true);
                Sprite evenHead = ResolveHeadSprite(isOdd: false);
                Sprite body = ResolveBodySprite();
                Sprite tail = ResolveTailSprite();
                if (oddHead == null && evenHead == null && body == null && tail == null)
                    return;

                ApplyToPage(note.PageShortNote, isLong: false, oddHead, evenHead, body, tail);
                ApplyToPage(note.PageShortNoteMiss, isLong: false, oddHead, evenHead, body, tail);
                ApplyToPage(note.PageLongNote, isLong: true, oddHead, evenHead, body, tail);
                ApplyToPage(note.PageLongNotePress, isLong: true, oddHead, evenHead, body, tail);
                ApplyToPage(note.PageLongNoteMiss, isLong: true, oddHead, evenHead, body, tail);
            }
            catch (Exception ex)
            {
                if (ModConfig.DebugLog)
                    MelonLogger.Warning($"[CustomNoteSkin] ApplyToNote failed: {ex.Message}");
            }
        }

        private static void ApplyToPage(ControlIngameNotePage page, bool isLong, Sprite oddHead, Sprite evenHead, Sprite body, Sprite tail)
        {
            if (page == null) return;
            ApplyToSide(page.Odd, isOdd: true, isLong: isLong, head: oddHead, body: body ?? oddHead, tail: tail ?? oddHead);
            ApplyToSide(page.Even, isOdd: false, isLong: isLong, head: evenHead, body: body ?? evenHead, tail: tail ?? evenHead);
        }

        private static void ApplyToSide(GameObject sideRoot, bool isOdd, bool isLong, Sprite head, Sprite body, Sprite tail)
        {
            if (sideRoot == null) return;

            var images = sideRoot.GetComponentsInChildren<Image>(true);
            if (images == null || images.Length == 0) return;

            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null) continue;

                string name = img.gameObject.name ?? "";
                if (ModConfig.DebugLog && !_loggedHierarchy)
                    MelonLogger.Msg($"[CustomNoteSkin] Hierarchy sample: side={(isOdd ? "Odd" : "Even")}, long={isLong}, obj='{name}', sprite='{img.sprite?.name ?? "null"}'");

                Sprite target = head;
                if (isLong && ContainsAny(name, TailKeywords)) target = tail;
                else if (isLong && ContainsAny(name, BodyKeywords)) target = body;

                if (target != null)
                    img.sprite = target;
            }

            if (ModConfig.DebugLog && !_loggedHierarchy && isLong)
                _loggedHierarchy = true;
        }

        private static Sprite ResolveHeadSprite(bool isOdd)
        {
            if (isOdd)
            {
                return GetSprite("Odd")
                    ?? GetSprite("Red")
                    ?? GetSprite("Note")
                    ?? GetSprite("Short")
                    ?? GetSprite("Head")
                    ?? GetSprite("Blue");
            }

            return GetSprite("Even")
                ?? GetSprite("Blue")
                ?? GetSprite("Note")
                ?? GetSprite("Short")
                ?? GetSprite("Head")
                ?? GetSprite("Red");
        }

        private static Sprite ResolveBodySprite()
            => GetSprite("Hold") ?? GetSprite("Body") ?? GetSprite("Long");

        private static Sprite ResolveTailSprite()
            => GetSprite("Tail");

        private static Sprite GetSprite(string key)
            => Sprites.TryGetValue(key, out var s) && s != null ? s : null;

        private static bool ContainsAny(string source, string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (source.IndexOf(needles[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static void ReloadSprites()
        {
            ClearSprites();
            if (string.IsNullOrEmpty(FolderPath) || !Directory.Exists(FolderPath))
                return;

            try
            {
                string[] files = Directory.GetFiles(FolderPath, "*.png", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    string name = Path.GetFileName(file);
                    if (name.StartsWith("._", StringComparison.Ordinal)) continue;

                    Sprite sprite = LoadSprite(file);
                    if (sprite == null) continue;

                    string key = Path.GetFileNameWithoutExtension(file);
                    Sprites[key] = sprite;
                }

                if (Sprites.Count > 0)
                    MelonLogger.Msg($"[CustomNoteSkin] Loaded {Sprites.Count} custom note sprite(s) from '{FolderPath}'.");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomNoteSkin] ReloadSprites failed: {ex.Message}");
            }
        }

        private static Sprite LoadSprite(string file)
        {
            Texture2D tex = null;
            try
            {
                byte[] bytes;
                using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length == 0)
                        return null;
                    using var ms = new MemoryStream((int)Math.Min(fs.Length, int.MaxValue));
                    fs.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, bytes, false))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }

                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var sprite = Sprite.Create(
                    tex,
                    new UnityEngine.Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0u,
                    SpriteMeshType.FullRect);
                if (sprite == null)
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return sprite;
            }
            catch (Exception ex)
            {
                if (tex != null) UnityEngine.Object.Destroy(tex);
                MelonLogger.Warning($"[CustomNoteSkin] Failed to load '{file}': {ex.Message}");
                return null;
            }
        }

        private static void ClearSprites()
        {
            foreach (var s in Sprites.Values)
            {
                if (s == null) continue;
                var tex = s.texture;
                UnityEngine.Object.Destroy(s);
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            Sprites.Clear();
        }

        private static long ComputeFolderStamp()
        {
            if (string.IsNullOrEmpty(FolderPath) || !Directory.Exists(FolderPath))
                return 0;

            try
            {
                var files = new DirectoryInfo(FolderPath).GetFiles("*.png", SearchOption.TopDirectoryOnly);
                Array.Sort(files, (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
                long hash = 17;
                for (int i = 0; i < files.Length; i++)
                {
                    var f = files[i];
                    if (f.Name.StartsWith("._", StringComparison.Ordinal)) continue;
                    hash = hash * 31 + f.Name.GetHashCode(StringComparison.OrdinalIgnoreCase);
                    hash = hash * 31 + f.Length;
                    hash = hash * 31 + f.LastWriteTimeUtc.Ticks;
                }
                return hash;
            }
            catch
            {
                return 0;
            }
        }
    }
}
