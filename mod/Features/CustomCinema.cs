using System;
using System.IO;
using Il2CppKalpaCosmicSymphony.UI;
using KalpaCustomChartMod.Loaders;
using KalpaCustomChartMod.Managers;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace KalpaCustomChartMod.Features
{
    /// <summary>
    /// In-game Cinema / BGA video player for custom songs.
    /// Renders {songDir}\*.mp4|.webm|.mov|.m4v onto a fullscreen RawImage inside
    /// SceneGamePlay.ControlIngameBase.UI.RectViewportBack (behind the note gear and
    /// below ImageBackgroundBrightness) and synchronizes play/pause/seek with the FMOD BGM.
    /// </summary>
    public static class CustomCinema
    {
        private static GameObject _rootObj;
        private static VideoPlayer _player;
        private static RenderTexture _renderTexture;
        private static RawImage _rawImage;
        private static bool _prepared;
        private static bool _playRequested;
        private static bool _isPaused;
        private static float _lastSyncRealtime = -10f;
        private static string _activeVideoPath = "";

        public static bool IsActive => _player != null && _rootObj != null;

        public static void Prepare(SceneGamePlay scene, HwaSongEntry song)
        {
            if (IsActive && song != null && string.Equals(_activeVideoPath, song.VideoPath, StringComparison.OrdinalIgnoreCase))
            {
                EnsureLayerOrder();
                return;
            }

            Cleanup();

            if (!ModConfig.EnableCinema || song == null || !song.HasVideo)
                return;

            if (!File.Exists(song.VideoPath))
            {
                MelonLogger.Warning($"[CustomCinema] Video file not found: '{song.VideoPath}'.");
                return;
            }

            try
            {
                var ui = scene?.ControlIngameBase?.UI;
                RectTransform parent = ui?.RectViewportBack;
                if (parent == null)
                {
                    if (ModConfig.DebugLog)
                        MelonLogger.Warning("[CustomCinema] RectViewportBack is null; cannot attach cinema layer yet.");
                    return;
                }

                if (ModConfig.DebugLog)
                    DumpPlaySceneHierarchy(ui);

                float brightness = Math.Clamp(ModConfig.CinemaOpacity, 0f, 1f);
                CreateLayer(parent, brightness);
                CreatePlayer(song.VideoPath);

                _activeVideoPath = song.VideoPath;
                _prepared = false;
                _playRequested = false;
                _isPaused = false;
                _lastSyncRealtime = -10f;

                MelonLogger.Msg($"[CustomCinema] Prepared cinema BGA for '{song.Title}': '{Path.GetFileName(song.VideoPath)}' (opacity={brightness:0.##}, offset={ModConfig.CinemaOffsetMs}ms, loop={ModConfig.CinemaLoop}).");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomCinema] Failed to prepare cinema BGA: {ex}");
                Cleanup();
            }
        }

        private static void CreateLayer(RectTransform parent, float brightness)
        {
            _rootObj = new GameObject("KalpaCustomCinemaLayer");
            var rect = _rootObj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.SetAsLastSibling();

            _renderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            _renderTexture.Create();

            _rawImage = _rootObj.AddComponent<RawImage>();
            _rawImage.texture = _renderTexture;
            _rawImage.raycastTarget = false;
            _rawImage.color = new Color(brightness, brightness, brightness, 1f);

        }

        private static void CreatePlayer(string videoPath)
        {
            _player = _rootObj.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = ModConfig.CinemaLoop;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _renderTexture;
            _player.aspectRatio = VideoAspectRatio.FitInside;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.skipOnDrop = true;
            _player.source = VideoSource.Url;

            _player.url = BuildFileUri(videoPath);
            _player.Prepare();
        }

        /// <summary>
        /// Keeps the video above the game's background but below RECT.panelBack, which holds the outer frame, HP bar, score and rate.
        /// The game adds that panel after the video is prepared, so this runs again when play starts.
        /// </summary>
        public static void EnsureLayerOrder()
        {
            if (_rootObj == null)
                return;

            try
            {
                var layer = _rootObj.transform;
                var parent = layer.parent;
                var frame = parent?.Find("RECT.panelBack");
                if (frame != null)
                {
                    int target = frame.GetSiblingIndex();
                    if (layer.GetSiblingIndex() == target - 1)
                        return;
                    layer.SetAsLastSibling();
                    layer.SetSiblingIndex(frame.GetSiblingIndex());
                }
                else if (parent != null && layer.GetSiblingIndex() != parent.childCount - 1)
                {
                    layer.SetAsLastSibling();
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomCinema] Could not order the video layer: {ex.Message}");
            }
        }

        public static void DumpPlaySceneHierarchy(ControlIngameBaseUI ui)
        {
            try
            {
                if (ui == null) return;
                var canvas = ui.GetComponentInParent<Canvas>();
                string canvasInfo = canvas != null
                    ? $"Canvas='{canvas.name}' mode={canvas.renderMode} order={canvas.sortingOrder} layer={canvas.sortingLayerName}"
                    : "Canvas=null";
                MelonLogger.Msg($"[SceneInspect] {canvasInfo}");

                var root = ui.transform;
                for (int i = 0; i < root.childCount; i++)
                {
                    var child = root.GetChild(i);
                    MelonLogger.Msg($"[SceneInspect]   UI[{i}] '{child.name}' active={child.gameObject.activeSelf} children={child.childCount}");
                }

                if (ui.RectViewportBack != null)
                {
                    for (int i = 0; i < ui.RectViewportBack.childCount; i++)
                    {
                        var child = ui.RectViewportBack.GetChild(i);
                        MelonLogger.Msg($"[SceneInspect]     RectViewportBack[{i}] '{child.name}' active={child.gameObject.activeSelf}");
                    }
                }

                if (ui.ImageBackgroundBrightness != null)
                {
                    var rt = ui.ImageBackgroundBrightness.rectTransform;
                    MelonLogger.Msg($"[SceneInspect]   ImageBackgroundBrightness parent='{rt.parent?.name}' sibling={rt.GetSiblingIndex()} active={ui.ImageBackgroundBrightness.gameObject.activeSelf}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SceneInspect] Dump failed: {ex.Message}");
            }
        }

        public static void Play(bool isResume)
        {
            if (!IsActive) return;

            try
            {
                EnsureLayerOrder();
                _playRequested = true;
                _isPaused = false;

                if (!isResume)
                {
                    double startSec = ModConfig.CinemaOffsetMs / 1000.0;
                    if (startSec >= 0.0)
                    {
                        if (startSec > 0.01)
                            _player.time = startSec;
                        _player.Play();
                    }
                    else
                    {
                        _player.time = 0.0;
                        _player.Pause();
                    }
                }
                else
                {
                    _player.Play();
                }

                if (ModConfig.DebugLog)
                    MelonLogger.Msg($"[CustomCinema] Play(isResume={isResume}), isPrepared={_player.isPrepared}.");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomCinema] Play failed: {ex.Message}");
            }
        }

        public static void SetPaused(bool paused)
        {
            if (!IsActive) return;

            try
            {
                _isPaused = paused;
                if (paused)
                {
                    if (_player.isPlaying)
                        _player.Pause();
                }
                else if (_playRequested)
                {
                    _player.Play();
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomCinema] SetPaused({paused}) failed: {ex.Message}");
            }
        }

        public static void SyncWithAudioTime(int audioTimeMs)
        {
            if (!IsActive || !_playRequested || _isPaused)
                return;

            try
            {
                if (!_player.isPrepared)
                    return;

                if (!_prepared)
                {
                    _prepared = true;
                    _lastSyncRealtime = -10f;
                    if (ModConfig.DebugLog)
                        MelonLogger.Msg($"[CustomCinema] Video prepared ({_player.width}x{_player.height}, {_player.length:F2}s): '{Path.GetFileName(_activeVideoPath)}'.");
                }

                double targetSec = (audioTimeMs + ModConfig.CinemaOffsetMs) / 1000.0;
                if (targetSec < 0.0)
                {
                    if (_player.isPlaying)
                        _player.Pause();
                    return;
                }

                double length = _player.length;
                if (length > 0.1)
                {
                    if (ModConfig.CinemaLoop)
                        targetSec %= length;
                    else if (targetSec >= length - 0.05)
                        return;
                }

                if (!_player.isPlaying)
                    _player.Play();

                float now = Time.realtimeSinceStartup;
                if (now - _lastSyncRealtime >= 1.0f && Math.Abs(_player.time - targetSec) > 0.25)
                {
                    _player.time = targetSec;
                    _lastSyncRealtime = now;
                    if (ModConfig.DebugLog)
                        MelonLogger.Msg($"[CustomCinema] Drift resync -> {targetSec:F2}s (audio={audioTimeMs}ms).");
                }
            }
            catch (Exception ex)
            {
                if (ModConfig.DebugLog)
                    MelonLogger.Warning($"[CustomCinema] Sync failed: {ex.Message}");
            }
        }

        public static void Cleanup()
        {
            _prepared = false;
            _playRequested = false;
            _isPaused = false;
            _lastSyncRealtime = -10f;
            _activeVideoPath = "";

            if (_player != null)
            {
                try { _player.Stop(); } catch { }
                try { _player.targetTexture = null; } catch { }
                _player = null;
            }

            if (_rawImage != null)
            {
                try { _rawImage.texture = null; } catch { }
                _rawImage = null;
            }

            if (_renderTexture != null)
            {
                try { _renderTexture.Release(); } catch { }
                try { UnityEngine.Object.Destroy(_renderTexture); } catch { }
                _renderTexture = null;
            }

            if (_rootObj != null)
            {
                try { _rootObj.SetActive(false); } catch { }
                try { UnityEngine.Object.Destroy(_rootObj); } catch { }
                _rootObj = null;
            }
        }

        private static string BuildFileUri(string path)
        {
            string full = Path.GetFullPath(path);
            return new Uri(full).AbsoluteUri;
        }
    }
}
