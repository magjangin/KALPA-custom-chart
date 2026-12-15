# 실패 이력 및 주의사항 (Dead Ends)

## 1. FMOD Studio 가상화 3종 필수 패치
- **`SceneGamePlay.<Load>d__131.MoveNext` 및 `SceneGamePlay.OnEnterFrame`의 FMOD Studio 가상화 3종 필수:** 커스텀 곡은 `SoundManager.GetSfx`가 빈 `EventInstance`(`handle == IntPtr.Zero`)를 반환하므로 아래 3개를 모두 패치해야 한다.
  1. `EventInstance.getTimelinePosition`: 대기 루프 통과 + 실제 ms 반환
  2. `EventDescription.getLength`: `audioLengthInt` 공급
  3. `EventInstance.getPlaybackState`: 재생 중 `PLAYING` / 종료 시 `STOPPED` 반환 (누락 시 즉시 0노트 All Combo 결과창 직행)

## 2. `PatternMap` 및 `Track` 초기화 제약
- **커스텀 `PatternMap` 라운드트립 생성자 필수:** 반드시 `new PatternMap(map.ToBytes(), laneType, (GamePatternMode)0)` 라운드트립 생성자로 반환해야 함. 기본 생성자 `new PatternMap()`은 `multipleLaneNoteInfos` 등 내부 배열이 `null`이라 `ControlIngameNoteLogic.SetupNoteLogic`에서 `ArgumentNullException` 발생.
- **커스텀 `Track.SegmentMilliseconds` 빈 리스트 초기화 필수:** 커스텀 `Track` 생성 시 `SegmentMilliseconds`가 `null`이면 로딩 100%에서 멈춤. `SceneGamePlay.<Load>d__131.MoveNext`가 `Track.GetSegmentTimeMillisecondsList()` → `Enumerable.OrderBy(SegmentMilliseconds, ...)`를 호출하므로 반드시 빈 `List<int>`로 초기화해야 함.
- **선행 BGM 로드 및 커스텀 키 스킵:** `Load` 코루틴은 `LoadPlayBGM`이 아니라 `SoundManager.LoadBank` / `GetSfx`를 직접 호출하므로 커스텀 키 스킵 패치와 `SceneGamePlay.Load` 선행 BGM 로드가 필요함.

## 3. CUSTOM 팩/카테고리 탭 매칭 규칙
- **CUSTOM 탭 키는 반드시 팩의 `PackItemKey`(`CUSTOM_PACK`)와 같아야 함:** `ControlPlayListScrollView.SetFilterTrack`(RVA `0x496010`)은 `User.Packs`에서 `Pack.PackItemKey == CategoryPath`(람다 `b__87_0`, Pack+0x20)를 찾고, 없으면 `CategoryPath`를 `"ALL"`로 덮어씀(`0x497066`). 탭 키를 `"CUSTOM"`으로 쓰던 1.0.0은 탭 강조는 CUSTOM인데 목록은 ALL(원곡 전체)인 버그가 있었음.
- **CUSTOM 탭을 목록 앞쪽에 끼워 넣지 말 것:** `SetCategoryListToPlayList`가 `GetDefaultFilterList` 결과에서 일부 키를 지운 뒤 `ControlHorizonTabCategory.InitCategoryItemAsync`가 저장된 키를 못 찾으면 0번 탭을 고름 → 맨 뒤에 `Add`해서 원래 인덱스를 밀지 않음.

## 4. 툴링 및 C# / IL2CPP 빌드 주의사항
- `Il2CppDumper.exe` / 구버전 `Cpp2IL.exe`는 v39 미지원 → `rea-hwa@7.0.0` CLI + MelonLoader 0.7.3 내장 `Il2CppAssemblyGenerator`로 해결.
- `Il2Cppmscorlib.dll` 참조 시 `<Nullable>enable</Nullable>`은 `CS0656` 유발 → `<Nullable>disable</Nullable>` 유지.
- `TrackCoverManager.AddTrackCover` / `AddSkipClearKey`는 `static` 메서드.
- `Pack`/`Track`/`Map` 생성자 메타데이터 참조를 위해 `Il2CppNewtonsoft.Json.dll` 참조 필요.
