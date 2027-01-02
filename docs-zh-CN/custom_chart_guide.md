[한국어](../docs/custom_chart_guide.md) · [English](../docs-en/custom_chart_guide.md) · [日本語](../docs-ja/custom_chart_guide.md) · [简体中文](../docs-zh-CN/custom_chart_guide.md)

> 本文档为韩语原版的翻译。

# KALPA Custom Chart Mod v1.8.0 使用指南

## 1. 基本用法

1. 在 `{GameDir}\hwa\` 下创建曲目目录，放入谱面（`.bms`/`.bme`/`.bml`/`.json`）、音频（`.ogg`/`.mp3`/`.wav`/`.flac`）、封面（`.png`/`.jpg`），以及可选的背景视频（`.mp4`/`.webm`/`.mov`/`.m4v`）和 `info.txt`。
2. 启动游戏并在选曲界面（`ScenePlayList`）最末尾选择 **`CUSTOM`** 标签页。
3. 选择 4K / 5K 模式与难度，像官方曲目一样正常游玩。
4. 游玩自制曲目时，或开启 `BlockSave=1` / `AutoPlay=1` / `AllPerfect=1` 时，`IsCanSendApiPlayEnd()` 与 `IsCanSavePlayRecord()` 会被自动拦截，不会影响官方记录与排行榜。

---

## 2. 曲目目录结构 (`{GameDir}\hwa\<曲目目录>\`)

```text
hwa/
  Discotic Night/
    info.txt
    hwa2.bms
    music.ogg
    Thumbnail.png
    cinema.mp4       # (可选) Cinema / BGA 背景视频
```

### A. 元数据 (`info.txt` / `trackinfo.txt`)
- 同时支持半角冒号（`:`）与全角冒号（`：`），以及韩·英·日·中四语键名。
- 也能自动识别 `STARGAZER` 风格的 `cosmic = 8`、`stellar = 8`、`void = 8` 难度行。

```text
곡 제목 : Discotic Night
아티스트 : 화영왕
난이도 : 8, 12, 16
```

### B. BMS / BME / BML 格式 (`*.bms`, `*.bme`, `*.bml`)
- 按 tick 计算时间（`time = tick * 240 / bpm`），支持 `#BPM`、`#BPMxx`、`02`（小节长度）、`03`/`08`（变速）和 `09`（`#STOPxx` 停顿）。
- 同时支持 2 位 BMS 和 3 位 `hwa2.bms` 格式。文字编码会自动识别：UTF-8、韩语（949）、日语（932）、中文（936、950）。
- 长按音符有四种写法：键音名称（`hold 시작.wav`/`hold 끝.wav`、`홀드 시작`/`홀드 끝`、`Hold`/`Hold end`、`long start`/`long end`、`长按开始`/`长按结束`）、长按通道（`51`～`59`）、`#LNOBJ`，以及没有此类名称的 3 位谱面中的 `002`/`003`。没有结尾的长按会变成单点。
- 有 `#RANDOM`、`#SWITCH` 分支时，始终只读取同一个分支。
- 如果谱面在 BGM 通道（`01`、`21`）中把歌曲音频放在 0 秒之后，音符会相应提前以对齐。
- 每个文件夹按名称顺序使用前 4 个谱面。

### C. JSON 格式 (`*.kalpa.json`, `*.json`)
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

### D. Cinema / BGA 背景视频（可选）
- 支持扩展名：`.mp4`、`.webm`、`.mov`、`.m4v`
- 选取优先级：`cinema`、`bga`、`video`、`mv`、`pv`、`bg`、`movie` 同名优先 → 文件名包含上述关键字 → 目录内体积最大的视频文件。
- 视频自带音频会自动静音，若与 FMOD BGM 时间线偏差超过 250ms 会自动同步。
- 加载自定义视频时会跳过公共视觉主题的 `BACKGROUND` 部件加载，防止背景冲突与不必要的内存占用。

---

## 3. 配置文件 (`{GameDir}\SaveCustomKey\config.txt`)

- 保存后无需关闭游戏，进入下一首曲目时即自动生效。
- 旧版 `config.txt` 在启动时会先备份为 `config.txt.bak`，随后在保留原有配置值的前提下自动迁移至最新模板（`ConfigVersion=7`）。
- **扩展布尔值支持：**
  - 真：`1`, `true`, `t`, `on`, `yes`, `y`, `enable`, `enabled`, `켜짐`, `켜기`, `사용`, `활성화`, `참`, `트루`
  - 假：`0`, `false`, `f`, `off`, `no`, `n`, `disable`, `disabled`, `꺼짐`, `끄기`, `미사용`, `비활성화`, `거짓`, `폴스`
- **颜色格式支持（键位显示器）：** `#RRGGBB`、`#RRGGBBAA`、`R,G,B,A`（0~1 或 0~255）、韩文颜色名（`시안`, `마젠타`, `노랑`, `빨강`, `파랑`, `초록`, `흰색`, `검정`, `주황`, `보라`, `분홍`, `하늘`, `민트`）。

### 主要配置项
- **`[플레이]`（游玩）**：`AutoPlay`、`AllPerfect`、`BlockSave`、`AudioOffsetMs`
- **`[판정바]`（判定条）**：`EnableJudgmentBar`、`JudgmentBarVertical`、`JudgmentBarShape`（0=矩形、1=胶囊、2=菱形）、`JudgmentBarRangeShape`（-1=跟随）、`JudgmentBarSide`（`Left`/`Right`/`Center`）
- **`[키뷰어]`（键位显示器）**：`EnableKeyViewer`、`KeyViewerPressedColor`、`KeyViewerNormalColor`、`KeyViewerGatePressedColor`（5K 中央轨道）
- **`[노트 흔들림]`（音符晃动）**：`NoteSway`、`NoteSwayAmplitude`、`NoteSwaySpeed`、`NoteSwayDamping`、`NoteSwayDampingTime`
- **`[노트 속도 카오스]`（音符速度混乱）**：`NoteSpeedChaos`、`NoteSpeedChaosMin`、`NoteSpeedChaosMax`、`NoteSpeedChaosPerLane`
- **`[서든 / 히든 / 페이드]`（Sudden / Hidden / Fade）**：`Sudden`、`Hidden`、`LaneCoverSoftness`、`FadeIn`（`Start`/`Length`）、`FadeOut`（`Start`/`Length`）  
  *（重启游戏时，`Sudden`/`Hidden`/`FadeIn`/`FadeOut` 会为安全起见自动重置为 `0`。）*
- **`[시네마 / BGA]`（Cinema / BGA）**：`EnableCinema`、`CinemaOpacity`、`CinemaOffsetMs`、`CinemaLoop`
- **`[진단]`（诊断）**：`DebugLog`, `SmokeTest`
