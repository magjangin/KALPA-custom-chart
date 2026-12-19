[한국어](PROGRESS.md) · [English](PROGRESS.en.md) · [日本語](PROGRESS.ja.md) · [简体中文](PROGRESS.zh-CN.md)

> 本文档为韩语原版的翻译。

# KALPA CosmicSymphony Unity IL2CPP 工作进度情况

- 目标游戏：`H:\steam\steamapps\common\KALPA CosmicSymphony\KALPA CosmicSymphony.exe`
- Unity 版本：`6000.3.29f1`（IL2CPP，global-metadata v39）
- 模组加载器：MelonLoader 0.7.3（已生成 124 个 `Il2CppAssemblies`）

## 分阶段进度
- [完成] 1. IL2CPP 元数据转储 — `il2cpp_dump/` + `MelonLoader/Il2CppAssemblies/`（124 个）
- [完成] 2. 对齐现有音游自制谱面仓库规范，并调研 KALPA 曲目列表、封面、试听与 `WebRequest` 注入点
- [完成] 3. 重建 `KalpaCustomChartMod` 标准仓库结构 — `mod/`（`hwa\` 扫描器、`SaveCustomKey\config.txt`、原生曲目列表/封面/试听/FMOD BGM/谱面注入、Save Guard）+ `tests/KalpaCustomChartMod.Tests/`
- [完成] 4. 构建·单元测试·实机验证 — `dotnet build -c Release` 0 警告 / 0 错误、`dotnet test` 4/4 通过、`logs/MelonLoader_Hwa_Latest.log` 无错启动，并确认生成 `hwa\01_Sample_5K_Demo` 与 `SaveCustomKey\config.txt`
- [完成] 5. 文档更新 — `README.md`、`CHANGELOG.md`、`AGENTS.md`、`CLAUDE.md`、`.gitignore`、`PROGRESS.md`
- [完成] 6. v1.1.0 增强 — 配置文件详细模板（`ConfigVersion=2` 自动迁移）+ 布尔解析器扩展（`ModConfigParser`）、Cinema/BGA 背景视频播放与 Cinema 鉴赏模式（`CustomCinema`）、`AllPerfect` 钩子（`IngameLogic.Hit`）实现
- [完成] 7. v1.2.0 统一标准功能完成 — `SaveCustomKey\config.txt` v3 统一标准规范（含颜色解析器与挑战重置）、uGUI 悬浮实时判定条（`JudgmentBar`/`ShapeMask`）与 4K/5K 键位显示器（`KeyViewer`/`KeyLabel`）、音符视觉效果（`NoteEffects`/`NoteCoverMath`：Sudden/Hidden/FadeIn/FadeOut/NoteSway/NoteSpeedChaos）实现，构建（0 警告 / 0 错误）·部署·单元测试 10/10 通过
- [完成] 8. 游戏内实机验证与热路径优化完成 — `Track.SegmentMilliseconds` 初始化、`PatternMap` 往返构造函数、FMOD Studio 虚拟化 3 项（`getTimelinePosition`/`getLength`/`getPlaybackState`）、4K 键位显示器修复、`NoteEffects` 动态补丁·`CREATESAMPLE`·帧缓存·`Overlay._anyVisible` 优化完成后确认游戏内正常游玩
- [完成] 9. v1.3.0 实现自制曲目马拉松（`CustomMarathon`）与自定义音符皮肤（`CustomNoteSkin`），`ConfigVersion=4` 迁移
- [完成] 10. Sudden、Hidden、Fade 改为按到判定线的实际距离计算（包括按住中的长条），与 v1.3.0 合并并部署，单元测试 17/17 通过（尚未在游戏内确认）
- [完成] 11. v1.3.1 `NoteSway`、`NoteSpeedChaos` 改为每帧按到判定线的实际距离计算（包括长条长度和音符出现距离），单元测试 26/26 通过（尚未在游戏内确认）
