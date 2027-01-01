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
- **코루틴·람다 클래스를 `typeof(..._d__53)`처럼 번호까지 써서 참조하지 말 것:** 번호는 게임 업데이트 때마다 바뀔 수 있다(빌드 27370358 `d__53` → 27654747 `d__51`). 이름 앞부분으로 찾아 `TargetMethod`로 넘긴다(`CustomJackets.Patch_PlayListItem_LoadTrackThumbnailAsync_MoveNext`).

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

## 6. 인라인으로 죽은 훅 (2026-12-28, buildid 27654747 기계어로 확인)
- **증상:** 오류가 하나도 없는데 기능만 안 된다. IL2CPP 컴파일러가 함수를 호출부에 합치면 원래 함수는 남아 있지만 아무도 부르지 않아, 거기에 건 Harmony 패치는 성공하고도 불리지 않는다.
- **이름 대조로는 못 찾는다.** 인터롭에 타입·메서드가 있는지 보는 점검은 모두 통과한다. `GameAssembly.dll`에서 그 함수 주소로 가는 `call`/`jmp`(E8/E9 상대 주소)를 세어 0곳인지 볼 것. 델리게이트·가상 함수·코루틴 생성은 0곳이 정상이다. Cpp2IL ISIL 글자 검색으로 세면 큰 코루틴의 점프 테이블을 못 따라가 0으로 잘못 나온다.
- **이번 빌드에서 죽은 것:** `IngameLogic.Hit`(12-14 빌드에서는 2곳, 지금 0곳. `AddInput`·`Seek`에 합쳐짐), `ControlIngameNotePanelLogic.PressAction`(한 프레임에 입력이 하나일 때만 불리고 둘 이상이면 합쳐진 코드가 돈다), `SceneGamePlay.LoadPlayBGM`(`Load`에 합쳐짐. 커스텀 음악은 `EnsureCustomContextFromScene`이 대신 불러와 문제없음), `IsCanSavePlayRecord`(앞에 있는 `IsCanSendApiPlayEnd`가 막으므로 저장 차단은 유지됨).
- **일시정지 재개를 `SetPlayTimeFromAudioSync`에서 처리하지 말 것:** 게임은 되감기를 시작하기 직전에 이 함수를 한 번 부른다. 거기서 음악을 틀면 3초 먼저 나온다. `Play(isResume: true)`도 일반 플레이의 재개에서는 불리지 않는다.
- **고스트·멀티 플레이에는 기록 차단이 없다:** `SceneGhostPlay`·`SceneMultiPlay`는 `ApiPlayEnd`를 직접 만들고, Save Guard는 `SceneGamePlay`에만 걸려 있다. 판정이나 입력을 바꾸는 기능은 `IsInSceneGamePlay`로 막을 것(`AutoPlay`·`CinemaMode`·`AllPerfect`가 쓴다). 패널의 `ControlIngameBase`는 `Setup` 안에서 채워져 Prefix에서는 비어 있으므로, 장면이 들고 있는 패널과 포인터를 견준다.

## 7. 커스텀 곡이 찢어져 들릴 때 (2026-12-28, 게임의 `fmodstudio.dll` 2.03.09로 측정)
- **결론: 헤드셋 문제였다(사용자 판단).** 모드를 뜯기 전에 `music.ogg`를 게임 밖에서, 다른 스피커로도 들어 볼 것. summertime 실기 42초에서 끊김·음악 멈춤·넘침은 0이었고, 음악만 출력한 결과는 `음원 × 0.6`과 같았다(차이 0.000015).
- 아래 둘은 실제로 있는 결함이지만 그 찢어짐의 원인은 아니었다. v1.3.6·v1.3.7에서 고쳤다가 사용자 요청으로 되돌려 **지금 코드(v1.3.5)에는 남아 있다.**
  - **낱개 `.ogg`·`.mp3`는 FMOD가 언제나 PCM16으로 풀어** 0dB를 넘는 꼭대기가 잘린다(`CREATESOUNDEXINFO.format`을 `PCMFLOAT`로 줘도 무시). 공식 곡(FSB)은 float다. 고칠 때는 NVorbis(`ClipSamples = false`)로 풀어 `OPENMEMORY | OPENRAW` + `PCMFLOAT`로 넣으면 된다. 인터롭의 `CREATESOUNDEXINFO`는 콜백 델리게이트가 있어 `ref`로 못 넘기니, 같은 배치의 구조체로 `fmodstudio.dll`을 직접 부른다.
  - **커스텀 음악은 게임의 리미터를 거치지 않는다.** 공식 곡과 타격음은 스튜디오 `bus:/`의 리미터(-0.1dB)를 거치지만 `default(ChannelGroup)`에 재생한 음악은 그 뒤에 더해져, 타격음이 겹치면 1.0을 넘는다(재현에서 Discotic Night 15곳, どりーむもーど 8곳, summertime 1곳). `bus:/`를 `lockChannelGroup` → `flushCommands` → `getChannelGroup`으로 얻어 거기에 재생하면 0곳, 지연 0샘플.
- 아닌 것으로 확인: 음악 두 번 겹쳐 재생, 음량 0.6이 안 걸림, 발음 수 초과로 음악이 밀려남, 재생 중 일시정지·재개 반복.
- 게임의 소리 버퍼 기본값은 256샘플 × 2개(약 10.7ms)이다(`UserBurfferSize`=2, 0~5가 64·128·256·512·1024·2048).
- **끊김을 매 프레임 한 번 읽어 재지 말 것:** FMOD는 약 10ms마다 몰아서 섞으므로 10ms 끊김과 읽은 시점 차이를 구분할 수 없다. 작업 스레드에서 1ms 간격으로 읽어야 한다.
- **이 프로젝트에서 `record`와 이벤트 람다는 `CS0656`이 날 수 있다**(4장의 `Nullable`과 같은 원인). 보통 클래스와 이름 있는 메서드로 쓸 것.

## 8. 감상 모드(`CinemaMode`)로 기어 숨기기 (2027-01-01, v1.5.2에서 해결)
- **`SceneGamePlay.ChangePanelOpacity(0)`로는 기어가 사라지지 않는다.** 오류도 없고 로그도 정상이지만 화면은 그대로다. 로그만 보고 성공으로 판단하지 말고 화면을 찍어 확인할 것.
- **`InitUI`는 너무 이르다:** 기어가 아직 없어 `HideHpBar`가 `NullReferenceException`을 내고, `RECT.panelBack`도 아직 붙지 않았고, 곡 정보가 늦게 채워져 영상(`CustomCinema.IsActive`)도 없다. 셋 다 `ControlIngameNotePanelLogic.Setup` Postfix에서는 있다.
- **해결:** `ControlIngameBase.UI`의 층에 `CanvasGroup`을 붙여 투명도를 준다. 기어 안의 입자(`UIParticle`)에도 듣는다.

| 층 | 들어 있는 것 |
| :--- | :--- |
| `RectViewPort` | 기어, 레인, 노트, 타격 효과 |
| `RectViewportBack` / `RECT.panelBack` | 바깥 틀, 체력 막대, 점수, 정확도, 판정 수. 영상을 준비한 뒤에 붙는다 |
| `RectViewportBack` / `KalpaCustomCinemaLayer` | 우리 영상. `RECT.panelBack` 바로 뒤에 두어야 한다(`EnsureLayerOrder`). 맨 앞에 두면 체력 막대와 점수를 덮는다 |
| `RectViewMainCenter` | 달 모양 장식(`PlayVisualPartsType.CENTER_OBJECT`) |
| `RectGradeCombo` | 콤보, 판정 글자 |
| `RectProgress` | 화면 아래 진행 막대 |

### 실기 점검 도구를 쓸 때
- 일시정지는 `SetPause(true)`가 아니라 `ForcePause()`, 재개는 `UnPause()`가 아니라 `IngamePause.OnEventResume()`로 부른다. 앞의 것들은 `isPaused` 값이나 창을 건드리지 않아, 재개가 안 되거나 일시정지 창이 남는다(모드 결함으로 착각하기 쉽다).
- 소개 영상이 끝나기 전(`SceneInit`)에 곡 목록으로 넘어가면 빈 목록과 `NullReferenceException`이 나온다. `HideAllPopup()`만 부르면 어두운 막(`Blinder`)이 남아 화면이 절반 밝기로 찍힌다.
- 자동 플레이는 단타 노트마다 키를 한 프레임만 누르므로 키뷰어가 거의 안 보이는 것이 정상이다(`cmd keys`로 켜진 횟수를 센다).
