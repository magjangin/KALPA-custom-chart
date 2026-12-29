using System;
using System.IO;
using Il2CppFMOD;
using Il2CppFMODUnity;
using Il2CppKalpaCosmicSymphony;
using KalpaCustomChartMod.Features;
using MelonLoader;

namespace KalpaCustomChartMod.Managers
{
    /// <summary>
    /// FMOD Core System direct audio playback for custom song BGM (with ACCURATETIME) and song-select preview BGM.
    /// Supports .ogg, .mp3, .wav, .flac directly from {GameDir}\hwa\.
    /// </summary>
    public static class CustomAudioManager
    {
        private static Sound _bgmSound;
        private static Channel _bgmChannel;
        private static bool _hasBgmSound;
        private static bool _hasBgmChannel;
        private static bool _isBgmPaused;
        private static uint _bgmLengthMs;

        private static Sound _previewSound;
        private static Channel _previewChannel;
        private static bool _hasPreviewSound;
        private static bool _hasPreviewChannel;

        private static int _cachedFrame = -1;
        private static int _cachedPosMs;
        private static bool _cachedPlaying;

        public static bool IsBgmLoaded => _hasBgmSound;
        public static bool IsBgmChannelActive => _hasBgmChannel;
        public static bool IsBgmPaused => _isBgmPaused;
        public static uint BgmLengthMs => _bgmLengthMs;
        public static bool IsPreviewPlaying => _hasPreviewChannel;

        private static void RefreshFrameAudioCache()
        {
            int frame = UnityEngine.Time.frameCount;
            if (frame == _cachedFrame)
                return;

            _cachedFrame = frame;
            _cachedPlaying = false;
            if (!_hasBgmChannel)
                return;

            try
            {
                if (_bgmChannel.isPlaying(out bool playing) == RESULT.OK && playing)
                {
                    _cachedPlaying = true;
                    if (_bgmChannel.getPosition(out uint rawMs, TIMEUNIT.MS) == RESULT.OK)
                        _cachedPosMs = (int)rawMs;
                }
            }
            catch
            {
                _cachedPlaying = false;
            }
        }

        public static bool IsBgmPlaying()
        {
            if (!_hasBgmChannel) return false;
            RefreshFrameAudioCache();
            return _cachedPlaying;
        }

        public static bool LoadBgm(string audioPath)
        {
            UnloadBgm();
            if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
                return false;

            try
            {
                var core = RuntimeManager.CoreSystem;
                // Prefer CREATESAMPLE (decoded in RAM -> zero disk I/O & zero stream-buffer lock stutter during gameplay).
                // Fall back to CREATESTREAM | ACCURATETIME if memory decode fails for very large files.
                RESULT r = core.createSound(audioPath, MODE.CREATESAMPLE, out Sound snd);
                if (r != RESULT.OK)
                    r = core.createSound(audioPath, MODE.CREATESTREAM | MODE.ACCURATETIME, out snd);
                if (r != RESULT.OK)
                {
                    MelonLogger.Warning($"[CustomAudio] createSound(BGM) failed ({r}): {audioPath}");
                    return false;
                }

                snd.getLength(out uint len, TIMEUNIT.MS);
                _bgmSound = snd;
                _hasBgmSound = true;
                _bgmLengthMs = len;
                if (ModConfig.DebugLog)
                    MelonLogger.Msg($"[CustomAudio] Loaded BGM '{Path.GetFileName(audioPath)}' ({len} ms)");
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomAudio] LoadBgm exception: {ex}");
                return false;
            }
        }

        public static void PlayBgm(bool isResume)
        {
            if (!_hasBgmSound) return;

            try
            {
                if (isResume && _hasBgmChannel)
                {
                    _isBgmPaused = false;
                    _bgmChannel.setPaused(false);
                    return;
                }

                if (_hasBgmChannel)
                {
                    _bgmChannel.stop();
                    _hasBgmChannel = false;
                }

                var core = RuntimeManager.CoreSystem;
                RESULT r = core.playSound(_bgmSound, default(ChannelGroup), false, out Channel ch);
                if (r != RESULT.OK)
                {
                    MelonLogger.Warning($"[CustomAudio] playSound(BGM) failed ({r})");
                    return;
                }

                float vol = 1.0f;
                try { vol = SoundManager.GetPlayBGMVolume(); } catch { } // BgmVolumeDb is already in it (Patch_SoundManager_GetPlayBGMVolume)
                ch.setVolume(Math.Clamp(vol, 0f, ModConfigParser.DecibelsToGain(ModConfigParser.MaxDecibels)));
                _bgmChannel = ch;
                _hasBgmChannel = true;
                _isBgmPaused = false;
                _cachedFrame = -1;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[CustomAudio] PlayBgm exception: {ex}");
            }
        }

        public static void SetBgmPaused(bool paused)
        {
            _isBgmPaused = paused;
            if (!_hasBgmChannel) return;
            try { _bgmChannel.setPaused(paused); } catch { }
        }

        public static bool TryGetBgmPositionMs(out int posMs)
        {
            posMs = 0;
            if (!_hasBgmChannel) return false;
            RefreshFrameAudioCache();
            if (!_cachedPlaying) return false;
            posMs = _cachedPosMs;
            return true;
        }

        public static void UnloadBgm()
        {
            _cachedFrame = -1;
            _cachedPlaying = false;
            _cachedPosMs = 0;
            try { if (_hasBgmChannel) _bgmChannel.stop(); } catch { }
            _hasBgmChannel = false;
            _isBgmPaused = false;
            try { if (_hasBgmSound) _bgmSound.release(); } catch { }
            _hasBgmSound = false;
            _bgmLengthMs = 0;
        }

        public static void PlayPreview(string audioPath)
        {
            StopPreview();
            if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
                return;

            try
            {
                var core = RuntimeManager.CoreSystem;
                RESULT r = core.createSound(audioPath, MODE.CREATESTREAM | MODE.LOOP_NORMAL, out Sound snd);
                if (r != RESULT.OK) return;

                RESULT pr = core.playSound(snd, default(ChannelGroup), false, out Channel ch);
                if (pr != RESULT.OK)
                {
                    snd.release();
                    return;
                }

                float vol = 0.7f;
                try { vol = CustomGameplayPatches.GetPlayBgmVolumeWithoutGain(); } catch { }
                ch.setVolume(Math.Clamp(vol, 0f, 1f));

                _previewSound = snd;
                _hasPreviewSound = true;
                _previewChannel = ch;
                _hasPreviewChannel = true;
            }
            catch (Exception ex)
            {
                if (ModConfig.DebugLog)
                    MelonLogger.Warning($"[CustomAudio] PlayPreview error: {ex.Message}");
            }
        }

        public static void SetPreviewPaused(bool paused)
        {
            if (!_hasPreviewChannel) return;
            try { _previewChannel.setPaused(paused); } catch { }
        }

        public static void SetPreviewVolume(float volume)
        {
            if (!_hasPreviewChannel) return;
            try { _previewChannel.setVolume(Math.Clamp(volume, 0f, 1f)); } catch { }
        }

        public static void StopPreview()
        {
            try { if (_hasPreviewChannel) _previewChannel.stop(); } catch { }
            _hasPreviewChannel = false;
            try { if (_hasPreviewSound) _previewSound.release(); } catch { }
            _hasPreviewSound = false;
        }
    }
}
