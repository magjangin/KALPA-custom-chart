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
        private const string GearBackPanel = "RECT.panelBack";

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
                float brightness = Math.Clamp(ModConfig.CinemaOpacity, 0f, 1f);
                _rawImage.color = new Color(brightness, brightness, brightness, 1f);

                _player = _rootObj.AddComponent<VideoPlayer>();
                _player.playOnAwake = false;
                _player.isLooping = ModConfig.CinemaLoop;
                _player.renderMode = VideoRenderMode.RenderTexture;
                _player.targetTexture = _renderTexture;
                _player.aspectRatio = VideoAspectRatio.FitInside;
                _player.audioOutputMode = VideoAudioOutputMode.None;
                _player.skipOnDrop = true;
                _player.source = VideoSource.Url;

                string uri = BuildFileUri(song.VideoPath);
                _player.url = uri;
                _player.Prepare();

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
                layer.SetAsLastSibling();
                var frame = layer.parent?.Find(GearBackPanel);
                if (frame != null)
                    layer.SetSiblingIndex(frame.GetSiblingIndex());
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

        /// <summary>
        /// Fades whole layers of the play screen; SceneGamePlay.ChangePanelOpacity leaves the gear visible. Call it after the note panel
        /// is set up: in InitUI the gear, its back panel and the video do not exist yet. Also undoes an earlier CinemaMode once the setting is off.
        /// </summary>
        public static void ApplyCinemaModeUi(SceneGamePlay scene)
        {
            var ui = scene?.ControlIngameBase?.UI;
            if (ui == null)
                return;

            try
            {
                bool on = ModConfig.CinemaMode;
                float gear = on ? Math.Clamp(ModConfig.CinemaGearOpacity, 0f, 1f) : 1f;

                SetLayerAlpha(ui.RectViewPort, gear);       // gear, lanes, notes, hit effects
                SetLayerAlpha(ui.RectViewportFront, gear);
                SetLayerAlpha(ui.RectViewportBack?.Find(GearBackPanel), gear); // outer frame, HP bar, score
                SetLayerAlpha(ui.RectGradeCombo, gear);     // combo and judgment text
                SetLayerAlpha(ui.RectProgress, on ? 0f : 1f);
                SetLayerAlpha(ui.RectViewMainCenter, on && IsActive ? 0f : 1f); // the ornament that covers the middle of the video

                if (!on)
                    return;

                if (gear > 0f)
                {
                    scene.HideHpBar();
                    scene.HideTextUI();
                }
                MelonLogger.Msg($"[CustomCinema] CinemaMode UI applied (gearOpacity={gear:0.##}).");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CustomCinema] CinemaMode UI apply failed: {ex.Message}");
            }
        }

        private static void SetLayerAlpha(Transform layer, float alpha)
        {
            if (layer == null)
                return;

            var group = layer.GetComponent<CanvasGroup>();
            if (group == null)
            {
                if (alpha >= 1f)
                    return;
                group = layer.gameObject.AddComponent<CanvasGroup>();
            }
            group.alpha = alpha;
        }

        public static void Cleanup()
        {
            _prepared = false;
            _playRequested = false;
            _isPaused = false;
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
