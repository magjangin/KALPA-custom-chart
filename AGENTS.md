# KALPA CosmicSymphony Modding Project Handover (`AGENTS.md`)

## 1. 대상 게임 및 환경
- **게임:** KALPA CosmicSymphony (개발사: `QueseraGames`, Steam AppID: `2717010`)
- **설치 경로:** `H:\steam\steamapps\common\KALPA CosmicSymphony`
- **엔진 / 백엔드:** Unity `6000.3.29f1` / IL2CPP (`global-metadata.dat` v39)
- **GameAssembly.dll SHA-256:** `c336f45f199c526e14fb5a7b4266eee498eadb84acfea489b907a75a4a3077c8` (ImageBase: `0x180000000`)
- **모드 로더:** MelonLoader 0.7.3 (`net6.0` 런타임, `MelonLoader\Il2CppAssemblies` 124개 DLL 생성 완료)
- **런타임 데이터 경로 (기존 리듬게임 커스텀 차트 레포 공통 규격):**
  - `{GameDir}\hwa\` — 커스텀 곡 폴더 (`info.txt`, `.bms`/`.bme`/`.bml`/`.json`, `.ogg`/`.mp3`/`.wav`/`.flac`, `cover.png`/`jacket.png`, 시네마/BGA `.mp4`/`.webm`/`.mov`/`.m4v`)
  - `{GameDir}\SaveCustomKey\config.txt` — Sixtar Gate / PIU RISE / DEFLATE 통합 표준 템플릿(v3, 자동 마이그레이션·핫리로드·확장 불리언·색상 파서·인라인 주석·실행 시 도전 옵션 자동 초기화 지원): `[플레이]`, `[판정바]`, `[키뷰어]`, `[노트 흔들림]`, `[노트 속도 카오스]`, `[서든 / 히든]`, `[페이드 인 / 페이드 아웃]`, `[시네마 / BGA]`, `[진단]`

## 2. 메타데이터 덤프 및 레퍼런스 경로
- **v39 메타데이터:** `il2cpp_dump\rea_metadata_v39.json`, `il2cpp_dump\script.json`, `il2cpp_dump\dump.cs`, `il2cpp_dump\ghidra_seeds.json`
- **Interop 어셈블리:** `H:\steam\steamapps\common\KALPA CosmicSymphony\MelonLoader\Il2CppAssemblies\` (124개 DLL)
- **문서:** `README.md`, `CHANGELOG.md`, `docs\hooks.md`

## 3. 핵심 후킹 타깃 및 파이프라인
- **곡 목록 주입 (`mod/Features/CustomSongListPatches.cs`, `CustomTrackRegistry.cs`):** `User.set_Packs` (`PackID=900000`, 표시명 `"CUSTOM"`, `PackItemKey="CUSTOM_PACK"`), `User.set_Tracks` (`TrackID=900001..`), `User.set_Maps` (`MapID=9000000..`, 5K/4K), `User.GetTrackUnlock`, `PlayListHelper.IsTrackUnlock` / `IsTrackStoryLock`.
- **자켓 주입 (`mod/Features/CustomJackets.cs`):** `TrackCoverManager.IsTrackCoverLoaded` / `GetTrackCoverSprite` / `LoadTrackCover`, `LoadAssetTrackCover.TryLoadAssetFromPool`.
- **차트·오디오·프리뷰·Save Guard (`mod/Features/CustomGameplayPatches.cs`, `Managers/CustomAudioManager.cs`):**
  - `WebRequest.Send` (`ApiDownloadTrackMapBinary` 로컬 `PatternMap.ToBytes()` 공급 + `WebResponse` 성공 콜백)
  - `SceneGamePlay.Load` / `LoadPlayBGM` / `InitUI` / `SetPause` / `UnPause` / `UnLoadPlayBGM` / `OnClose`
  - `ControlIngamePlayVisualPartsManager.LoadPlayVisualPartsSetAsync` (커스텀 시네마 영상이 있을 때 `AddNotLoadPlayVisualPartsType(PlayVisualPartsType.BACKGROUND)`로 공용 배경 파츠 로딩 스킵)
  - `ControlIngameNotePanelLogic.Setup` / `Play` / `PauseGame` / `PressAction` / `SetPlayTimeFromAudioSync`
  - `IngameLogic.Hit` (`AllPerfect` 최고 판정 오버라이드 + 실시간 `JudgmentBar` 오차 등록)
  - **uGUI 오버레이 · 판정바 · 키뷰어 (`Overlay.cs`, `JudgmentBar.cs`, `ShapeMask.cs`, `KeyViewer.cs`, `KeyLabel.cs`, `PlayState.cs`):** 풀링 기반 ScreenSpaceOverlay 캔버스로 세로/가로·모양(사각/알약/다이아몬드)·위치(Left/Right/Center) 판정바와 4K/5K 실시간 키뷰어 렌더.
  - **노트 효과 (`NoteEffects.cs`, `NoteCoverMath.cs`):** `ControlIngameNote.UpdateNote` / `Hide` 훅으로 `Sudden`, `Hidden`, `FadeIn`, `FadeOut`, `NoteSway`, `NoteSpeedChaos` 적용.
  - **시네마 / BGA (`mod/Features/CustomCinema.cs`):** `SceneGamePlay.ControlIngameBase.UI.RectViewportBack`에 `VideoPlayer` + `RenderTexture` + `RawImage` 부착(영상 오디오 음소거, BGM 싱크 드리프트 보정, `CinemaMode` 시 오토플레이 + HP바/텍스트 UI 숨김 + 기어 불투명도 조절)
  - `SoundManager.PlayPreviewSound` / `StopPreview` / `SetPreviewPause` / `SetPreviewVolume`
  - `SceneGamePlay.IsCanSendApiPlayEnd` / `IsCanSavePlayRecord` (Save Guard)
- **실측 규격 (`logs/pattern_math.asm`, `logs/IngameLogic.asm`, `logs/audio_sync.asm`):**
  - `Trigger.SET_BPM (32)`: `parameterA = (int)Math.Round(bpm * 1000.0)` (milli-BPM), `parameterB = beat`
  - `Trigger.NOTE (0)`: 0-indexed `lane`, `parameterA = durationMs` (0=탭, >0=롱노트)

## 4. 실패 이력 및 주의사항 (Dead Ends)
- **`SceneGamePlay.<Load>d__131.MoveNext` 및 `SceneGamePlay.OnEnterFrame`의 FMOD Studio 가상화 3종 필수:** 커스텀 곡은 `SoundManager.GetSfx`가 빈 `EventInstance`(`handle == IntPtr.Zero`)를 반환하므로 ① `EventInstance.getTimelinePosition`(대기 루프 통과 + 실제 ms 반환) ② `EventDescription.getLength`(`audioLengthInt` 공급) ③ `EventInstance.getPlaybackState`(재생 중 `PLAYING` / 종료 시 `STOPPED` 반환 — 누락 시 즉시 0노트 All Combo 결과창 직행) 3개를 모두 패치해야 함.
- **커스텀 `PatternMap`은 반드시 `new PatternMap(map.ToBytes(), laneType, (GamePatternMode)0)` 라운드트립 생성자로 반환해야 함.** 기본 생성자 `new PatternMap()`은 `multipleLaneNoteInfos` 등 내부 배열이 `null`이라 `ControlIngameNoteLogic.SetupNoteLogic`에서 `ArgumentNullException` 발생.
- **커스텀 `Track` 생성 시 `SegmentMilliseconds`가 `null`이면 로딩 100%에서 멈춤.** `SceneGamePlay.<Load>d__131.MoveNext`가 `Track.GetSegmentTimeMillisecondsList()` → `Enumerable.OrderBy(SegmentMilliseconds, ...)`를 호출하므로 반드시 빈 `List<int>`로 초기화해야 함. 또한 `Load` 코루틴은 `LoadPlayBGM`이 아니라 `SoundManager.LoadBank` / `GetSfx`를 직접 호출하므로 커스텀 키 스킵 패치와 `SceneGamePlay.Load` 선행 BGM 로드가 필요함.
- **CUSTOM 탭 키는 반드시 팩의 `PackItemKey`(`CUSTOM_PACK`)와 같아야 함.** `ControlPlayListScrollView.SetFilterTrack`(RVA `0x496010`)은 `User.Packs`에서 `Pack.PackItemKey == CategoryPath`(람다 `b__87_0`, Pack+0x20)를 찾고, 없으면 `CategoryPath`를 `"ALL"`로 덮어씀(`0x497066`). 탭 키를 `"CUSTOM"`으로 쓰던 1.0.0은 탭 강조는 CUSTOM인데 목록은 ALL(원곡 전체)인 버그가 있었음.
- **CUSTOM 탭을 목록 앞쪽에 끼워 넣지 말 것.** `SetCategoryListToPlayList`가 `GetDefaultFilterList` 결과에서 일부 키를 지운 뒤 `ControlHorizonTabCategory.InitCategoryItemAsync`가 저장된 키를 못 찾으면 0번 탭을 고름 → 맨 뒤에 `Add`해서 원래 인덱스를 밀지 않음.
- `Il2CppDumper.exe` / 구버전 `Cpp2IL.exe`는 v39 미지원 → `rea-hwa@7.0.0` CLI + MelonLoader 0.7.3 내장 `Il2CppAssemblyGenerator`로 해결.
- `Il2Cppmscorlib.dll` 참조 시 `<Nullable>enable</Nullable>`은 `CS0656` 유발 → `<Nullable>disable</Nullable>` 유지.
- `TrackCoverManager.AddTrackCover` / `AddSkipClearKey`는 `static` 메서드.
- `Pack`/`Track`/`Map` 생성자 메타데이터 참조를 위해 `Il2CppNewtonsoft.Json.dll` 참조 필요.

## 5. 빌드, 테스트 및 배포
- **빌드 & 자동 배포:** `dotnet build mod/KalpaCustomChartMod.csproj -c Release` → `$(GameDir)\Mods\KalpaCustomChartMod.dll` (생략 시 `-p:SkipDeploy=true`, 경로 오버라이드 `KALPA_GAME_DIR`)
- **순수 단위 테스트 (`InvariantGlobalization=true`, 10/10 통과):** `dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release`
- **실기 검증 로그:** `logs\MelonLoader_Hwa_Latest.log`
