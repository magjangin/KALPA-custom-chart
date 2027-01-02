[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。（`CHANGELOG.md` 为韩文编写。）

# KALPA: Cosmic Symphony Custom Chart Mod

这是基于 Unity 6 IL2CPP（`MelonLoader 0.7.3`）的 **KALPA: Cosmic Symphony** 自制谱面加载器及游玩辅助模组。  
它与现有的音游自制谱面模组（`Sixtar Gate: STARTRAIL`、`PIU RISE`、`DEFLATE`）使用相同的 `{GameDir}\hwa\` 曲目文件夹结构和 `{GameDir}\SaveCustomKey\config.txt` 统一设置规范。

## 主要功能

- **原生选曲列表（`CUSTOM` 标签页）：** 将 `{GameDir}\hwa\` 中的自制曲目直接注入游戏内 `ScenePlayList` 的 `CUSTOM` 标签页（支持 4K / 5K）
- **封面与试听音频：** 自动加载曲目文件夹中的 `cover.png`/`jacket.png`/`Thumbnail.png`/`*.png`/`*.jpg`，并通过 FMOD 播放 `preview.*`（若无则使用正曲）作为试听
- **BMS / BME / BML + JSON 双解析器：** 采用基于 tick 的公式（`time = tick * 240 / bpm`），支持 `#BPM`/`#BPMxx`/`#002`/`#003`/`#008` 变速、3 位数的 `hwa2.bms`，以及 4K/5K 点击音符与长条
- **基于 FMOD Core System 的自定义 BGM 与精确同步：** 将 `.ogg`/`.mp3`/`.wav`/`.flac` 预先解码到内存（`CREATESAMPLE`）+ 帧缓存，消除游玩期间的磁盘 I/O 和流锁瓶颈
- **实时判定条（`JudgmentBar`）：** 基于对象池的 uGUI 叠加层，可实时显示 FAST/SLOW 误差（ms），支持纵向/横向、形状（方形·胶囊形·菱形）和位置（`Left`/`Right`/`Center`）设置
- **实时 4K / 5K 按键显示（`KeyViewer`）：** 自动适配 4K/5K，自动显示 InputSystem 按键绑定，可自定义普通/按下/5K 中间键的颜色
- **音符挑战效果（`NoteEffects`）：** 支持 `Sudden`、`Hidden`、`FadeIn`、`FadeOut`、`NoteSway`、`NoteSpeedChaos`（效果关闭时通过动态取消补丁实现 0% 开销）
- **影院 / BGA 背景视频（`CustomCinema`）：** 在游戏内背景层播放曲目文件夹中的 `.mp4`/`.webm`/`.mov`/`.m4v` + 音频同步校正。体力条和分数显示在视频上方，可用 `CinemaOpacity` 调暗视频
- **自定义音符皮肤（`CustomNoteSkin`）：** 用 `{GameDir}\CustomNotes\` 文件夹中的 PNG（`Note`/`Short`/`Odd`/`Even`/`Hold`/`Body`/`Tail` 等）替换游戏内音符图像
- **自制曲目马拉松（`CustomMarathon`）：** 开始一首自制曲目后，其余自制曲目会随机排队，并从结算画面连续游玩（`CustomMarathonAutoNext` 自动切换，`Esc` 中止）
- **游玩辅助与 Save Guard：** 支持 `AutoPlay`、`AllPerfect`，并在使用自制曲目 / 辅助模式时自动拦截官方记录保存和服务器上传（`IsCanSendApiPlayEnd`、`IsCanSavePlayRecord`）

## 安装方法

1. 在游戏文件夹中安装 **MelonLoader 0.7.3**（`net6` 运行时），并运行一次游戏以生成 `MelonLoader\Il2CppAssemblies\`。
2. 将从[发布页](https://github.com/magjangin/KALPA-custom-chart/releases/latest)下载的（或自行构建的）`KalpaCustomChartMod.dll` 放入 `{GameDir}\Mods\`。
3. 运行游戏后，会自动生成 `{GameDir}\hwa\` 和 `{GameDir}\SaveCustomKey\config.txt`。

## 推荐声音设置

建议在游戏的 **Settings → SOUND** 中按下表设置。如果音乐太响或声音听起来不正常，请先试试这些值，再去改模组设置。括号内是韩文菜单中的名称。

| 项目 | 推荐值 |
| :--- | :--- |
| 主音量 (`마스터 볼륨`) | 50 |
| 系统 BGM 音量 (`시스템 BGM 볼륨`) | 50 |
| 系统音效音量 (`시스템 효과음 볼륨`) | 50 |
| 游玩 BGM 音量 (`플레이 BGM 볼륨`) | 50 |
| 后台播放声音 (`백그라운드 사운드 재생`) | ON |
| 游玩音效 (`플레이 효과음`) | ON |
| 游玩音效音量 (`플레이 효과음 볼륨`) | 50 |
| 声音缓冲 (`사운드 버퍼`) | `(보통) 512` |

声音设备（`사운드 장치`）请选择实际使用的音箱或耳机。只想调整游玩中的音乐时调游玩 BGM 音量，只想调整打击音时调游玩音效音量。

每次开始游玩时，模组会把当前设置值以 `[SoundSettings]` 写入日志（MelonLoader 控制台窗口和 `MelonLoader\Latest.log`）。如有与推荐值不同的项目，还会写明应改哪一项、改成多少（文字为韩文）。画面上不显示任何内容，也不会更改游戏设置。

## 自制曲目文件夹结构（`{GameDir}\hwa\<SongFolder>\`）

```text
hwa/
  MyCustomSong/
    info.txt          # 曲名 / 艺术家 / 难度（支持韩·英·日·中键名，省略时回退到 BMS / 文件夹名）
    chart.bms         # .bms / .bme / .bml / .kalpa.json / .json（最多 4 个难度槽位）
    music.ogg         # .ogg / .mp3 / .wav / .flac
    preview.ogg       # （可选）选曲试听专用音频
    cover.png         # （可选）封面图片（优先使用 cover / jacket / thumbnail）
    cinema.mp4        # （可选）背景视频（.mp4 / .webm / .mov / .m4v）
```

## 设置文件（`{GameDir}\SaveCustomKey\config.txt`）

无需重启游戏，保存后进入下一首曲目时会自动热重载。  
开/关（布尔）值支持 `1/0`、`true/false`、`on/off`、`yes/no`、`enable/disable`、`켜짐/꺼짐`、`사용/미사용`、`참/거짓` 等所有写法，值后面也可以加 `#` 或 `//` 行内注释。

| 节 | 主要键 | 默认值 | 说明 |
| :--- | :--- | :--- | :--- |
| `[플레이]`（游玩） | `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs` | `0`, `0`, `1`, `0` | 自动演奏、全完美（两者在幽灵对战和多人游玩中自动关闭）、拦截记录保存、音频偏移（ms） |
| `[판정바]`（判定条） | `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape`, `JudgmentBarSide` | `1`, `1`, `0`, `Center` | 实时判定条的显示·方向·形状（0~2）·位置 |
| `[키뷰어]`（按键显示） | `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor` | `1`, `#26BFD9D9`, `#141414A6`, `#FF4081E6` | 4K/5K 实时按键显示及其颜色 |
| `[노트 효과]`（音符效果） | `NoteSway`, `NoteSpeedChaos`, `Sudden`, `Hidden`, `FadeIn`, `FadeOut` | `0` | 音符摇摆·速度混乱·上隐·下隐·渐隐（`Sudden`/`Hidden`/`FadeIn`/`FadeOut` 在游戏重启时自动重置为 0） |
| `[시네마 / BGA]`（影院 / BGA） | `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop` | `1`, `1.0`, `0`, `0` | 自定义背景视频播放 |
| `[커스텀 노트 스킨]`（自定义音符皮肤） | `CustomNotes` | `1` | 应用 `{GameDir}\CustomNotes\` 中的 PNG 音符皮肤 |
| `[커스텀 곡 마라톤]`（自制曲目马拉松） | `CustomMarathon`, `CustomMarathonAutoNext` | `0`, `0` | 连续游玩自制曲目，以及结算画面自动切换时间（秒） |
| `[진단]`（诊断） | `DebugLog` | `0` | 输出 MelonLoader 详细调试日志 |
| `[진단]`（诊断） | `SmokeTest` | `0` | 无人检查。设为 `1` 后启动游戏，会静音自动演奏一首自定义曲，并在日志中写入 `[SmokeTest] PASS`/`FAIL`（不保存记录） |

## 构建与单元测试

```powershell
# 构建模组 + 自动部署 $(GameDir)\Mods\KalpaCustomChartMod.dll
# （游戏路径不同时，指定 -p:GameDir="路径" 或环境变量 KALPA_GAME_DIR；跳过部署请使用 -p:SkipDeploy=true）
dotnet build mod/KalpaCustomChartMod.csproj -c Release

# 纯模块单元测试（无需游戏 DLL，33/33 通过）
dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release
```

## 文档

- [自制谱面与设置详细指南](docs-zh-CN/custom_chart_guide.md)
- [Hook 管线与架构](docs-zh-CN/hooks.md)
- [更新日志（CHANGELOG）](CHANGELOG.md)

## 注意事项

- 本模组的制作目的是**在合法拥有的本地 PC 副本上进行个人自制谱面的游玩与测试**。
- 仓库中不包含游戏原始资源、二进制文件和反编译转储；使用自制曲目及辅助功能时，会拦截在线记录上传和本地最佳成绩的覆盖。
