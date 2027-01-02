[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README. (`CHANGELOG.md` is written in Korean.)

# KALPA: Cosmic Symphony Custom Chart Mod

A custom chart loader & play assist mod for **KALPA: Cosmic Symphony**, built on Unity 6 IL2CPP (`MelonLoader 0.7.3`).  
It uses the same `{GameDir}\hwa\` song folder structure and the same unified `{GameDir}\SaveCustomKey\config.txt` settings format as the existing rhythm game custom chart mods (`Sixtar Gate: STARTRAIL`, `PIU RISE`, `DEFLATE`).

## Features

- **Native song select list (`CUSTOM` tab):** Injects custom songs from `{GameDir}\hwa\` directly into the in-game `CUSTOM` tab of `ScenePlayList` (4K / 5K supported)
- **Jacket & preview audio:** Automatically loads `cover.png`/`jacket.png`/`Thumbnail.png`/`*.png`/`*.jpg` from the song folder, and plays `preview.*` (or the full song if absent) as an FMOD preview
- **BMS / BME / BML + JSON dual parser:** Tick-based formula (`time = tick * 240 / bpm`) with `#BPM`/`#BPMxx`/`#002`/`#003`/`#008` BPM changes, 3-digit `hwa2.bms`, and 4K/5K tap and long note support
- **Custom BGM & precise sync via FMOD Core System:** Pre-decodes `.ogg`/`.mp3`/`.wav`/`.flac` into RAM (`CREATESAMPLE`) + frame cache to eliminate disk I/O and stream lock bottlenecks during play
- **Real-time judgment bar (`JudgmentBar`):** A pooled uGUI overlay that shows FAST/SLOW timing error (ms) in real time, with vertical/horizontal orientation, shape (square, pill, diamond) and position (`Left`/`Right`/`Center`)
- **Real-time 4K / 5K key viewer (`KeyViewer`):** Adapts to 4K/5K automatically, shows InputSystem key bindings automatically, and lets you customize the colors for normal, pressed and the 5K center key
- **Note challenge effects (`NoteEffects`):** Supports `Sudden`, `Hidden`, `FadeIn`, `FadeOut`, `NoteSway` and `NoteSpeedChaos` (0% overhead when effects are OFF thanks to dynamic unpatching)
- **Cinema / BGA background video (`CustomCinema`):** Plays `.mp4`/`.webm`/`.mov`/`.m4v` from the song folder on the in-game background layer with audio sync correction. The HP bar and score stay visible above the video, and `CinemaOpacity` dims it
- **Custom note skins (`CustomNoteSkin`):** Replaces in-game note sprites with PNGs from `{GameDir}\CustomNotes\` (`Note`/`Short`/`Odd`/`Even`/`Hold`/`Body`/`Tail`, etc.)
- **Custom song marathon (`CustomMarathon`):** Starting a custom song queues the remaining custom songs in random order and plays them back to back from the result screen (`CustomMarathonAutoNext` auto-advance, `Esc` to stop)
- **Play assist & Save Guard:** Supports `AutoPlay` and `AllPerfect`, and automatically blocks official record saving and server uploads (`IsCanSendApiPlayEnd`, `IsCanSavePlayRecord`) when custom songs or assist modes are used

## Installation

1. Install **MelonLoader 0.7.3** (`net6` runtime) in the game folder and launch the game once to generate `MelonLoader\Il2CppAssemblies\`.
2. Put `KalpaCustomChartMod.dll` from the [latest release](https://github.com/magjangin/KALPA-custom-chart/releases/latest) (or your own build) into `{GameDir}\Mods\`.
3. When you launch the game, `{GameDir}\hwa\` and `{GameDir}\SaveCustomKey\config.txt` are created automatically.

## Recommended sound settings

In the game, open **Settings → SOUND** and use the values below. If the music is too loud or something sounds wrong, try these before changing any mod setting. The Korean menu names are in parentheses.

| Setting | Recommended |
| :--- | :--- |
| Master volume (`마스터 볼륨`) | 50 |
| System BGM volume (`시스템 BGM 볼륨`) | 50 |
| System SFX volume (`시스템 효과음 볼륨`) | 50 |
| Play BGM volume (`플레이 BGM 볼륨`) | 50 |
| Background sound playback (`백그라운드 사운드 재생`) | ON |
| Play SFX (`플레이 효과음`) | ON |
| Play SFX volume (`플레이 효과음 볼륨`) | 50 |
| Sound buffer (`사운드 버퍼`) | `(보통) 512` |

For the sound device (`사운드 장치`), pick the speakers or headphones you actually use. To change only the in-play music, move the play BGM volume; to change only the hit sounds, move the play SFX volume.

Each time a play starts, the mod writes your current values to the log (the MelonLoader console window and `MelonLoader\Latest.log`) as `[SoundSettings]`. If some differ from the recommendation, it also lists which ones to change and to what (the text is in Korean). Nothing appears on screen and the game settings are not changed.

## Custom song folder structure (`{GameDir}\hwa\<SongFolder>\`)

```text
hwa/
  MyCustomSong/
    info.txt          # Song title / artist / difficulty (Korean, English, Japanese and Chinese keys supported; falls back to BMS / folder name if omitted)
    chart.bms         # .bms / .bme / .bml / .kalpa.json / .json (up to 4 difficulty slots)
    music.ogg         # .ogg / .mp3 / .wav / .flac
    preview.ogg       # (Optional) audio used only for the song select preview
    cover.png         # (Optional) jacket image (cover / jacket / thumbnail take priority)
    cinema.mp4        # (Optional) background video (.mp4 / .webm / .mov / .m4v)
```

## Settings file (`{GameDir}\SaveCustomKey\config.txt`)

Changes are hot-reloaded automatically when you enter the next song after saving, without restarting the game.  
On/off (boolean) values accept `1/0`, `true/false`, `on/off`, `yes/no`, `enable/disable`, `켜짐/꺼짐`, `사용/미사용`, `참/거짓` and more, and you can also add an inline `#` or `//` comment after a value.

| Section | Main keys | Default | Description |
| :--- | :--- | :--- | :--- |
| `[플레이]` (Play) | `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs` | `0`, `0`, `1`, `0` | Autoplay, all perfect (both turn off automatically in ghost and multiplayer), record save blocking, audio offset (ms) |
| `[판정바]` (Judgment bar) | `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape`, `JudgmentBarSide` | `1`, `1`, `0`, `Center` | Real-time judgment bar display, orientation, shape (0–2) and position |
| `[키뷰어]` (Key viewer) | `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor` | `1`, `#26BFD9D9`, `#141414A6`, `#FF4081E6` | 4K/5K real-time key viewer and its colors |
| `[노트 효과]` (Note effects) | `NoteSway`, `NoteSpeedChaos`, `Sudden`, `Hidden`, `FadeIn`, `FadeOut` | `0` | Note sway, speed chaos, sudden, hidden and fade (`Sudden`/`Hidden`/`FadeIn`/`FadeOut` are automatically reset to 0 when the game is restarted) |
| `[시네마 / BGA]` (Cinema / BGA) | `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop` | `1`, `1.0`, `0`, `0` | Custom background video playback |
| `[커스텀 노트 스킨]` (Custom note skins) | `CustomNotes` | `1` | Apply PNG note skins from `{GameDir}\CustomNotes\` |
| `[커스텀 곡 마라톤]` (Custom song marathon) | `CustomMarathon`, `CustomMarathonAutoNext` | `0`, `0` | Back-to-back custom songs and result-screen auto-advance time (seconds) |
| `[진단]` (Diagnostics) | `DebugLog` | `0` | Detailed MelonLoader debug log output |
| `[진단]` (Diagnostics) | `SmokeTest` | `0` | Unattended check. With `1`, launching the game auto-plays one custom song with the sound muted and logs `[SmokeTest] PASS`/`FAIL` (nothing is saved) |

## Build and unit tests

```powershell
# Build the mod + automatically deploy $(GameDir)\Mods\KalpaCustomChartMod.dll
# (If your game path differs, specify -p:GameDir="path" or the environment variable KALPA_GAME_DIR; to skip deployment, use -p:SkipDeploy=true)
dotnet build mod/KalpaCustomChartMod.csproj -c Release

# Pure module unit tests (no game DLLs required, 33/33 passing)
dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release
```

## Documentation

- [Detailed custom chart & settings guide](docs-en/custom_chart_guide.md)
- [Hooking pipeline & architecture](docs-en/hooks.md)
- [Changelog (CHANGELOG)](CHANGELOG.md)

## Notes

- This mod was made **for personal custom chart play and testing on a legitimately owned local PC copy**.
- Original game assets, binaries and decompiled dumps are not included in the repository, and when custom songs or assist features are used, online record uploads and overwriting of local best scores are blocked.
