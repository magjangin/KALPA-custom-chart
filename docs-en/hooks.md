[한국어](../docs/hooks.md) · [English](../docs-en/hooks.md) · [日本語](../docs-ja/hooks.md) · [简体中文](../docs-zh-CN/hooks.md)

> This is a translation of the Korean document.

# KALPA: Cosmic Symphony Hooking Pipeline & Architecture (`v1.3.1`)

- **Target Engine / Backend:** Unity `6000.3.29f1` / IL2CPP (`global-metadata.dat` v39)
- **Mod Loader:** MelonLoader 0.7.3 (`net6.0` runtime + `Il2CppInterop`)

## 1. Song List, Jacket & Preview Injection

| Module | Hook Target | Role |
| :--- | :--- | :--- |
| `CustomSongListPatches` | `User.set_Packs` / `set_Tracks` / `set_Maps` | Injects `CUSTOM` pack (`PackItemKey="CUSTOM_PACK"`), custom tracks (`TrackID < 0`), and 4K/5K maps (`Track.SegmentMilliseconds` must be initialized to an empty list) |
| `CustomSongListPatches` | `User.GetTrackUnlock`, `User.GetItemUnlocked`, `PlayListHelper.IsTrackUnlock`, `IsTrackStoryLock` | Unlocks custom tracks |
| `CustomSongListPatches` | `PlayListHelper.GetDefaultFilterList`, `GetCategoryTitle`, `ControlHorizonTabCategoryItemBase.SetCategoryText`, `ControlPlayListScrollView.GetPlayListTrackList` | Appends the `CUSTOM` tab (`CUSTOM_PACK`) to the end of the list and maintains filtering consistency |
| `CustomJackets` | `TrackCoverManager.IsTrackCoverLoaded` / `GetTrackCoverSprite` / `LoadTrackCover`, `LoadAssetTrackCover.TryLoadAssetFromPool` | Caches and supplies local PNG/JPG jackets as `Sprite` |
| `CustomGameplayPatches` | `SoundManager.PlayPreviewSound` / `StopPreview` / `SetPreviewPause` / `SetPreviewVolume` | Plays song-select preview audio via FMOD Core System stream and prevents overlapping with official preview/lobby BGM |

## 2. In-Game Chart, FMOD BGM & Save Guard Pipeline

| Module | Hook Target | Role |
| :--- | :--- | :--- |
| `CustomGameplayPatches` | `WebRequest.Send` (`ApiDownloadTrackMapBinary`) | Responds to custom map requests with local `PatternMap.ToBytes()` + a successful `WebResponse` |
| `CustomGameplayPatches` | `SceneGamePlay.OnInit` / `Load` / `LoadPlayBGM` / `InitUI` / `SetPause` / `UnPause` / `UnLoadPlayBGM` / `OnClose` | Initializes custom song context, preloads FMOD `CREATESAMPLE` BGM, handles pause/resume/cleanup |
| `SoundSettingsNotice` | `ControlIngameNotePanelLogic.Play` | Reads the sound settings from `SettingOptionManager` when a play starts, compares them with the recommended values and writes the result to the log only (read-only) |
| `CustomGameplayPatches` | `SoundManager.LoadBank` / `UnloadBank` / `GetSfx` | Skips FMOD Bank loading for custom audio keys (`CUSTOM_...`) and returns an empty `EventInstance` |
| `CustomGameplayPatches` | `EventInstance.getTimelinePosition`, `EventDescription.getLength`, `EventInstance.getPlaybackState` | **3 FMOD Studio virtualizations:** passes the `pos > 0` wait loop in `SceneGamePlay.Load`, supplies `audioLengthInt`, and syncs `PLAYING`/`STOPPED` playback state in `OnEnterFrame` |
| `CustomGameplayPatches` | `ControlIngameNotePanelLogic.Setup` / `Play` / `PauseGame` / `PressAction` / `SetPlayTimeFromAudioSync` | Injects `PatternMap` via round-trip constructor (`new PatternMap(bytes, laneType, GamePatternMode.NORMAL)`), applies `AutoPlay`/`CinemaMode`, and syncs timeline |
| `CustomGameplayPatches` | `IngameLogic.Hit` | Applies `AllPerfect` highest-multiplier grade override and registers real-time FAST/SLOW offsets on `JudgmentBar` |
| `CustomGameplayPatches` | `SceneGamePlay.IsCanSendApiPlayEnd` / `IsCanSavePlayRecord` | Save Guard — blocks record saving and server uploads when playing custom tracks or using assist modes |

## 3. Cinema (BGA), Overlay, Note Effects & Performance Optimization

| Module | Structure / Hook Target | Core Design |
| :--- | :--- | :--- |
| `CustomCinema` | `ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync` + `ControlIngameBase.UI.RectViewportBack` | Skips shared `PlayVisualPartsType.BACKGROUND` loading when a custom video exists, and attaches a fullscreen `VideoPlayer` + `RenderTexture` + `RawImage` to `RectViewportBack` (video audio muted, 250ms drift correction) |
| `Overlay` / `JudgmentBar` / `KeyViewer` | `Core.OnUpdate` + uGUI `ScreenSpaceOverlay` pooled canvas | Works regardless of IMGUI stripping; keeps `HideAll()` IL2CPP calls at zero outside gameplay via `_anyVisible` flag |
| `NoteEffects` | `ControlIngameNote.Show`/`Hide` + `ControlIngameNotePanelLogic.Update` (**dynamic patch**) | Attached when play starts only if at least one effect is enabled (0% trampoline overhead when OFF). Sway, speed chaos and lane cover all use the real distance to the judgment line (note position + panel position) every frame. Speed chaos scales that distance and the long-note length and shows notes earlier; Hidden / Fade Out on a held long note follow its tail |
| `CustomNoteSkin` | `ControlIngameNote.Setup` | Scans `{GameDir}\CustomNotes\` PNGs and replaces the `Image` sprites under the 5 `ControlIngameNotePage`s (`Odd`/`Even`) |
| `CustomMarathon` | `SceneGamePlay.OnInit`/`SinglePlayEnd`/`Exit`/`AbandonAsync`, `ScenePlayResult.OnInit`/`MoveSceneToPlayList`/`MoveSceneToPlayListAsync` | Random back-to-back custom songs, result-screen `Overlay` banner, `Esc` to stop, `CustomMarathonAutoNext` auto-advance |
| `CustomAudioManager` | FMOD Core System (`MODE.CREATESAMPLE` + `Time.frameCount` frame cache) | Pre-decodes to RAM to eliminate disk I/O and stream lock contention during play; at most 1 FMOD P/Invoke per frame |
