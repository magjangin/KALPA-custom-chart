[한국어](../docs/custom_chart_guide.md) · [English](../docs-en/custom_chart_guide.md) · [日本語](../docs-ja/custom_chart_guide.md) · [简体中文](../docs-zh-CN/custom_chart_guide.md)

> This is a translation of the Korean document.

# KALPA Custom Chart Mod v1.8.0 User Guide

## 1. Basic Usage

1. Create a song folder under `{GameDir}\hwa\` and place your chart (`.bms`/`.bme`/`.bml`/`.json`), audio (`.ogg`/`.mp3`/`.wav`/`.flac`), jacket (`.png`/`.jpg`), optional background video (`.mp4`/`.webm`/`.mov`/`.m4v`), and `info.txt`.
2. Launch the game and select the **`CUSTOM`** tab at the far end of the song selection screen (`ScenePlayList`).
3. Choose 4K / 5K mode and difficulty and play just like an official track.
4. When playing a custom song, or when `BlockSave=1` / `AutoPlay=1` / `AllPerfect=1` is enabled, `IsCanSendApiPlayEnd()` and `IsCanSavePlayRecord()` are automatically blocked so official records and rankings are never affected.

---

## 2. Song Folder Layout (`{GameDir}\hwa\<song_folder>\`)

```text
hwa/
  Discotic Night/
    info.txt
    hwa2.bms
    music.ogg
    Thumbnail.png
    cinema.mp4       # (Optional) Cinema / BGA background video
```

### A. Metadata (`info.txt` / `trackinfo.txt`)
- Supports both half-width colons (`:`) and full-width colons (`：`), as well as Korean, English, Japanese, and Chinese keys.
- Also automatically recognizes `STARGAZER`-style difficulty lines (`cosmic = 8`, `stellar = 8`, `void = 8`).

```text
곡 제목 : Discotic Night
아티스트 : 화영왕
난이도 : 8, 12, 16
```

### B. BMS / BME / BML Format (`*.bms`, `*.bme`, `*.bml`)
- Timing is tick based (`time = tick * 240 / bpm`) and covers `#BPM`, `#BPMxx`, `02` (measure length), `03`/`08` (tempo changes) and `09` (`#STOPxx` stops).
- Both 2-digit BMS and the 3-digit `hwa2.bms` format work. Text may be UTF-8, Korean (949), Japanese (932) or Chinese (936/950); the encoding is detected.
- Long notes can be written four ways: key sound names (`hold 시작.wav`/`hold 끝.wav`, `홀드 시작`/`홀드 끝`, `Hold`/`Hold end`, `long start`/`long end`), long note channels (`51`-`59`), `#LNOBJ`, or `002`/`003` in a 3-digit chart without such names. A long note without an end becomes a tap.
- With `#RANDOM`/`#SWITCH` branches, the same single branch is always read.
- If the chart places the song audio later than 0 s on a BGM channel (`01`/`21`), the notes are shifted to match.
- The first 4 charts of a folder, in name order, are used.

### C. JSON Format (`*.kalpa.json`, `*.json`)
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

### D. Cinema / BGA Background Video (Optional)
- Supported extensions: `.mp4`, `.webm`, `.mov`, `.m4v`
- Selection priority: exact names `cinema`, `bga`, `video`, `mv`, `pv`, `bg`, `movie` → filename containing those keywords → largest video file in the folder.
- The video's own audio track is automatically muted, and if it drifts by more than 250ms from the FMOD BGM timeline, it automatically resyncs.
- When a custom video is loaded, loading the shared visual theme's `BACKGROUND` parts is skipped to prevent background conflicts and unnecessary memory usage.

---

## 3. Configuration File (`{GameDir}\SaveCustomKey\config.txt`)

- Any saved changes automatically apply the next time you enter a song without restarting the game.
- Legacy `config.txt` files are backed up to `config.txt.bak` on launch and automatically migrated to the latest template (`ConfigVersion=7`) while preserving existing values.
- **Extended Boolean Support:**
  - True: `1`, `true`, `t`, `on`, `yes`, `y`, `enable`, `enabled`, `켜짐`, `켜기`, `사용`, `활성화`, `참`, `트루`
  - False: `0`, `false`, `f`, `off`, `no`, `n`, `disable`, `disabled`, `꺼짐`, `끄기`, `미사용`, `비활성화`, `거짓`, `폴스`
- **Supported Color Formats (Key Viewer):** `#RRGGBB`, `#RRGGBBAA`, `R,G,B,A` (0–1 or 0–255), Korean color names (`시안`, `마젠타`, `노랑`, `빨강`, `파랑`, `초록`, `흰색`, `검정`, `주황`, `보라`, `분홍`, `하늘`, `민트`).

### Key Configuration Sections
- **`[플레이]` (Play)**: `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs`
- **`[판정바]` (Judgment Bar)**: `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape` (0=rect, 1=pill, 2=diamond), `JudgmentBarRangeShape` (-1=follow), `JudgmentBarSide` (`Left`/`Right`/`Center`)
- **`[키뷰어]` (Key Viewer)**: `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor` (5K center lane)
- **`[노트 흔들림]` (Note Sway)**: `NoteSway`, `NoteSwayAmplitude`, `NoteSwaySpeed`, `NoteSwayDamping`, `NoteSwayDampingTime`
- **`[노트 속도 카오스]` (Note Speed Chaos)**: `NoteSpeedChaos`, `NoteSpeedChaosMin`, `NoteSpeedChaosMax`, `NoteSpeedChaosPerLane`
- **`[서든 / 히든 / 페이드]` (Sudden / Hidden / Fade)**: `Sudden`, `Hidden`, `LaneCoverSoftness`, `FadeIn` (`Start`/`Length`), `FadeOut` (`Start`/`Length`)  
  *(On game relaunch, `Sudden`/`Hidden`/`FadeIn`/`FadeOut` automatically reset to `0` for safety.)*
- **`[시네마 / BGA]` (Cinema / BGA)**: `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop`
- **`[진단]` (Diagnostics)**: `DebugLog`, `SmokeTest`
