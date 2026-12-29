# 핵심 후킹 타깃 및 파이프라인

## 1. 곡 목록 주입 (`mod/Features/CustomSongListPatches.cs`, `CustomTrackRegistry.cs`)
- `User.set_Packs` (`PackID=900000`, 표시명 `"CUSTOM"`, `PackItemKey="CUSTOM_PACK"`)
- `User.set_Tracks` (`TrackID=900001..`)
- `User.set_Maps` (`MapID=9000000..`, 4K 차트만 있으면 `lane_4`만, 5K BMS 감지 시 `lane_5` 지원)
- `User.GetTrackUnlock`, `PlayListHelper.IsTrackUnlock` / `IsTrackStoryLock`

## 2. 자켓 주입 (`mod/Features/CustomJackets.cs`)
- `TrackCoverManager.IsTrackCoverLoaded` / `GetTrackCoverSprite` / `LoadTrackCover`
- `LoadAssetTrackCover.TryLoadAssetFromPool`

## 3. 차트 · 오디오 · 프리뷰 · Save Guard (`mod/Features/CustomGameplayPatches.cs`, `Managers/CustomAudioManager.cs`)
- **차트 바이너리 공급:** `WebRequest.Send` (`ApiDownloadTrackMapBinary` 로컬 `PatternMap.ToBytes()` 공급 + `WebResponse` 성공 콜백)
- **플레이 씬 생명주기:** `SceneGamePlay.Load` / `LoadPlayBGM` / `InitUI` / `SetPause` / `UnPause` / `UnLoadPlayBGM` / `OnClose`
- **배경 비주얼 스킵:** `ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync` (커스텀 시네마 영상이 있을 때 `AddNotLoadPlayVisualPartsType(PlayVisualPartsType.BACKGROUND)`로 공용 배경 파츠 로딩 스킵)
- **노트 패널 및 오디오 싱크:** `ControlIngameNotePanelLogic.Setup` / `Play` / `PauseGame` / `SetPlayTimeFromAudioSync`
- **일시정지·재개·게임 오버의 음악:** `EventInstance.setPitch` Prefix. 게임은 음악을 `setPitch(0)`으로 멈추고(`ControlIngameBase.OnPause`, `SceneGamePlay.gameOver`·`Exit`) `setPitch(1)`로 다시 튼다(`SetResumeAsync`, 3초 되감기가 끝난 뒤). 커스텀 곡은 핸들이 비어 있으므로 그 호출로 우리 음악과 영상을 멈추고 튼다. 다른 곳에서 재개시키지 말 것
- **키뷰어 입력:** `ControlIngameActionManager.ActionPress(int lane, bool isPress)`. 게임이 델리게이트(`actionIngamePress`)로 부르며 자동 플레이도 거친다
- **판정 및 오차 수집:** `ControlIngameNotePanelLogic.IngameLogic_OnNoteHit` (`JudgmentBar` 오차 등록. 누를 때의 `TimeMilliseconds`는 이미 `입력 - 노트` 차이고, 뗄 때는 0이라 `IngameLogic.AddInput`에서 적어 둔 입력 시각으로 계산) · `AllPerfect`는 `Setup` 뒤에 `ingameLogic.config`를 최고 등급 범위만 넓힌 사본으로 바꾼다(원본은 정적 공유 객체라 고치지 말 것, 4번째 등급은 게임의 미스 판정)
- **uGUI 오버레이 · 판정바 · 키뷰어 (`Overlay.cs`, `JudgmentBar.cs`, `ShapeMask.cs`, `KeyViewer.cs`, `KeyLabel.cs`, `PlayState.cs`):** 풀링 기반 ScreenSpaceOverlay 캔버스로 세로/가로·모양(사각/알약/다이아몬드)·위치(Left/Right/Center) 판정바와 4K/5K 실시간 키뷰어 렌더
- **노트 효과 (`NoteEffects.cs`, `NoteCoverMath.cs`)** — 효과가 하나라도 켜져 있을 때만 플레이 시작 때 동적으로 붙인다:
  - `Sudden` / `Hidden` / `FadeIn` / `FadeOut`: `ControlIngameNote.Show(PanelNoteInfo)` / `Hide` Postfix로 떠 있는 노트를 기억하고, `ControlIngameNotePanelLogic.Update` Postfix에서 **매 프레임** `CanvasGroup.alpha`를 정한다
    - 판정선까지 거리 = `note.rect.anchoredPosition.y + GetRectNotePanel().anchoredPosition.y`, 레인 높이(100%) = `topPos`
    - 누르는 롱노트(`PanelNoteInfo.Status == PRESS`)는 나타나는 효과를 머리로, 사라지는 효과를 꼬리(`거리 + sizeDelta.y`)로 잰다(`ComputeHeldAlpha`)
  - `NoteSway` / `NoteSpeedChaos`: 같은 Postfix에서 `anchoredPosition`·`sizeDelta`를 다시 쓴다. 속도는 판정선까지 거리에 배율을 곱하고(`ApplySpeed`·`ScaledLength`), 느린 노트가 레인 중간에서 튀어나오지 않게 `ControlIngameNoteLogic.SetOffsetTimeMillisecondsTop`으로 노트를 더 일찍 꺼낸다. 흔들림 시계는 `IngameLogic.TimeMilliseconds`라 일시정지하면 멈춘다 (지켜야 할 것은 dead-ends 5장)
- **시네마 / BGA (`mod/Features/CustomCinema.cs`):** `SceneGamePlay.ControlIngameBase.UI.RectViewportBack`에 `VideoPlayer` + `RenderTexture` + `RawImage` 부착(영상 오디오 음소거, BGM 싱크 드리프트 보정, `CinemaMode` 시 오토플레이 + HP바/텍스트 UI 숨김 + 기어 불투명도 조절)
- **커스텀 노트 스킨 (`mod/Features/CustomNoteSkin.cs`):** `ControlIngameNote.Setup` Postfix에서 `PageShortNote`/`PageShortNoteMiss`/`PageLongNote`/`PageLongNotePress`/`PageLongNoteMiss`의 `Odd`/`Even` 하위 `Image` 스프라이트를 `{GameDir}\CustomNotes\` PNG로 교체(스탬프 기반 핫리로드)
- **커스텀 곡 마라톤 (`mod/Features/CustomMarathon.cs`):** `SceneGamePlay.OnInit`/`SinglePlayEnd`/`Exit`/`AbandonAsync` 및 `ScenePlayResult.OnInit`/`MoveSceneToPlayList`/`MoveSceneToPlayListAsync` 훅으로 무작위 커스텀 곡 연속 플레이, 결과창 `Overlay` 배너, `Esc` 중단, `CustomMarathonAutoNext` 자동 전환 지원 (`SceneManager.SceneTo<SceneGamePlay>`)
- **프리뷰 오디오:** `SoundManager.PlayPreviewSound` / `StopPreview` / `SetPreviewPause` / `SetPreviewVolume`
- **사운드 설정 안내 (`SoundSettingsNotice.cs`, `SoundSettingsCheck.cs`):** `ControlIngameNotePanelLogic.Play(false)` Postfix에서 값을 읽어 몇 초 표시한다(추천값이면 3.5초, 아니면 7초). 읽기만 하고 게임 설정은 바꾸지 않는다
  - 볼륨: `SettingOptionManager`의 정적 `MasterVolume`·`SystemBGM`·`SystemSFX`·`PlayBGM`·`Charming`(플레이 효과음 볼륨), 0~1이며 설정 화면은 ×100. 버퍼는 `BufferSizeType` 0~5 = 64~2048
  - 플레이 효과음 켜기는 `Global.User.UserSettingInfo.PlaySE`, 노트 패널 가로 위치는 `VerticalPanelPositionX`(양수 = 오른쪽). 패널을 오른쪽으로 옮긴 사람에게는 안내를 왼쪽에 띄운다
  - 한글은 내장 글꼴 대신 `Malgun Gothic`으로 그린다(`Overlay.Label`의 `korean`)
- **Save Guard:** `SceneGamePlay.IsCanSendApiPlayEnd` / `IsCanSavePlayRecord`

## 4. 실측 패턴 규격 (`logs/pattern_math.asm`, `logs/IngameLogic.asm`, `logs/audio_sync.asm`)
- `Trigger.SET_BPM (32)`: `parameterA = (int)Math.Round(bpm * 1000.0)` (milli-BPM), `parameterB = beat`
- `Trigger.NOTE (0)`: 0-indexed `lane`, `parameterA = durationMs` (0=탭, >0=롱노트)
