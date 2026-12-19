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

## 5. 노트 위치와 `UpdateNote` (2026-12-19, buildid 27370358 기계어로 확인)
- **`ControlIngameNote`의 `anchoredPosition.y`는 화면 위치가 아니다:** `SetPosition(bool isPress)`가 `(CalculateTriggeredTime(머리) - 정지 보정) × PixelsPerSecond`, 즉 곡 시작부터의 절대 위치를 쓰고, 스크롤은 `SetNotePanelPosition`이 패널 전체를 `-현재시각 × PixelsPerSecond`로 내려서 한다. 판정선까지 거리는 둘을 더해야 나온다.
- **`ControlIngameNote.UpdateNote`는 매 프레임 불리지 않는다:** `PanelNoteInfo.ActionNoteUpdate`에 등록돼 노트 상태가 바뀔 때(`IngameLogic_NoteUpdate`)와 `RefreshAllNoteUpdate`에서만 불린다. 내려오는 동안의 효과를 여기서 계산하면 안 된다.
- 2026-12-19 이전의 서든·히든·페이드는 위 둘을 모두 잘못 알고 절대 위치 하나로 계산해서, 히든·페이드 아웃은 안 걸리고 서든·페이드 인은 노트를 통째로 숨기는 식이었다 → 매 프레임 거리 계산으로 교체.
- **누르는 롱노트를 머리로만 재지 말 것:** `isPress`면 머리 시각을 `Math.Max(노트 시각, 현재 시각)`으로 고정해 끝날 때까지 판정선에 붙여 두므로, 히든·페이드 아웃이면 누르는 내내 안 보인다.
- **속도 카오스를 절대 위치에 곱하지 말 것 (v1.3.0까지):** `pos.y *= 배율`은 60초 노트에서 판정선을 수만 px 벗어난다. 거리에 곱하고 패널 위치를 다시 빼야 한다(`ApplySpeed`, v1.3.1). 함께 지켜야 하는 것:
  - 롱노트는 `sizeDelta.y`(꼬리까지 길이)도 `ScaledLength`로 바꿔야 꼬리가 제때 온다. 거리가 0 아래(놓친 노트)면 배율을 곱하지 않는다 — 곱하면 노트를 거두는 시점(`botPos`)과 어긋난다.
  - 게임은 노트를 **시간**으로 꺼낸다(`ControlIngameNoteLogic.offsetTimeMilliseconds.Item1 = -(topPos + NOTE_MARGIN) / PPS`). 0.6배 노트는 레인 60% 높이에서 튀어나오므로 이 값을 최소 배율로 나눠 넓힌다. 게임이 `Update` 끝에서 매 프레임 다시 쓰고(일시정지 중에는 안 씀) 모드는 그 뒤에 고쳐 쓰므로, 내가 쓴 값과 같으면 건너뛰어야 계속 커지지 않는다. 노트 풀이 모자라면 게임이 `CreateControlNote`로 새로 만든다.
  - 게임은 노트 위치·길이를 `SetPosition(bool)`에서만 쓴다(x는 늘 0). 읽은 값이 내가 마지막에 쓴 값과 다르면 게임이 새로 쓴 것으로 보고 기준값을 갱신한다.
- 위 내용은 모두 기계어와 단위 테스트로만 확인했고 **실기로는 보지 못했다**.
