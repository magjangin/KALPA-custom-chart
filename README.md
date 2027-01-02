[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# KALPA: Cosmic Symphony Custom Chart Mod

Unity 6 IL2CPP (`MelonLoader 0.7.5`) 기반 **KALPA: Cosmic Symphony** 커스텀 차트 로더 & 플레이 보조 모드입니다.  
기존 리듬게임 커스텀 차트 모드(`Sixtar Gate: STARTRAIL`, `PIU RISE`, `DEFLATE`)와 동일한 `{GameDir}\hwa\` 곡 폴더 구조 및 `{GameDir}\SaveCustomKey\config.txt` 통합 설정 규격을 사용합니다.

## 주요 기능

- **네이티브 곡 선택 목록 (`CUSTOM` 탭):** `{GameDir}\hwa\`의 커스텀 곡을 게임 내 `ScenePlayList`의 `CUSTOM` 탭(4K / 5K 지원)에 직접 주입
- **자켓 & 프리뷰 음원:** 곡 폴더의 `cover.png`/`jacket.png`/`Thumbnail.png`/`*.png`/`*.jpg` 자동 로드, `preview.*`(없으면 본곡) FMOD 프리뷰 재생
- **BMS / BME / BML + JSON 듀얼 파서:** 틱 기반 공식(`time = tick * 240 / bpm`)으로 `#BPM`/`#BPMxx`/`#002`/`#003`/`#008` 변속, 3자리 `hwa2.bms`, 4K/5K 탭·롱노트 지원
- **FMOD Core System 커스텀 BGM & 정밀 싱크:** `.ogg`/`.mp3`/`.wav`/`.flac` RAM 선(先) 디코딩(`CREATESAMPLE`) + 프레임 캐시로 플레이 중 디스크 I/O·스트림 락 병목 제거
- **실시간 판정바 (`JudgmentBar`):** 풀링 기반 uGUI 오버레이로 세로/가로, 모양(사각·알약·다이아몬드), 위치(`Left`/`Right`/`Center`), FAST/SLOW 오차(ms) 실시간 표시
- **실시간 4K / 5K 키뷰어 (`KeyViewer`):** 4K/5K 자동 대응, InputSystem 키 바인딩 자동 표시, 일반/누름/5K 가운데 키 색상 커스터마이징
- **노트 챌린지 효과 (`NoteEffects`):** `Sudden`, `Hidden`, `FadeIn`, `FadeOut`, `NoteSway`, `NoteSpeedChaos` 지원 (효과 OFF 시 동적 언패치로 오버헤드 0%)
- **시네마 / BGA 배경 영상 (`CustomCinema`):** 곡 폴더의 `.mp4`/`.webm`/`.mov`/`.m4v`를 인게임 배경 레이어로 재생 + 오디오 싱크 보정. 체력 막대와 점수는 영상 위에 그대로 보이며, `CinemaOpacity`로 영상을 어둡게 할 수 있음
- **커스텀 노트 스킨 (`CustomNoteSkin`):** `{GameDir}\CustomNotes\` 폴더의 PNG(`Note`/`Short`/`Odd`/`Even`/`Hold`/`Body`/`Tail` 등)로 인게임 노트 스프라이트 교체
- **커스텀 곡 마라톤 (`CustomMarathon`):** 커스텀 곡 시작 시 나머지 커스텀 곡을 무작위 대기열로 구성해 결과창에서 연속 플레이(`CustomMarathonAutoNext` 자동 전환 및 `Esc` 중단 지원)
- **플레이 보조 & Save Guard:** `AutoPlay`, `AllPerfect` 지원 및 커스텀 곡 / 보조 모드 사용 시 공식 기록 저장·서버 업로드(`IsCanSendApiPlayEnd`, `IsCanSavePlayRecord`) 자동 차단

## 설치 방법

1. 게임 폴더에 **MelonLoader 0.7.5** (`net6` 런타임)을 설치하고 게임을 1회 실행해 `MelonLoader\Il2CppAssemblies\`를 생성합니다.
2. [릴리즈](https://github.com/magjangin/KALPA-custom-chart/releases/latest)에서 받은(또는 직접 빌드한) `KalpaCustomChartMod.dll`을 `{GameDir}\Mods\`에 넣습니다.
3. 게임을 실행하면 `{GameDir}\hwa\`와 `{GameDir}\SaveCustomKey\config.txt`가 자동 생성됩니다.

## 추천 사운드 설정

게임의 **Settings → SOUND**에서 아래처럼 맞추는 것을 추천합니다. 음악이 너무 크거나 소리가 이상하게 들리면 모드 설정을 바꾸기 전에 이 값부터 맞춰 보세요.

| 항목 | 추천값 |
| :--- | :--- |
| 마스터 볼륨 | 50 |
| 시스템 BGM 볼륨 | 50 |
| 시스템 효과음 볼륨 | 50 |
| 플레이 BGM 볼륨 | 50 |
| 백그라운드 사운드 재생 | ON |
| 플레이 효과음 | ON |
| 플레이 효과음 볼륨 | 50 |
| 사운드 버퍼 | (보통) 512 |

`사운드 장치`는 실제로 쓰는 스피커나 헤드폰을 고르면 됩니다. 플레이 중 음악만 조절하고 싶으면 `플레이 BGM 볼륨`을, 타격음만 조절하고 싶으면 `플레이 효과음 볼륨`을 움직이세요.

플레이를 시작할 때마다 모드가 지금 설정값을 로그(MelonLoader 콘솔 창과 `MelonLoader\Latest.log`)에 `[SoundSettings]`로 남기고, 추천값과 다르면 어느 항목을 얼마로 바꾸면 되는지도 적습니다. 화면에는 아무것도 나오지 않고 게임 설정도 바꾸지 않습니다.

## 커스텀 곡 폴더 구조 (`{GameDir}\hwa\<곡폴더>\`)

```text
hwa/
  MyCustomSong/
    info.txt          # 곡 제목 / 아티스트 / 난이도 (한·영·일·중 키 지원, 생략 시 BMS/폴더명 폴백)
    chart.bms         # .bms / .bme / .bml / .kalpa.json / .json (최대 4개 난이도 슬롯)
    music.ogg         # .ogg / .mp3 / .wav / .flac
    preview.ogg       # (선택) 곡 선택 프리뷰 전용 음원
    cover.png         # (선택) 자켓 이미지 (cover / jacket / thumbnail 우선)
    cinema.mp4        # (선택) 배경 영상 (.mp4 / .webm / .mov / .m4v)
```

## 설정 파일 (`{GameDir}\SaveCustomKey\config.txt`)

게임을 재시작하지 않아도 저장 후 다음 곡 진입 시 자동 핫리로드됩니다.  
켜기/끄기(불리언) 값은 `1/0`, `true/false`, `on/off`, `yes/no`, `enable/disable`, `켜짐/꺼짐`, `사용/미사용`, `참/거짓` 등을 모두 지원하며, 값 뒤에 `#` 또는 `//` 인라인 주석도 쓸 수 있습니다.

| 섹션 | 주요 키 | 기본값 | 설명 |
| :--- | :--- | :--- | :--- |
| `[플레이]` | `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs` | `0`, `0`, `1`, `0` | 오토플레이, 올퍼펙트(둘 다 고스트·멀티 플레이에서는 자동으로 꺼짐), 기록 저장 차단, 오디오 오프셋(ms) |
| `[판정바]` | `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape`, `JudgmentBarSide` | `1`, `1`, `0`, `Center` | 실시간 판정바 표시·방향·모양(0~2)·위치 |
| `[키뷰어]` | `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor` | `1`, `#26BFD9D9`, `#141414A6`, `#FF4081E6` | 4K/5K 실시간 키뷰어 및 색상 |
| `[노트 효과]` | `NoteSway`, `NoteSpeedChaos`, `Sudden`, `Hidden`, `FadeIn`, `FadeOut` | `0` | 노트 흔들림·속도 카오스·서든·히든·페이드 (`Sudden`/`Hidden`/`FadeIn`/`FadeOut`은 게임 재실행 시 자동 0 초기화) |
| `[시네마 / BGA]` | `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop` | `1`, `1.0`, `0`, `0` | 커스텀 배경 영상 재생 |
| `[커스텀 노트 스킨]` | `CustomNotes` | `1` | `{GameDir}\CustomNotes\` PNG 노트 스킨 적용 |
| `[커스텀 곡 마라톤]` | `CustomMarathon`, `CustomMarathonAutoNext` | `0`, `0` | 커스텀 곡 연속 플레이 및 결과창 자동 전환 시간(초) |
| `[진단]` | `DebugLog` | `0` | MelonLoader 상세 디버그 로그 출력 |
| `[진단]` | `SmokeTest` | `0` | 무인 점검. `1`로 두고 게임을 켜면 소리 없이 커스텀 곡 하나를 자동 연주하고 로그에 `[SmokeTest] PASS`/`FAIL`을 남김(기록은 저장되지 않음) |

## 빌드 및 단위 테스트

```powershell
# 모드 빌드 + $(GameDir)\Mods\KalpaCustomChartMod.dll 자동 배포
# (게임 경로가 다르면 -p:GameDir="경로" 또는 환경 변수 KALPA_GAME_DIR 지정, 배포 생략은 -p:SkipDeploy=true)
dotnet build mod/KalpaCustomChartMod.csproj -c Release

# 순수 모듈 단위 테스트 (게임 DLL 불필요, 100/100 통과)
dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release
```

## 문서

- [커스텀 차트 & 설정 상세 가이드](docs/custom_chart_guide.md)
- [후킹 파이프라인 & 아키텍처](docs/hooks.md)
- [변경 이력 (CHANGELOG)](CHANGELOG.md)

## 주의사항

- 이 모드는 **정당하게 소유한 로컬 PC 사본에서의 개인 커스텀 차트 플레이·테스트 목적**으로 제작되었습니다.
- 게임 원본 에셋·바이너리·디컴파일 덤프는 저장소에 포함하지 않으며, 커스텀 곡 및 보조 기능 사용 시 온라인 기록 업로드와 로컬 베스트 덮어쓰기를 차단합니다.
