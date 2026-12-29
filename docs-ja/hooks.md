[한국어](../docs/hooks.md) · [English](../docs-en/hooks.md) · [日本語](../docs-ja/hooks.md) · [简体中文](../docs-zh-CN/hooks.md)

> このドキュメントは韓国語版の翻訳です。

# KALPA: Cosmic Symphony フックパイプライン & アーキテクチャ (`v1.3.1`)

- **対象エンジン / バックエンド:** Unity `6000.3.29f1` / IL2CPP (`global-metadata.dat` v39)
- **Mod ローダー:** MelonLoader 0.7.3 (`net6.0` ランタイム + `Il2CppInterop`)

## 1. 曲一覧 · ジャケット · プレビュー注入

| モジュール | フックターゲット | 役割 |
| :--- | :--- | :--- |
| `CustomSongListPatches` | `User.set_Packs` / `set_Tracks` / `set_Maps` | `CUSTOM` パック (`PackItemKey="CUSTOM_PACK"`)、カスタムトラック (`TrackID < 0`)、4K/5K マップ注入（`Track.SegmentMilliseconds` の空リスト初期化が必須） |
| `CustomSongListPatches` | `User.GetTrackUnlock`, `User.GetItemUnlocked`, `PlayListHelper.IsTrackUnlock`, `IsTrackStoryLock` | カスタム曲のロック解除処理 |
| `CustomSongListPatches` | `PlayListHelper.GetDefaultFilterList`, `GetCategoryTitle`, `ControlHorizonTabCategoryItemBase.SetCategoryText`, `ControlPlayListScrollView.GetPlayListTrackList` | 一覧末尾に `CUSTOM` タブ (`CUSTOM_PACK`) を追加し、フィルタリング整合性を維持 |
| `CustomJackets` | `TrackCoverManager.IsTrackCoverLoaded` / `GetTrackCoverSprite` / `LoadTrackCover`, `LoadAssetTrackCover.TryLoadAssetFromPool` | ローカル PNG/JPG ジャケットを `Sprite` としてキャッシュし供給 |
| `CustomGameplayPatches` | `SoundManager.PlayPreviewSound` / `StopPreview` / `SetPreviewPause` / `SetPreviewVolume` | 選曲プレビュー音源を FMOD Core System ストリームで再生し、公式プレビュー/ロビー BGM の重複を遮断 |

## 2. インゲーム譜面 · FMOD BGM · Save Guard パイプライン

| モジュール | フックターゲット | 役割 |
| :--- | :--- | :--- |
| `CustomGameplayPatches` | `WebRequest.Send` (`ApiDownloadTrackMapBinary`) | カスタムマップ要求に対しローカルの `PatternMap.ToBytes()` + 成功 `WebResponse` で応答 |
| `CustomGameplayPatches` | `SceneGamePlay.OnInit` / `Load` / `LoadPlayBGM` / `InitUI` / `SetPause` / `UnPause` / `UnLoadPlayBGM` / `OnClose` | カスタム曲コンテキスト初期化、FMOD `CREATESAMPLE` BGM 先行ロード、一時停止/再開/後片付け |
| `SoundSettingsNotice` | `ControlIngameNotePanelLogic.Play` | プレイ開始時に `SettingOptionManager` のサウンド設定を読み、おすすめ値と比べてログにだけ残す（読み取りのみ） |
| `CustomGameplayPatches` | `SoundManager.LoadBank` / `UnloadBank` / `GetSfx` | カスタムオーディオキー (`CUSTOM_...`) の FMOD Bank ロードをスキップし空の `EventInstance` を返却 |
| `CustomGameplayPatches` | `EventInstance.getTimelinePosition`, `EventDescription.getLength`, `EventInstance.getPlaybackState` | **FMOD Studio 仮想化 3 種:** `SceneGamePlay.Load` の `pos > 0` 待機ループ通過、`audioLengthInt` 供給、`OnEnterFrame` の再生中 (`PLAYING`)/終了 (`STOPPED`) 状態同期 |
| `CustomGameplayPatches` | `ControlIngameNotePanelLogic.Setup` / `Play` / `PauseGame` / `PressAction` / `SetPlayTimeFromAudioSync` | `PatternMap` ラウンドトリップコンストラクタ（`new PatternMap(bytes, laneType, GamePatternMode.NORMAL)`）注入、`AutoPlay`/`CinemaMode` 適用、タイムライン同期 |
| `CustomGameplayPatches` | `IngameLogic.Hit` | `AllPerfect` 最高倍率グレード上書きおよびリアルタイム `JudgmentBar` FAST/SLOW 誤差登録 |
| `CustomGameplayPatches` | `SceneGamePlay.IsCanSendApiPlayEnd` / `IsCanSavePlayRecord` | Save Guard — カスタム曲または補助モード使用時に記録保存・サーバーアップロードを遮断 |

## 3. シネマ (BGA) · オーバーレイ · ノーツ効果 & 性能最適化

| モジュール | 構造 / フックターゲット | 設計の要旨 |
| :--- | :--- | :--- |
| `CustomCinema` | `ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync` + `ControlIngameBase.UI.RectViewportBack` | カスタム動画がある場合は共用 `PlayVisualPartsType.BACKGROUND` の読み込みをスキップし、`RectViewportBack` にフルスクリーン `VideoPlayer` + `RenderTexture` + `RawImage` を配置（動画音声ミュート、250ms ドリフト補正） |
| `Overlay` / `JudgmentBar` / `KeyViewer` | `Core.OnUpdate` + uGUI `ScreenSpaceOverlay` プールキャンバス | IMGUI ストリッピングに非依存で動作; 非プレイ時は `_anyVisible` フラグにより `HideAll()` の IL2CPP 呼び出しを 0 回に維持 |
| `NoteEffects` | `ControlIngameNote.Show`/`Hide` + `ControlIngameNotePanelLogic.Update` (**動的パッチ**) | 効果が 1 つでも有効なときだけプレイ開始時に適用（OFF 時はトランポリンオーバーヘッド 0%）。揺れ・速度カオス・レーンカバーはすべて毎フレーム、ノーツ位置 + パネル位置 = 判定線までの実距離で計算する。速度カオスは距離とロングノーツの長さに倍率を掛けてノーツを早めに出し、押下中のロングノーツのヒドゥン・フェードアウトは末尾で測る |
| `CustomNoteSkin` | `ControlIngameNote.Setup` | `{GameDir}\CustomNotes\` の PNG を読み込み、5 つの `ControlIngameNotePage`（`Odd`/`Even`）配下の `Image` スプライトを差し替え |
| `CustomMarathon` | `SceneGamePlay.OnInit`/`SinglePlayEnd`/`Exit`/`AbandonAsync`, `ScenePlayResult.OnInit`/`MoveSceneToPlayList`/`MoveSceneToPlayListAsync` | カスタム曲のランダム連続プレイ、リザルト画面の `Overlay` バナー、`Esc` で中断、`CustomMarathonAutoNext` 自動切り替え |
| `CustomAudioManager` | FMOD Core System (`MODE.CREATESAMPLE` + `Time.frameCount` フレームキャッシュ) | RAM 事前デコードによりプレイ中のディスク I/O・ストリームロック競合を排除、フレームあたり FMOD P/Invoke 最大 1 回 |
