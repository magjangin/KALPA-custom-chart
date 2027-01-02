[한국어](../docs/hooks.md) · [English](../docs-en/hooks.md) · [日本語](../docs-ja/hooks.md) · [简体中文](../docs-zh-CN/hooks.md)

# KALPA: Cosmic Symphony 후킹 파이프라인 & 아키텍처 (`v1.3.1`)

- **대상 엔진 / 백엔드:** Unity `6000.3.29f1` / IL2CPP (`global-metadata.dat` v39)
- **모드 로더:** MelonLoader 0.7.3 (`net6.0` 런타임 + `Il2CppInterop`)

## 1. 곡 목록 · 자켓 · 프리뷰 주입

| 모듈 | 후킹 타깃 | 역할 |
| :--- | :--- | :--- |
| `CustomSongListPatches` | `User.set_Packs` / `set_Tracks` / `set_Maps` | `CUSTOM` 팩(`PackItemKey="CUSTOM_PACK"`), 커스텀 트랙(`TrackID < 0`), 4K/5K 맵 주입 (`Track.SegmentMilliseconds` 빈 리스트 초기화 필수) |
| `CustomSongListPatches` | `User.GetTrackUnlock`, `User.GetItemUnlocked`, `PlayListHelper.IsTrackUnlock`, `IsTrackStoryLock` | 커스텀 곡 잠금 해제 처리 |
| `CustomSongListPatches` | `PlayListHelper.GetDefaultFilterList`, `GetCategoryTitle`, `ControlHorizonTabCategoryItemBase.SetCategoryText`, `ControlPlayListScrollView.GetPlayListTrackList` | 목록 맨 뒤에 `CUSTOM` 탭(`CUSTOM_PACK`) 추가 및 필터링 정합성 유지 |
| `CustomJackets` | `TrackCoverManager.IsTrackCoverLoaded` / `GetTrackCoverSprite` / `LoadTrackCover`, `LoadAssetTrackCover.TryLoadAssetFromPool` | 로컬 PNG/JPG 자켓을 `Sprite`로 캐싱해 공급 |
| `CustomGameplayPatches.Preview` | `SoundManager.PlayPreviewSound` / `StopPreview` / `SetPreviewPause` / `SetPreviewVolume` | 곡 선택 프리뷰 음원을 FMOD Core System 스트림으로 재생하고 공식 프리뷰/로비 BGM 겹침 차단 |

## 2. 인게임 채보 · FMOD BGM · Save Guard 파이프라인

| 모듈 | 후킹 타깃 | 역할 |
| :--- | :--- | :--- |
| `CustomGameplayPatches` | `WebRequest.Send` (`ApiDownloadTrackMapBinary`) | 커스텀 맵 요청을 로컬 `PatternMap.ToBytes()` + 성공 `WebResponse`로 응답 |
| `CustomGameplayPatches` | `SceneGamePlay.OnInit` / `Load` / `LoadPlayBGM` / `InitUI` / `SetPause` / `UnPause` / `UnLoadPlayBGM` / `OnClose` | 커스텀 곡 컨텍스트 초기화, FMOD `CREATESAMPLE` BGM 선행 로드, 일시정지/재개/정리 |
| `SoundSettingsNotice` | `ControlIngameNotePanelLogic.Play` | 플레이 시작 때 `SettingOptionManager`의 사운드 설정을 읽어 추천값과 비교해 로그에만 남김 (읽기만 함) |
| `CustomGameplayPatches` | `SoundManager.LoadBank` / `UnloadBank` / `GetSfx` | 커스텀 오디오 키(`CUSTOM_...`)의 FMOD Bank 로드 스킵 및 빈 `EventInstance` 반환 |
| `CustomGameplayPatches.Audio` | `EventInstance.getTimelinePosition`, `EventDescription.getLength`, `EventInstance.getPlaybackState` | **FMOD Studio 가상화 3종:** `SceneGamePlay.Load`의 `pos > 0` 대기 루프 통과, `audioLengthInt` 공급, `OnEnterFrame`의 재생 중(`PLAYING`)/종료(`STOPPED`) 상태 동기화 |
| `CustomGameplayPatches` | `ControlIngameNotePanelLogic.Setup` | `PatternMap` 라운드트립 생성자(`new PatternMap(bytes, laneType, GamePatternMode.NORMAL)`) 주입, `AutoPlay` 적용 |
| `CustomGameplayPatches.Audio` | `ControlIngameNotePanelLogic.Play` / `PauseGame` / `SetPlayTimeFromAudioSync` / `SceneGamePlay.SetPause` / `SoundManager.SetBgmPause` | 타임라인 동기화 및 재생·일시정지 연동 |
| `CustomGameplayPatches.Audio` | `EventInstance.setPitch` | 커스텀 곡의 빈 핸들에 온 `setPitch(0)`/`setPitch(1)`로 음악·영상을 멈추고 다시 튼다(일시정지, 되감기 뒤 재개, 게임 오버) |
| `CustomGameplayPatches` | `ControlIngameActionManager.ActionPress` | 키뷰어 레인 상태 |
| `CustomGameplayPatches` | `ControlIngameNotePanelLogic.IngameLogic_OnNoteHit` / `IngameLogic.AddInput` | 실시간 `JudgmentBar` FAST/SLOW 오차 등록(`AddInput`은 롱노트를 뗀 시각 기록용). `AllPerfect`는 `Setup` 뒤 판정 범위를 바꾼 사본으로 처리 |
| `CustomGameplayPatches.Result` | `SceneGamePlay.IsCanSendApiPlayEnd` / `IsCanSavePlayRecord` | Save Guard — 커스텀 곡 또는 보조 모드 사용 시 기록 저장·서버 업로드 차단 |

## 3. 시네마(BGA) · 오버레이 · 노트 효과 & 성능 최적화

| 모듈 | 구조 / 후킹 타깃 | 핵심 설계 |
| :--- | :--- | :--- |
| `CustomCinema` | `ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync` + `ControlIngameBase.UI.RectViewportBack` | 커스텀 영상이 있을 때 공용 `PlayVisualPartsType.BACKGROUND` 로딩을 스킵하고, `RectViewportBack`에 풀스크린 `VideoPlayer` + `RenderTexture` + `RawImage`를 부착 (영상 오디오 음소거, 250ms 드리프트 보정) |
| `Overlay` / `JudgmentBar` / `KeyViewer` | `Core.OnUpdate` + uGUI `ScreenSpaceOverlay` 풀링 캔버스 | IMGUI 스트립 무관하게 동작; 비플레이 중 `_anyVisible` 플래그로 `HideAll()` IL2CPP 호출 0회 유지 |
| `NoteEffects` | `ControlIngameNote.Show`/`Hide` + `ControlIngameNotePanelLogic.Update` (**동적 패치**) | 효과가 하나라도 켜져 있을 때만 플레이 시작 때 붙임(OFF 시 트램폴린 오버헤드 0%). 흔들림·속도 카오스·레인 가림을 모두 매 프레임 노트 위치 + 패널 위치 = 판정선까지 거리로 계산한다. 속도 카오스는 거리와 롱노트 길이에 배율을 곱하고 노트를 더 일찍 꺼내며, 누르는 롱노트의 히든·페이드 아웃은 꼬리로 잰다 |
| `CustomNoteSkin` | `ControlIngameNote.Setup` | `{GameDir}\CustomNotes\` PNG를 스캔해 5개 `ControlIngameNotePage`(`Odd`/`Even`) 하위 `Image` 스프라이트 교체 |
| `CustomMarathon` | `SceneGamePlay.OnInit`/`SinglePlayEnd`/`Exit`/`AbandonAsync`, `ScenePlayResult.OnInit`/`MoveSceneToPlayList`/`MoveSceneToPlayListAsync` | 커스텀 곡 무작위 연속 플레이, 결과창 `Overlay` 배너, `Esc` 중단, `CustomMarathonAutoNext` 자동 전환 |
| `CustomAudioManager` | FMOD Core System (`MODE.CREATESAMPLE` + `Time.frameCount` 프레임 캐시) | RAM 선디코딩으로 플레이 중 디스크 I/O·스트림 락 경합 제거, 프레임당 FMOD P/Invoke 최대 1회 |
