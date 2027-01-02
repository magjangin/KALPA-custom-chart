# Changelog

## [1.8.3] - 2027-01-02

### 수정 / 안정성 강화
- `CustomCinema`: `Cleanup()` 시 동기화 타이머(`_lastSyncRealtime`) 초기화 및 오브젝트 즉시 비활성화, 영상 준비 완료 시 첫 드리프트 보정 보장.
- `Overlay` / `Core`: 스케일 `NaN`/비유한수 방어, `_whiteSprite` 누락 시 재시도 복구, `End()` 빈 프레임 `_anyVisible` 정리, `Core.OnUpdate`에서 `Overlay.End()` `finally` 보장.
- `JudgmentBar`: 캐시에 남은 파괴된 스프라이트 재생성 복구, `CreateShapeSprite` 예외 시 `Texture2D` 누수 방지, `Reset()` 상태 완전 초기화, 비정상 판정 범위값(`NaN`/음수) 가드.
- `KeyViewer` / `PlayState`: 레인 수 변경(4K↔5K) 시 자동 재바인딩 및 배열 경계 가드, `PlayState.UpdateRangesFromConfig` 기본 판정 범위 초기화 및 버퍼 재사용으로 할당 제거.
- `NoteEffects` / `CustomNoteSkin`: `NoteEffects` 음수 레인 인덱스 및 `note.Note == null` 가드, `CustomNoteSkin` 빈 PNG 조기 반환·폴더 스탬프 파일명 정렬로 불필요한 재로딩 방지.
- `BarLines` / `HwaScanner` / `ModConfig` / `SoundSettingsCheck`: null/빈 목록·비유한 BPM·비정상 오디오 경로 문자 방어, `ModConfig.Initialize` 메타데이터 캐시 초기화, `SoundSettingsCheck` null 안전 처리.

### 리팩토링 / 성능
- `CustomCinema.EnsureLayerOrder`: 이미 목표 형제 순서(`RECT.panelBack` 바로 뒤)일 때 불필요한 재배치 생략.
- `Overlay`: `_whiteSprite` 생성 로직을 `EnsureWhiteSprite()` 헬퍼로 통합.
- `CustomJackets`: 중복된 `Sprite.Create`·실패 정리 로직을 `CreateSpriteFromTexture` 헬퍼로 통합하고 `ClearCache()` 추가.
- `CustomTrackRegistry`: `Rescan()` 시 `CustomJackets.ClearCache()` 연동 및 `CreateCustomTracks()` 재주입 전 `InjectedTracks` 초기화.
- `CustomNoteSkin`: `ApplyToNote`에서 머리/몸통/꼬리 스프라이트를 1회만 조회해 페이지·면별 중복 조회 제거.

### 테스트
- `BmsControlFlowTests.cs` 신규 추가(무할당 패스스루, `#SETRANDOM`/`#ELSEIF`/`#ELSE`, `#SWITCH`/`#CASE`/`#SKIP`/`#DEF`, 중첩 분기, 미닫힘·고아 `#IF` 등 7건) 및 `LoaderEdgeCaseTests.cs` 경계 테스트 5건 추가(총 100/100 통과).

### 검증
- 오프라인 빌드·단위 테스트 검증(이번 회차 실기 게임 실행 점검은 미실시). Release 빌드 경고 0 / 오류 0, 단위 테스트 100/100 통과, `tools/selftest/*.py` 구문 검사 통과.

## [1.8.2] - 2027-01-02

### 수정 / 안정성 강화
- `CustomAudioManager`: 일시정지 해제(`PlayBgm(true)`) 시 같은 프레임 오디오 상태 캐시 무효화, `PlayBgm`/`PlayPreview`에서 `setVolume` 예외 발생 시 FMOD 채널·사운드 핸들 누수 방지.
- `CustomNoteSkin` / `CustomJackets`: 노트 스킨 PNG 읽기를 `FileShare.ReadWrite | FileShare.Delete` + 파일별 예외 격리로 변경해 잠긴·손상된 파일 하나가 전체 스킨 로드를 막지 않도록 개선, 예외 시 `Texture2D` 파괴 보장.
- `CustomTrackRegistry`: `Rescan()` 시 이전 `InjectedTracks`·`InjectedMapsByTrack` 캐시를 비우고, `CreateCustomMaps()` 시 `ByMapId`·`ByMapFile`을 새로 채워 재스캔 시 구 데이터 잔류 방지. 변속 곡의 BPM 범위를 로그에 표시.
- `ChartParsers` / `CustomSongListPatches` / `CustomMarathon` / `SmokeTest`: `ParseJsonText(null/공백)` 방어, `song.Charts` null·빈 목록 방어, `SmokeTest`의 `ScenePlayList` null 가드 추가.
- `ModConfigParser` / `ModConfig`: `TryParseRgba`에서 전각 색 코드·쉼표 숫자를 반각 정규화 후 해석하도록 통일하고, `config.txt` 저장을 임시 파일 기록 후 원자적 교체로 변경해 중단 시 설정 파일 손상 방지.

### 리팩토링 / 성능
- `CustomTrackRegistry`: 중복된 4K/5K 맵 등록 로직을 `RegisterLaneSlot` 헬퍼로 통합.
- `CustomMarathon`: 중복 상태 초기화를 `ResetRoundState` 헬퍼로 통합하고 `System.Random.Shared` 사용.
- `CustomSongListPatches`: `GetDefaultFilterList`에서 `CUSTOM` 탭 존재 여부를 먼저 확인해 불필요한 `StringBuilder` 할당 제거.
- `BmsTimeline` / `TrackInfoParser`: 키음 롱노트 역할(`RoleOfFile`)을 WAV ID별로 캐시해 노트 수만큼 반복되던 문자열 할당 제거, `ConvertFullWidthDigits`에서 전각 숫자가 없을 때 무할당 조기 반환.
- `tools/selftest`: `drive.py`에서 `with open(...)` 컨텍스트 매니저로 파일 핸들 누수 방지, `charttest.py`에 명시적 UTF-8 인코딩 적용.

### 테스트
- `LoaderEdgeCaseTests.cs` 추가(정규화·전각 색상·혼합 `#BPM001` 폭·고아 롱노트·`BarLines` `MinBarMs`·`SongTextReader` BOM 등 11건) 및 `ChartReadingTests.cs`에 설정 템플릿 버전·`SaveGuard` 선행 설치 계약 테스트 2건 추가(총 88/88 통과).

### 검증
- 오프라인 빌드·단위 테스트 검증(이번 회차 실기 게임 실행 점검은 미실시). Release 빌드 경고 0 / 오류 0, 단위 테스트 88/88 통과, `tools/selftest/*.py` 구문·`compare()` 검증 통과.

## [1.8.1] - 2027-01-02

### 수정
- 설정 파일을 형제 모드와 같은 규칙으로 읽는다. `켬`·`끔`·`예`·`아니오` 같은 말, `:`로 적은 줄, 전각 글자(`＝`, `１`, `．`)가 무시되던 것을 고쳤다.
- BMS 머리줄의 이름과 값 사이가 전각 공백(　)이나 줄바꿈 없는 공백이면 그 줄을 못 읽던 것을 고쳤다.

### 내부
- 영상 층 만들기를 층과 재생기로 나눴다(동작은 그대로).

### 검증
- 게시한 파일로 게임을 켜서 확인했다. 정지·변속·갈래·롱노트·한국어(949) 제목이 섞인 시험 곡을 자동으로 연주해 노트 59개의 시각 오차가 0ms이고 모두 최고 판정이다. 단위 테스트 75개 통과. 손으로 친 판정과 마라톤·노트 스킨은 게임에서 확인하지 않았다.

## [1.8.0] - 2027-01-02

### 추가
- 무인 점검(스모크 테스트)을 모드 안에 합쳤다. `SaveCustomKey\config.txt`에서 `SmokeTest=1`로 두고 게임을 켜면 소리 없이 커스텀 곡 하나를 자동 연주해 결과 화면까지 가 보고, 로그에 `[SmokeTest] PASS` 또는 `FAIL`을 남긴다. 기본은 꺼짐이고, 기록은 저장되지 않는다.

### 변경
- 설정 템플릿을 v7로 올렸다. 옛 `config.txt`는 게임을 켤 때 `SmokeTest=0`이 더해진 새 파일로 바뀌고, 나머지 값은 그대로 남는다. 이전 파일은 `config.txt.bak`에 보관된다.
- 같은 날 나온 1.6.1의 수정(마라톤 정리, 자켓·노트 스킨 텍스처 누수, 일시정지 상태 캐시, 입력 시각 정리)을 함께 담았다. 결과창이 아직 곡을 채우지 않은 때는 마라톤을 끊지 않는다.

### 검증
- 이 버전으로 게임을 켜서 확인했다. 정지·변속·갈래·롱노트·한국어(949) 제목이 섞인 시험 곡은 노트 59개의 시각 오차가 0ms이고 모두 최고 판정, 시험 곡 없이 켰을 때는 실제 곡(551노트)이 결과 화면까지 갔다. 단위 테스트 72개 통과. 마라톤·노트 스킨과 손으로 친 판정은 게임에서 확인하지 않았다.

## [1.7.0] - 2027-01-02

### 수정 (채보 읽기)
- `#STOPxx` 정지(채널 `09`)를 무시해, 정지가 있는 채보는 그 뒤가 모두 일찍 나오던 것.
- `#RANDOM`·`#SWITCH` 갈래를 모두 겹쳐 읽던 것. 이제 늘 같은 하나만 읽는다.
- UTF-8이 아닌 채보·`info.txt`의 제목이 깨지던 것(한국어 949, 일본어 932, 중국어 936·950을 알아본다).
- 키음 이름(`hold 시작.wav`/`hold 끝.wav` 등)으로 적은 롱노트가 2자리 채보나 번호가 다른 채보에서 단노트 두 개로 나오거나 사라지던 것. `#LNOBJ`도 읽는다.
- 끝이 없는 롱노트가 통째로 사라지던 것. 이제 단노트로 남고 로그에 개수를 적는다.
- 곡 음원을 0초보다 뒤에 놓은 채보에서 노트가 늦게 나오던 것.
- 변속·박자 변경이 있는 곡에서 마디선이 첫 BPM대로 그어져 어긋나던 것. `AudioOffsetMs`도 이제 노트와 마디선에 함께 듣는다.
- 맥에서 복사한 폴더의 `._`로 시작하는 부속 파일을 채보·음원으로 고르던 것.
- 채보 하나가 깨져 있으면 그 곡의 다른 난이도까지 사라지던 것.
- 곡 목록의 최고 BPM이 첫 BPM으로만 나오던 것.

### 변경
- 게임이 업데이트돼 훅 하나가 안 맞아도 나머지 기능은 그대로 돌아간다. 다만 기록 차단을 걸 수 없으면 커스텀 곡을 포함해 모드 전체가 꺼진다(커스텀 기록이 서버로 올라가는 것을 막기 위함).
- 채보가 4개를 넘는 폴더는 앞의 4개만 쓴다는 것을 로그에 남긴다.
- 안쪽 코드를 역할별 파일로 나눴다(채보 읽기 202줄 함수, 설정 읽기 116줄 함수, 플레이 훅 701줄 파일).

### 검증
- 단위 테스트 57개 통과. 정지·갈래·새 롱노트 표기가 없는 채보 2만 개와 설정 파일 6만 개를 무작위로 만들어 옛 코드와 대조해 결과가 같음을 확인(같은 자리에 변속이 둘인 채보만 적힌 순서를 따르도록 바뀜).

## [1.6.1] - 2027-01-02

### 수정
- `CustomMarathon.OnResultShown`에서 비커스텀 트랙이나 `null` 결과 화면일 때도 마라톤 상태가 정리되지 않던 버그와 중복 조건식 수정. `IsStillPlayable`이 첫 채보뿐 아니라 존재하는 채보 파일 중 하나라도 있으면 통과하도록 보완.
- `CustomJackets`에서 이미지 디코딩 또는 `Sprite.Create` 실패 시 `Texture2D`가 파괴되지 않던 누수 수정.
- `CustomAudioManager.SetBgmPaused` 호출 시 같은 프레임의 오디오 상태 캐시가 갱신되지 않던 문제 수정 및 `LoadBgm`에서 `getLength` 반환 코드 확인.
- `IngameLogic.AddInput` 예외 발생 시에도 `_currentInputMs`가 남지 않도록 `Postfix`를 `Finalizer`로 교체.
- `NoteEffects.PanelUpdate_Postfix`에서 `note.Rect == null` 방어 코드 추가.

### 정리 / 내부 구조 개선
- 701줄 `CustomGameplayPatches.cs`를 `CustomGameplayPatches.cs`(407줄), `CustomAudioPatches.cs`(248줄), `CustomGuardAndMarathonPatches.cs`(80줄)로 분할(37개 Harmony 패치 동일 보존).
- `ChartParsers.cs` 미사용 변수, `HwaScanner.cs` 미사용 `using`, `CustomSongListPatches.cs` 중복 대입 제거.
- `CustomNoteSkin.cs` / `KeyViewer.cs` 반복 배열 할당 제거 및 `CustomNoteSkin`의 `Sprite.Create` 실패 시 텍스처 정리.
- `CustomTrackRegistry.cs` 맵 ID/키 생성 로직을 `MakeMapId` / `MakeMapKey` 헬퍼로 통합.
- `.gitignore`에 `__pycache__/`, `*.pyc` 추가.

### 검증
- Release 빌드 경고 0 / 오류 0 (`KalpaCustomChartMod.csproj`, `KalpaSelfTest.csproj`), `drive.py` 구문 검사 통과.
- 순수 단위 테스트 47/47 통과(`EdgeCaseTests.cs` 14건 추가, `[Collection("ModConfig")]`으로 병렬 상태 경합 제거). **인게임 실기 미확인.**

## [1.6.0] - 2027-01-01

### 제거
- 시네마 감상 모드(`CinemaMode`, `CinemaGearOpacity`). 배경 영상(`EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop`)은 그대로 쓸 수 있다.

### 변경
- 설정 템플릿을 v6으로 올렸다. 옛 `config.txt`는 게임을 켤 때 위 두 항목이 빠진 새 파일로 바뀌고, 나머지 값은 그대로 남는다. 이전 파일은 `config.txt.bak`에 보관된다.

### 검증
- 단위 테스트 33/33 통과. 감상 모드를 켜 둔 옛 설정 파일로 게임을 켜서 두 항목만 빠지고 나머지 39개 값이 그대로인 것과, 영상 있는 곡·없는 곡에서 기어·체력 막대·점수가 정상으로 나오는 것을 확인했다(자동 연주).

## [1.5.2] - 2027-01-01

### 수정
- 시네마 감상 모드(`CinemaMode=1`)에서 기어·노트·콤보·판정 글자·진행 막대가 숨겨지지 않던 것. 시작 로그에 `CinemaMode UI apply failed`가 남던 오류도 사라진다. 이제 `CinemaGearOpacity`가 기어와 노트, 콤보·판정 글자에 함께 듣는다(0.0이면 완전히 숨김).
- 감상 모드에서 영상이 있는 곡은 영상 가운데를 가리던 달 모양 장식도 숨긴다. 영상이 없는 곡에서는 배경의 일부라 그대로 둔다.
- 영상이 있는 곡을 보통 플레이로 칠 때 영상이 바깥 틀·체력 막대·점수·정확도·판정 수를 덮어 안 보이던 것. 이제 영상이 그 뒤에 나온다.

### 검증
- 단위 테스트 33/33 통과. 게임에서 영상 있는 곡과 없는 곡을 완전 숨김(0.0)·반투명(0.5)·감상 모드 끔으로 각각 시작해 화면으로 확인했고, 일시정지·재개 뒤에도 유지된다.

## [1.5.1] - 2026-12-29

첫 GitHub 릴리즈.

### 추가
- 플레이를 시작할 때마다 게임의 사운드 설정값(볼륨 다섯 가지, 백그라운드 재생, 플레이 효과음, 버퍼)을 로그에 `[SoundSettings]`로 남긴다. 추천값과 다르면 어느 항목을 얼마로 바꾸면 되는지도 적는다. 화면에는 나오지 않고 게임 설정도 바꾸지 않는다.

### 변경
- 고스트·멀티 플레이에서는 `AutoPlay`(와 `CinemaMode`의 자동 플레이)를 켜 두어도 자동으로 꺼진다. v1.3.5부터 모드가 켜지 않던 것을, 이제 이 두 장면에서는 끈 값으로 직접 고정하고 어느 장면인지 로그에 남긴다. 일반 플레이로 돌아오면 다시 적용된다.

### 검증
- 단위 테스트 33/33 통과, 모드가 쓰는 게임 타입·함수 1,043개가 빌드 27654747의 인터롭에 모두 있음을 확인. 사운드 설정값 읽기는 게임 로그로 확인. **고스트·멀티 플레이는 실기 미확인.**

### 참고
- 1.4.0(플레이 음악 음량 dB 조절)과 1.5.0(사운드 설정값 화면 표시)은 만든 날 되돌리거나 바꾼 버전이라 배포하지 않았다.

## [1.3.5] - 2026-12-28

### 변경
- `AutoPlay`(와 `CinemaMode`의 자동 플레이)도 일반 플레이(`SceneGamePlay`)에서만 듣는다. 고스트·멀티 플레이·연습·튜토리얼에서는 무시하고 로그에 남긴다. 고스트·멀티는 기록 차단을 거치지 않아 자동 플레이 결과가 서버로 올라갈 수 있었다.

### 검증
- 단위 테스트 26/26 통과, 패치 클래스 110개 생성 오류 0건. **실기 미확인.**

## [1.3.4] - 2026-12-28

### 수정
- 판정바가 움직이지 않고 `AllPerfect`가 듣지 않던 것(공식 곡 포함). 게임 업데이트로 `IngameLogic.Hit`이 호출부에 합쳐져(인라인) 패치가 오류 없이 한 번도 불리지 않았다. 판정바는 판정 이벤트에서, `AllPerfect`는 판정 범위를 넓히는 방식으로 바꿨다.
- 키뷰어가 같은 프레임에 키를 둘 이상 누르거나 뗄 때 놓쳐, 켜진 채 남거나 켜지지 않던 것. 자동 플레이 때도 켜진다.
- 커스텀 곡에서 일시정지를 풀면 음악이 3초 먼저 나오고 채보가 건너뛰던 것. 되감기가 끝난 뒤 게임이 음악을 다시 트는 순간에 맞춰 튼다.
- 커스텀 곡에서 게임 오버가 돼도 음악이 계속 나오던 것.
- 일시정지·게임 오버 화면 위에 판정바와 키뷰어가 겹쳐 보이던 것.

### 변경
- `AllPerfect`는 일반 플레이(`SceneGamePlay`)에서만 듣는다. 고스트·멀티 플레이는 기록 차단을 거치지 않고 결과를 서버로 보낸다.

### 검증
- 단위 테스트 26/26 통과, 패치 클래스 110개 생성 오류 0건, 새로 건 함수가 실제로 불리는 자리인지 `GameAssembly.dll`에서 확인. **실기 미확인.**

## [1.3.3] - 2026-12-28

### 수정
- 12월 25일 게임 업데이트(빌드 27654747)에서 곡 목록 자켓 패치가 `TypeLoadException`으로 빠지던 것. 컴파일러가 번호를 붙이는 코루틴 클래스(`_LoadTrackThumbnailAsync_d__53` → `d__51`)를 이름 앞부분으로 찾아, 번호가 또 바뀌어도 깨지지 않는다.

### 검증
- 단위 테스트 26/26 통과. 게임 없이 새 인터롭으로 모든 패치 클래스를 읽어 오류 0건(1.3.2는 같은 점검에서 같은 오류 재현). **실기 미확인.**

## [1.3.2] - 2026-12-19

### 수정
- 12월 14일 게임 업데이트(빌드 27370358)에서 `playTime`이 float에서 double로 바뀌어 커스텀 곡의 음악·노트 시간 맞추기가 매 프레임 실패하던 것. 이제 공식을 따로 계산하지 않고 게임의 `SetPlayTimeFromAudioSync`를 그대로 쓴다.
- `NoteSpeedChaos`·`NoteSway`를 켜면 노트가 레인 밖으로 날아가던 것. 유니티가 반올림해 돌려준 좌표를 게임이 새로 쓴 값으로 잘못 봐 매 프레임 배율을 또 곱했다.

### 추가
- 실기 점검 도구 `tools/selftest`(배포하지 않음).

### 알려진 문제
- 커스텀 곡에서 일시정지를 풀면 되감은 3초가 끝날 때 채보가 3초 앞으로 건너뛴다.

### 검증
- 실기(게임 2.0.55, 자동 플레이, Discotic Night 앞부분): 오류 0건, 음악·노트 시간차 중앙값 0.6ms, 속도 배율 0.62~1.80으로 노트마다 일정, 흔들림 최대 20px에 판정 때 1px 미만, Hidden 40·Sudden 20은 높이 40~80%만 보임.
- 실기 미확인: 누르고 있는 롱노트, 페이드 인/아웃, 레인별 카오스, 마라톤, 노트 스킨.

## [1.3.1] - 2026-12-19
### Fixed
- **속도 카오스(`NoteSpeedChaos`)를 켜면 노트가 제때 내려오지 않던 문제:** 곡 시작부터의 절대 위치에 배율을 곱하던 것을, 매 프레임 판정선까지의 실제 거리에 곱합니다. 배율이 달라도 모든 노트가 제 시각에 판정선에 닿고, 롱노트는 길이도 같은 배율로 바뀌어 꼬리까지 제때 도착합니다. 판정선을 지나간 노트는 원래 속도로 빠져나갑니다.
- 1배보다 느린 노트가 레인 중간에서 갑자기 나타나지 않도록, 가장 느린 배율에 맞춰 노트를 더 일찍 꺼냅니다.
- **노트 흔들림(`NoteSway`)이 멈춰 있던 문제:** 노트 상태가 바뀔 때만 계산하던 것을 매 프레임 계산합니다. 일시정지하면 흔들림도 멈춥니다.
- 속도 카오스와 서든·히든·페이드를 함께 켜도 가려지는 위치가 어긋나지 않습니다.

### 검증
- 단위 테스트 26/26 통과, Release 빌드 경고 0 / 오류 0. **인게임 실기는 아직 확인하지 않았습니다.**

## [1.3.0] - 2026-12-14
### Added
- **커스텀 곡 마라톤 (`CustomMarathon.cs`, `ModConfig` v4):**
  - 커스텀 곡 시작 시 나머지 커스텀 곡을 무작위 순서로 대기열에 넣고, 결과창(`ScenePlayResult`)에서 목록으로 나갈 때(또는 `CustomMarathonAutoNext` 초 경과 시) `SceneManager.SceneTo<SceneGamePlay>`로 다음 곡을 바로 시작.
  - 결과창 상단 `Overlay` 배너(진행률·다음 곡·카운트다운) 표시 및 `Esc` 키 중단 지원.
- **커스텀 노트 스킨 (`CustomNoteSkin.cs`):**
  - `{GameDir}\CustomNotes\` 폴더의 PNG(`Note`/`Short`/`Odd`/`Even`/`Hold`/`Body`/`Tail` 및 Sixtar Gate 호환 `Blue`/`Red` 등)를 스캔해 `ControlIngameNote.Setup` 시점에 각 노트 페이지(`PageShortNote`, `PageShortNoteMiss`, `PageLongNote`, `PageLongNotePress`, `PageLongNoteMiss`)의 `Image` 스프라이트 교체.

### Changed
- 4K·5K 채보를 나눠서 실제로 있는 쪽만 곡 목록에 넣고, 일시정지하면 커스텀 음원과 배경 영상도 함께 멈춥니다.

### Fixed (2026-12-19)
- **서든·히든·페이드 인·페이드 아웃이 제대로 걸리지 않던 문제 (`NoteEffects.cs`, `NoteCoverMath.cs`):** 곡 시작부터의 절대 위치로 계산하던 것을, 매 프레임 판정선까지의 실제 거리로 계산합니다. 누르고 있는 롱노트는 히든·페이드 아웃을 꼬리 위치로 재서 누르는 내내 사라지지 않습니다.

### 검증
- 단위 테스트 17/17 통과, Release 빌드 경고 0 / 오류 0. **인게임 실기는 아직 확인하지 않았습니다**(2026-12-14 게임 업데이트 이후 모드를 켠 적이 없음).

## [1.2.0] - 2026-12-14
### Added
- **기존 커스텀 차트 레포(Sixtar Gate / PIU RISE / DEFLATE) 통합 표준 설정 규격 (`ConfigVersion=3`):**
  - `ModConfigParser`에 색상 파서(`#RRGGBB`, `#RRGGBBAA`, `R,G,B,A`, 한글/영문 색 이름) 및 부팅 시 도전 토글(`Sudden`/`Hidden`/`FadeIn`/`FadeOut`) 자동 초기화(`ResetChallengeLines`) 추가.
- **실시간 판정바 (`Overlay.cs`, `JudgmentBar.cs`, `ShapeMask.cs`, `PlayState.cs`):**
  - IMGUI 스트립에 영향받지 않는 풀링 uGUI ScreenSpaceOverlay 캔버스.
  - 세로/가로(`JudgmentBarVertical`), 모양 0=사각/1=알약/2=다이아몬드(`JudgmentBarShape`, `JudgmentBarRangeShape`), 위치 `Left`/`Right`/`Center`(`JudgmentBarSide`), FAST/SLOW 실시간 오차(ms) 표시.
- **실시간 키뷰어 (`KeyViewer.cs`, `KeyLabel.cs`):**
  - 4K/5K 자동 대응, InputSystem 키 바인딩 자동 읽기, 일반/누름/5K 가운데 키 색상 커스터마이징.
- **노트 시각 효과 (`NoteEffects.cs`, `NoteCoverMath.cs`):**
  - `Sudden`, `Hidden`, `LaneCoverSoftness`, `FadeIn`(`Start`/`Length`), `FadeOut`(`Start`/`Length`), `NoteSway`(`Amplitude`/`Speed`/`Damping`/`DampingTime`), `NoteSpeedChaos`(`Min`/`Max`/`PerLane`).
- 단위 테스트 2종 추가(총 10/10 통과).

## [1.1.0] - 2026-12-14
### Added
- **설정 파일 상세화 및 불리언 확장 (`ModConfigParser`, `ModConfig` v2):**
  - 한국어 상세 설명 주석·섹션 구분이 포함된 `SaveCustomKey\config.txt` 템플릿 및 `ConfigVersion=2` 자동 마이그레이션(기존 값 보존 + `.bak` 백업).
  - 불리언 파서 확장: 참(`1/true/t/on/yes/y/enable/enabled/켜짐/켜기/사용/활성화/참/트루`), 거짓(`0/false/f/off/no/n/disable/disabled/꺼짐/끄기/미사용/비활성화/거짓/폴스`) 및 인라인 주석(`#`, `//`) 지원.
- **시네마 / BGA 배경 영상 및 시네마 감상 모드 (`HwaScanner`, `CustomCinema`, `CustomGameplayPatches`):**
  - `hwa\<곡 폴더>\` 내 `.mp4`/`.webm`/`.mov`/`.m4v` 영상 자동 스캔(`cinema`/`bga`/`video`/`mv`/`pv`/`bg`/`movie` 이름 우선).
  - 인게임 `RectViewportBack`에 풀스크린 `VideoPlayer` + `RenderTexture` + `RawImage` 재생기 부착(오디오 싱크 드리프트 보정, 일시정지/재개/정리, `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop`).
  - 시네마 감상 모드(`CinemaMode`, `CinemaGearOpacity`): 자동 오토플레이 + HP바/상단 텍스트 UI 숨김 + 기어 불투명도 조절 + Save Guard 강제 활성화.
- **AllPerfect 판정 훅 연결 (`IngameLogic.Hit`):** `AllPerfect` 활성화 시 `gradeConfigs` 중 최고 배율(`ScoreMultiply`) 등급으로 판정 오버라이드.
- 단위 테스트 4종 추가(총 8/8 통과).

## [1.0.1] - 2026-12-14
### Fixed
- CUSTOM 탭을 골라도 원곡 전체(ALL)가 나오던 문제: 탭 키를 팩 `PackItemKey`(`CUSTOM_PACK`)와 맞춰 게임의 `ALL` 강제 복귀를 막음. 탭은 목록 맨 뒤(FAVORITES 앞)로 이동.

## [1.0.0] - 2026-12-14
### Added
- `{GameDir}\hwa\` 커스텀 곡 스캐너(`HwaScanner`), 다국어 `info.txt` 파서(`TrackInfoParser`), 샘플 5K 데모 곡 자동 생성.
- `{GameDir}\SaveCustomKey\config.txt` 설정 핫리로드(`ModConfig`: `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs`, `DebugLog`).
- 네이티브 곡 목록 주입(`User.Packs`, `User.Tracks`, `User.Maps`, `GetTrackUnlock`, `PlayListHelper`), 커스텀 자켓(`TrackCoverManager`, `LoadAssetTrackCover`), 커스텀 프리뷰(`SoundManager.PlayPreviewSound`).
- JSON + BMS/BME/BML 틱 기반 파서(`ChartParsers`) 및 실측 규격 `PatternMapBuilder`(`SET_BPM` milli-BPM, 롱노트 `durationMs`).
- `WebRequest.Send`(`ApiDownloadTrackMapBinary`) 로컬 바이너리 공급, FMOD Core System 커스텀 BGM(`ACCURATETIME`) 및 타임라인 동기화, Save Guard(`IsCanSendApiPlayEnd`, `IsCanSavePlayRecord`).
- 게임 DLL 없이 실행되는 순수 단위 테스트 프로젝트(`tests/KalpaCustomChartMod.Tests`, 4/4 통과).
