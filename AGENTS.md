# KALPA CosmicSymphony Modding Project (`AGENTS.md`)

**KALPA CosmicSymphony** (`QueseraGames`, Steam AppID: `2717010`)용 커스텀 차트·시네마·노트 스킨·마라톤 모드(`KalpaCustomChartMod`) 인수인계 허브 문서.
- **엔진 / 백엔드:** Unity `6000.3.29f1` · IL2CPP (`global-metadata.dat` v39, `GameAssembly.dll` SHA-256 덤프 기준 `c336f45f...77c8`, 현재 설치본은 2026-12-25 업데이트된 `fb23b97d...84f9`, 빌드 `27654747`) · MelonLoader 0.7.5 (2027-01-02 실기 로그 기준, 이전 0.7.3, `net6.0`, 124개 Interop DLL)
- **검증 상태:** 순수 단위 테스트 100개 통과(`InvariantGlobalization=true`), Release 빌드 경고 0 / 오류 0. 실기 검증 로그 `logs\MelonLoader_Hwa_Latest.log`(v1.2.0까지). **v1.3.0(마라톤·노트 스킨·레인 가림 수정)과 v1.3.1(속도 카오스·흔들림 수정)은 2026-12-19 배포만 했고 실기 미확인**
- **v1.3.2 (2026-12-19 실기):** 새 게임 빌드에서 로딩·곡 주입·시간 맞추기·`NoteSpeedChaos`(노트별)·`NoteSway`·`Hidden`·`Sudden`은 확인. 누르는 롱노트·페이드·레인별 카오스·마라톤·노트 스킨은 미확인. 이때 남은 일시정지 3초 건너뜀은 v1.3.4에서 고쳤다.
- **v1.3.3 (2026-12-28):** 빌드 27654747에서 빠지던 곡 목록 자켓 패치 수정. 새 빌드 로그에서 로딩·곡 목록 주입·커스텀 곡 시작까지 오류 0건(자켓이 화면에 맞게 나오는지는 미확인).
- **v1.3.4 (2026-12-28):** 판정바·`AllPerfect`·키뷰어·일시정지 재개·게임 오버 음악·일시정지 화면 겹침 수정, 설치까지 했고 **실기 미확인**. 원인은 대부분 인라인으로 죽은 훅이다([dead-ends.md](docs/handover/dead-ends.md) 6장). 게임이 업데이트되면 훅 대상이 아직 불리는지부터 볼 것.
- **v1.3.5 (2026-12-28):** `AutoPlay`의 자동 플레이를 `AllPerfect`처럼 일반 플레이로 제한. 설치까지 했고 **실기 미확인**.
- **v1.5.1 (2026-12-29, 첫 GitHub 릴리즈):** ① 플레이 시작 때 게임 사운드 설정값과 추천값을 **로그에만** 남긴다(`[SoundSettings]`, 설정 항목 없음). 값 읽기는 같은 날 v1.5.0 실기 로그로 확인했다. 추천값은 `SoundSettingsCheck`와 README 두 곳에 있으니 함께 고칠 것. ② 고스트·멀티에서는 `Setup`의 `autoMode`를 명시적으로 꺼서 오토 플레이가 걸리지 않게 했다(**고스트·멀티 실기 미확인**).
- **화면에 띄우던 사운드 안내(v1.5.0, 커밋 `1b73cef`):** 사용자가 원한 것은 로그 출력이라 바로 뺐다. v1.5.0이 쓴 설정 템플릿 v5는 배포된 적이 없어 v1.5.1에서 v4로 되돌렸고, v1.6.0에서 v6으로 건너뛰었다. v1.4.0도 되돌린 버전이라 번호를 건너뛰었다.
- **플레이 음악만 dB로 조절하는 `BgmVolumeDb`(v1.4.0, 커밋 `d5fc3d4`):** 2026-12-29에 넣어 `-1`로 한 번 켜 본 뒤 사용자 요청으로 되돌렸다. 사용자는 같은 날 **게임 자체의 사운드 설정**(마스터 50 · 플레이 BGM 50 · 플레이 효과음 50 · 버퍼 512 등)으로 해결했다고 했고, 그 값을 README의 "추천 사운드 설정"에 적었다. 어느 항목이 효과를 냈는지는 확인하지 않았다. 음량 요청이 또 오면 모드에 기능을 넣기 전에 이 게임 설정부터 안내할 것.
- **커스텀 곡이 찢어져 들리던 문제(2026-12-28):** 사용자가 헤드셋 문제로 결론지었다. 그 사이 만든 v1.3.6(float 디코딩)·v1.3.7(마스터 버스 재생, `[AudioCheck]` 로그)은 사용자 요청으로 되돌렸다. 알아낸 것은 [dead-ends.md](docs/handover/dead-ends.md) 7장.
- **게임이 업데이트되면 게임을 한 번 켜서 인터롭을 다시 만든 뒤 모드를 다시 빌드할 것.** 옛 인터롭으로 빌드하면 경고 없이 통과해도 실행 중 `MissingMethodException`이 난다.
- **v1.5.1 실기 (2027-01-01, 「유령열차」 자동 플레이 한 판 완주):** 시네마 영상(0~157초 내내 음악과 0.05초 이내), 판정바, 키뷰어, 일시정지·재개(영상과 음악이 멈춘 자리에서 함께 이어짐), 일시정지 화면에 판정바·키뷰어가 겹치지 않는 것까지 확인. 손으로 친 판정, `AllPerfect`, 게임 오버 음악은 미확인.
- **v1.5.2 (2027-01-01 실기):** 영상이 바깥 틀·체력 막대·점수를 덮던 것을 고쳤다(`EnsureLayerOrder`가 영상을 `RECT.panelBack` 바로 뒤에 둔다, [dead-ends.md](docs/handover/dead-ends.md) 8장).
- **v1.6.0 (2027-01-01 실기):** 감상 모드(`CinemaMode`·`CinemaGearOpacity`)를 뺐다. 게임에 원래 있던 기능이 아니고 사용자가 원한 적도 없다. 다시 넣지 말 것. 설정 템플릿은 v6이며(v5는 v1.5.0이 썼다), 옛 설정 파일은 켤 때 두 항목만 빠지고 나머지 값은 그대로 옮겨진다.
- **v1.7.0 (2027-01-02):** 채보 읽기를 형제 모드와 같은 수준으로 맞추고(정지·갈래·인코딩·롱노트 이름·마디선), 훅을 하나씩 걸게 바꿨다(`HookInstaller`). 바뀐 점은 [CHANGELOG.md](CHANGELOG.md).
- **v1.6.1 (2027-01-02 풀코스 감사, v1.8.0에 합쳐 커스텀 곡 연주까지 확인. 마라톤·노트 스킨은 실기 미확인):** ① `CustomMarathon.OnResultShown`에서 정상 완주 직후 비커스텀/null 결과창이면 `Abort()`하지 않던 버그 수정 ② `CustomJackets` 텍스처 로드/스프라이트 생성 실패 시 누수 수정 ③ `CustomAudioManager.SetBgmPaused`에서 프레임 캐시 무효화 및 `getLength` 반환값 확인 ④ `AddInput`에 `Finalizer` 적용(파일 분할은 v1.7.0의 `CustomGameplayPatches.*.cs` 구성을 쓴다) ⑤ 데드코드·불필요 할당 제거, `NoteEffects` `Rect` null 가드, `CustomTrackRegistry` 맵 ID/키 중복 제거 ⑥ 순수 단위 테스트 33→47건 확장 및 `ModConfig` 테스트 직렬화.
- 실기 점검: `tools/selftest`를 빌드한 뒤 `python tools/selftest/drive.py boot` → `play 3` → `cmd "cinema"`·`shot 이름` → `end`. 소리 없이 켜지고, `end`가 게임을 끄고 DLL과 설정을 되돌린다(명령은 `drive.py`와 `SelfTest.cs` 맨 위).
- **v1.8.0 (2027-01-02):** 무인 점검을 모드 안에 합쳤다(사용자 요청, `mod/Features/SmokeTest.cs`). `SmokeTest=1`일 때만 판정 기록 훅을 직접 걸고, 점검용 값(`ApplySmokeTestValues`)은 메모리에서만 바꾼다. 설정은 게임을 켤 때만 읽는다: 도중에 켜지면 점검 없이 오토 플레이만 걸리기 때문이다. 설정 템플릿은 v7. 2027-01-02 게임에서 시험 곡(59노트, 시각 오차 0ms)과 실제 곡(551노트)을 끝까지 확인했다. v1.7.0의 채보 읽기도 이때 처음 게임에서 확인됐다. 곡 목록은 뜨는 데 걸리는 시간이 매번 달라서, 시간을 재지 말고 `CurrentPlayListTrackPC`에 곡이 뜬 것을 보고 고른다(탭이 만들어지기 전에 고르면 게임 안에서 예외가 난다).
- **v1.8.1 (2027-01-02):** 설정 파일을 형제 모드와 같은 규칙으로 읽고(`켬`·`끔`·`:` 줄·전각 글자), 머리줄의 전각 공백을 읽는다. 게시한 DLL로 무인 점검 통과(59노트, 시각 오차 0ms, 로그 오류 0줄). 설정에 `켬`을 적은 상태로 게임을 켜 보지는 않았다(해석은 단위 테스트 75개로만 확인).
- 무인 점검: `python tools/selftest/charttest.py --dll "<시험할 DLL>"`(약 1분 반). 변박·변속·정지·갈래·롱노트·한국어(949) 제목이 섞인 시험 곡을 잠깐 만들고 `SmokeTest=1`로 게임을 켜서, 판정된 노트 시각을 모드 코드와 따로 계산한 값과 견준다. 게임의 곡 목록이 4키 탭이어야 한다(5키 탭이면 시험 곡이 걸러져 다른 곡으로 넘어간다). 끝나면 시험 곡을 지우고 설정을 되돌린다. 위의 `SelfTest.cs`는 화면·시네마를 들여다보는 진단 도구라 따로 남겼다.

## 보호 구역 (Do-Not-Touch)
- **인라인/호환 훅 유지:** `Patch_SceneGamePlay_LoadPlayBGM`, `Patch_SaveGuard_SavePlayRecord`(빌드 27654747에서 인라인됐지만 구버전 호환용으로 보존).
- **오디오 되돌린 항목 재도입 금지:** `PCMFLOAT` 디코딩과 `bus:/` 리미터 우회(`dead-ends.md` 7장), `BgmVolumeDb`(v1.4.0), 화면 사운드 안내(v1.5.0), 감상 모드(v1.6.0).
- **판정/싱크/레이어 핵심:** `ApplyAllPerfect`(`MissGradeIndex = 3`), `EventInstance.setPitch` 일시정지·재개(다른 곳에서 재개 금지), `NoteEffects`의 `offsetTimeMilliseconds` 네이티브 읽기·거리 계산, `CustomCinema.EnsureLayerOrder`(`RECT.panelBack` 바로 뒤), `SoundSettingsCheck` 추천값.
- **고위험 보류 후보:** `User.GetItemUnlocked(long)` 음수 전체 허용(커스텀 ID 전용 의도), `Overlay.Box` `readonly record struct`(현재 경고 0), `CustomJackets` `__4__this` 프로퍼티 탐색(`GetField` 폴백 미추가), `CustomMarathon` `SceneParameters` 수동 박싱/언박싱, 고스트·멀티·수동 판정·게임 오버 음악 실기 미확인.

## 핵심 불변 규칙 (Always-On Invariants)
1. **FMOD 가상화 3종 세트 유지:** 커스텀 곡은 빈 `EventInstance`를 반환하므로 `getTimelinePosition` · `EventDescription.getLength` · `getPlaybackState` 3개를 모두 패치해야 0노트 즉시 종료를 막을 수 있다.
2. **`PatternMap` 라운드트립 생성자 강제:** 반드시 `new PatternMap(map.ToBytes(), laneType, (GamePatternMode)0)`로 반환한다 (`new PatternMap()`은 내부 배열이 `null`이라 `ArgumentNullException` 발생).
3. **`Track.SegmentMilliseconds` 빈 리스트 초기화:** `null`이면 `Load` 코루틴이 100%에서 멈추므로 빈 `List<int>`로 초기화하고, `LoadBank`/`GetSfx` 커스텀 키 스킵 및 선행 BGM 로드를 유지한다.
4. **CUSTOM 탭 키 & 순서 보존:** 탭 키는 `PackItemKey`와 동일한 `"CUSTOM_PACK"`을 사용하고, 기존 탭 인덱스 밀림 방지를 위해 카테고리 목록 맨 뒤에 `Add`한다.
5. **Save Guard 및 원곡 비파괴:** 커스텀 곡 플레이 시 `IsCanSendApiPlayEnd` / `IsCanSavePlayRecord`로 서버 기록 전송을 차단하고, 4K/5K 자동 감지 및 시네마 배경 파츠 스킵을 유지한다.
6. **IL2CPP 빌드 제약 준수:** `.csproj`는 `<Nullable>disable</Nullable>` 유지(`CS0656` 회피) 및 `Il2CppNewtonsoft.Json.dll` 참조를 유지한다. (`TrackCoverManager.AddTrackCover` / `AddSkipClearKey`는 `static`)
7. **노트 위치는 패널 위치와 더해야 화면 거리:** `note.anchoredPosition.y`는 곡 시작부터의 절대 위치이고 `UpdateNote`는 매 프레임 불리지 않는다. 레인 가림·속도 카오스·흔들림은 모두 `ControlIngameNotePanelLogic.Update` Postfix에서 판정선까지 거리로 계산한다([dead-ends.md](docs/handover/dead-ends.md) 5장).
8. **기록 차단 훅이 먼저:** `HookInstaller`는 `CustomGameplayPatches.IsSaveGuard`에 든 훅부터 걸고, 실패하면 아무 훅도 걸지 않는다. 기록 차단 훅을 더하면 `IsSaveGuard`에도 넣을 것.
9. **`BmsControlFlow.cs`는 리듬게임 모드 아홉 곳이 같은 파일이다.** 고치면 함께 고칠 것(네임스페이스만 다르다).

## 빌드 · 테스트 · 실행
- **빌드 & 자동 배포 (`$(GameDir)\Mods\KalpaCustomChartMod.dll`):**
  `dotnet build mod/KalpaCustomChartMod.csproj -c Release` (배포 생략 `-p:SkipDeploy=true`, 경로 오버라이드 `KALPA_GAME_DIR`)
- **단위 테스트 (100개, GitHub Actions에서도 돈다):**
  `dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release`
- **런타임 데이터:** `{GameDir}\hwa\` (곡/차트/시네마), `{GameDir}\SaveCustomKey\config.txt` (v7 설정), `{GameDir}\CustomNotes\` (노트 스킨 PNG)

## 상세 문서 라우팅 (docs/handover/)
| 문서 | 다루는 내용 |
| :--- | :--- |
| [environment-and-build.md](docs/handover/environment-and-build.md) | 게임/엔진 스펙, 런타임 데이터·덤프·Interop 경로, config v7 규격, 빌드/테스트 상세 |
| [hooks-and-pipeline.md](docs/handover/hooks-and-pipeline.md) | 곡 목록/자켓/차트/오디오/오버레이/노트효과/시네마/스킨/마라톤 후킹 및 실측 Trigger 규격 |
| [dead-ends.md](docs/handover/dead-ends.md) | FMOD 가상화, PatternMap/Track 초기화, CUSTOM 탭 RVA 버그, v39 덤프 및 C# 빌드 함정 |
| [hooks.md](docs/hooks.md) | 상세 후킹 레퍼런스 문서 |
| [custom_chart_guide.md](docs/custom_chart_guide.md) | 커스텀 차트 제작 및 데이터 규격 가이드 |
| [README.md](README.md) · [CHANGELOG.md](CHANGELOG.md) | 프로젝트 개요 및 버전별 변경 이력 |
