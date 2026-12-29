[한국어](../docs/hooks.md) · [English](../docs-en/hooks.md) · [日本語](../docs-ja/hooks.md) · [简体中文](../docs-zh-CN/hooks.md)

> 本文档为韩语原版的翻译。

# KALPA: Cosmic Symphony 挂钩管线与架构 (`v1.3.1`)

- **目标引擎 / 后端：** Unity `6000.3.29f1` / IL2CPP（`global-metadata.dat` v39）
- **模组加载器：** MelonLoader 0.7.3（`net6.0` 运行时 + `Il2CppInterop`）

## 1. 曲目列表 · 封面 · 试听注入

| 模块 | 挂钩目标 | 职责 |
| :--- | :--- | :--- |
| `CustomSongListPatches` | `User.set_Packs` / `set_Tracks` / `set_Maps` | 注入 `CUSTOM` 曲包（`PackItemKey="CUSTOM_PACK"`）、自定义曲目（`TrackID < 0`）、4K/5K 谱面（必须将 `Track.SegmentMilliseconds` 初始化为空列表） |
| `CustomSongListPatches` | `User.GetTrackUnlock`, `User.GetItemUnlocked`, `PlayListHelper.IsTrackUnlock`, `IsTrackStoryLock` | 处理自定义曲目解锁 |
| `CustomSongListPatches` | `PlayListHelper.GetDefaultFilterList`, `GetCategoryTitle`, `ControlHorizonTabCategoryItemBase.SetCategoryText`, `ControlPlayListScrollView.GetPlayListTrackList` | 在列表末尾追加 `CUSTOM` 标签页（`CUSTOM_PACK`）并保持筛选一致性 |
| `CustomJackets` | `TrackCoverManager.IsTrackCoverLoaded` / `GetTrackCoverSprite` / `LoadTrackCover`, `LoadAssetTrackCover.TryLoadAssetFromPool` | 将本地 PNG/JPG 封面缓存为 `Sprite` 并提供 |
| `CustomGameplayPatches` | `SoundManager.GetPlayBGMVolume` | 将 `BgmVolumeDb` 增益应用于游玩中的音乐音量（官方与自定义曲目通用，不含打击音、菜单音乐和试听） |
| `CustomGameplayPatches` | `SoundManager.PlayPreviewSound` / `StopPreview` / `SetPreviewPause` / `SetPreviewVolume` | 通过 FMOD Core System 流播放选曲试听音频，并拦截官方试听/大厅 BGM 重叠 |

## 2. 局内谱面 · FMOD BGM · Save Guard 管线

| 模块 | 挂钩目标 | 职责 |
| :--- | :--- | :--- |
| `CustomGameplayPatches` | `WebRequest.Send` (`ApiDownloadTrackMapBinary`) | 使用本地 `PatternMap.ToBytes()` + 成功 `WebResponse` 响应自定义谱面下载请求 |
| `CustomGameplayPatches` | `SceneGamePlay.OnInit` / `Load` / `LoadPlayBGM` / `InitUI` / `SetPause` / `UnPause` / `UnLoadPlayBGM` / `OnClose` | 初始化自定义曲目上下文、预加载 FMOD `CREATESAMPLE` BGM、处理暂停/恢复/清理 |
| `CustomGameplayPatches` | `SoundManager.LoadBank` / `UnloadBank` / `GetSfx` | 跳过自定义音频键（`CUSTOM_...`）的 FMOD Bank 加载并返回空 `EventInstance` |
| `CustomGameplayPatches` | `EventInstance.getTimelinePosition`, `EventDescription.getLength`, `EventInstance.getPlaybackState` | **FMOD Studio 虚拟化 3 项：** 通过 `SceneGamePlay.Load` 中的 `pos > 0` 等待循环、提供 `audioLengthInt`、同步 `OnEnterFrame` 的播放中（`PLAYING`）/结束（`STOPPED`）状态 |
| `CustomGameplayPatches` | `ControlIngameNotePanelLogic.Setup` / `Play` / `PauseGame` / `PressAction` / `SetPlayTimeFromAudioSync` | 注入 `PatternMap` 往返构造函数（`new PatternMap(bytes, laneType, GamePatternMode.NORMAL)`）、应用 `AutoPlay`/`CinemaMode`、同步时间线 |
| `CustomGameplayPatches` | `IngameLogic.Hit` | 覆盖为 `AllPerfect` 最高倍率评级，并向 `JudgmentBar` 注册实时 FAST/SLOW 偏差 |
| `CustomGameplayPatches` | `SceneGamePlay.IsCanSendApiPlayEnd` / `IsCanSavePlayRecord` | Save Guard — 游玩自定义曲目或启用辅助模式时拦截记录保存与服务器上传 |

## 3. Cinema (BGA) · 悬浮层 · 音符特效与性能优化

| 模块 | 结构 / 挂钩目标 | 核心设计 |
| :--- | :--- | :--- |
| `CustomCinema` | `ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync` + `ControlIngameBase.UI.RectViewportBack` | 存在自定义视频时跳过公共 `PlayVisualPartsType.BACKGROUND` 加载，并在 `RectViewportBack` 挂载全屏 `VideoPlayer` + `RenderTexture` + `RawImage`（视频音频静音，250ms 漂移校正） |
| `Overlay` / `JudgmentBar` / `KeyViewer` | `Core.OnUpdate` + uGUI `ScreenSpaceOverlay` 对象池画布 | 不受 IMGUI 裁剪影响；非游玩期间通过 `_anyVisible` 标志保持 `HideAll()` 的 IL2CPP 调用次数为 0 |
| `NoteEffects` | `ControlIngameNote.Show`/`Hide` + `ControlIngameNotePanelLogic.Update`（**动态补丁**） | 仅在至少启用一种效果时于开始游玩时挂载（关闭时跳板开销 0%）。摇摆、速度混乱、轨道遮挡都按每帧音符位置 + 面板位置 = 到判定线的实际距离计算。速度混乱对距离和长条长度乘以倍率并提前显示音符；按住中的长条的 Hidden、Fade Out 以尾部为准 |
| `CustomNoteSkin` | `ControlIngameNote.Setup` | 扫描 `{GameDir}\CustomNotes\` 的 PNG，替换 5 个 `ControlIngameNotePage`（`Odd`/`Even`）下的 `Image` 精灵 |
| `CustomMarathon` | `SceneGamePlay.OnInit`/`SinglePlayEnd`/`Exit`/`AbandonAsync`, `ScenePlayResult.OnInit`/`MoveSceneToPlayList`/`MoveSceneToPlayListAsync` | 自制曲目随机连续游玩、结算画面 `Overlay` 横幅、`Esc` 中止、`CustomMarathonAutoNext` 自动切换 |
| `CustomAudioManager` | FMOD Core System（`MODE.CREATESAMPLE` + `Time.frameCount` 帧缓存） | 预解码至内存以消除游玩期间的磁盘 I/O 与流锁竞争，每帧最多 1 次 FMOD P/Invoke |
