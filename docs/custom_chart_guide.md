[한국어](../docs/custom_chart_guide.md) · [English](../docs-en/custom_chart_guide.md) · [日本語](../docs-ja/custom_chart_guide.md) · [简体中文](../docs-zh-CN/custom_chart_guide.md)

# KALPA Custom Chart Mod v1.8.1 사용 가이드

## 1. 기본 사용법

1. `{GameDir}\hwa\` 아래에 곡 폴더를 만들고 채보(`.bms`/`.bme`/`.bml`/`.json`), 음원(`.ogg`/`.mp3`/`.wav`/`.flac`), 자켓(`.png`/`.jpg`), 선택 사항으로 배경 영상(`.mp4`/`.webm`/`.mov`/`.m4v`)과 `info.txt`를 넣습니다.
2. 게임을 실행하고 곡 선택 화면(`ScenePlayList`)의 맨 뒤 **`CUSTOM`** 탭을 선택합니다.
3. 4K / 5K 모드와 난이도를 골라 일반 곡과 똑같이 플레이합니다.
4. 커스텀 곡 플레이 중이거나 `BlockSave=1` / `AutoPlay=1` / `AllPerfect=1`일 때는 `IsCanSendApiPlayEnd()`와 `IsCanSavePlayRecord()`가 자동 차단되어 공식 기록·랭킹에 영향을 주지 않습니다.

---

## 2. 곡 폴더 구성 (`{GameDir}\hwa\<곡폴더>\`)

```text
hwa/
  Discotic Night/
    info.txt
    hwa2.bms
    music.ogg
    Thumbnail.png
    cinema.mp4       # (선택) 시네마 / BGA 배경 영상
```

### A. 메타데이터 (`info.txt` / `trackinfo.txt`)
- 반각 콜론(`:`)과 전각 콜론(`：`), 한·영·일·중 키를 모두 지원합니다.
- `STARGAZER` 스타일의 `cosmic = 8`, `stellar = 8`, `void = 8` 난이도 줄도 자동 인식합니다.

```text
곡 제목 : Discotic Night
아티스트 : 화영왕
난이도 : 8, 12, 16
```

### B. BMS / BME / BML 포맷 (`*.bms`, `*.bme`, `*.bml`)
- 틱 기반 공식(`time = tick * 240 / bpm`)으로 `#BPM`, `#BPMxx`, `02`(마디 길이 배율), `03`/`08`(변속), `09`(`#STOPxx` 정지)를 계산합니다.
- 일반 2자리 BMS와 3자리 `hwa2.bms` 포맷을 모두 지원합니다. 글자는 UTF-8, 한국어(949), 일본어(932), 중국어(936·950) 중에서 자동으로 알아봅니다.
- 롱노트는 네 가지로 적을 수 있습니다: 키음 이름(`hold 시작.wav`/`hold 끝.wav`, `홀드 시작`/`홀드 끝`, `Hold`/`Hold end`, `long start`/`long end`), 롱노트 채널(`51`~`59`), `#LNOBJ`, 이름이 없는 3자리 채보의 `002`/`003`. 끝이 없는 롱노트는 단노트가 됩니다.
- `#RANDOM`·`#SWITCH` 갈래가 있으면 늘 같은 하나만 읽습니다.
- 곡 음원을 BGM 채널(`01`·`21`)에서 0초보다 뒤에 놓았으면 그만큼 노트를 당겨 맞춥니다.
- 한 폴더에서 이름순으로 앞의 채보 4개까지 씁니다.

### C. JSON 포맷 (`*.kalpa.json`, `*.json`)
```json
{
  "Title": "My Custom Song",
  "Artist": "Composer",
  "Charter": "화영왕",
  "Audio": "music.ogg",
  "Bpm": 140.0,
  "OffsetMs": 0,
  "Lanes": 5,
  "Level": 12,
  "BpmChanges": [
    { "TimeMs": 0, "Bpm": 140.0, "Beat": 4 }
  ],
  "SpeedChanges": [
    { "TimeMs": 10000, "Speed": 1.25 }
  ],
  "Notes": [
    { "TimeMs": 2000, "Lane": 0, "DurationMs": 0 },
    { "TimeMs": 2500, "Lane": 2, "DurationMs": 500 }
  ]
}
```

### D. 시네마 / BGA 배경 영상 (선택)
- 지원 확장자: `.mp4`, `.webm`, `.mov`, `.m4v`
- 선택 우선순위: `cinema`, `bga`, `video`, `mv`, `pv`, `bg`, `movie` 이름 우선 → 이름에 해당 키워드 포함 → 폴더 내 가장 큰 영상 파일.
- 영상 자체 오디오는 자동 음소거되며, FMOD BGM 타임라인과 250ms 이상 어긋나면 자동 동기화됩니다.
- 커스텀 영상이 로드될 때는 공용 비주얼 테마의 `BACKGROUND` 파츠 로딩을 건너뛰어 배경 충돌과 불필요한 메모리 사용을 방지합니다.

---

## 3. 설정 파일 (`{GameDir}\SaveCustomKey\config.txt`)

- 저장하면 게임을 끄지 않아도 다음 곡 진입 시 자동 반영됩니다.
- 구버전 `config.txt`는 실행 시 `config.txt.bak`으로 백업된 뒤 기존 값을 유지한 채 최신 템플릿(`ConfigVersion=7`)으로 자동 마이그레이션됩니다.
- **확장 불리언 지원:**
  - 참: `1`, `true`, `t`, `on`, `yes`, `y`, `enable`, `enabled`, `켜짐`, `켜기`, `사용`, `활성화`, `참`, `트루`
  - 거짓: `0`, `false`, `f`, `off`, `no`, `n`, `disable`, `disabled`, `꺼짐`, `끄기`, `미사용`, `비활성화`, `거짓`, `폴스`
- **색상 형식 지원 (키뷰어):** `#RRGGBB`, `#RRGGBBAA`, `R,G,B,A`(0~1 또는 0~255), 색 이름(`시안`, `마젠타`, `노랑`, `빨강`, `파랑`, `초록`, `흰색`, `검정`, `주황`, `보라`, `분홍`, `하늘`, `민트`).

### 주요 설정 항목
- **`[플레이]`**: `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs`
- **`[판정바]`**: `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape`(0=사각, 1=알약, 2=다이아몬드), `JudgmentBarRangeShape`(-1=따라감), `JudgmentBarSide`(`Left`/`Right`/`Center`)
- **`[키뷰어]`**: `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor`(5K 가운데 레인)
- **`[노트 흔들림]`**: `NoteSway`, `NoteSwayAmplitude`, `NoteSwaySpeed`, `NoteSwayDamping`, `NoteSwayDampingTime`
- **`[노트 속도 카오스]`**: `NoteSpeedChaos`, `NoteSpeedChaosMin`, `NoteSpeedChaosMax`, `NoteSpeedChaosPerLane`
- **`[서든 / 히든 / 페이드]`**: `Sudden`, `Hidden`, `LaneCoverSoftness`, `FadeIn`(`Start`/`Length`), `FadeOut`(`Start`/`Length`)  
  *(게임 재실행 시 `Sudden`/`Hidden`/`FadeIn`/`FadeOut`은 안전을 위해 자동으로 `0`으로 초기화됩니다.)*
- **`[시네마 / BGA]`**: `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop`
- **`[진단]`**: `DebugLog`, `SmokeTest`
