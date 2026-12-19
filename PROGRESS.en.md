[한국어](PROGRESS.md) · [English](PROGRESS.en.md) · [日本語](PROGRESS.ja.md) · [简体中文](PROGRESS.zh-CN.md)

> This is a translation of the Korean document.

# KALPA CosmicSymphony Unity IL2CPP Work Progress

- Target game: `H:\steam\steamapps\common\KALPA CosmicSymphony\KALPA CosmicSymphony.exe`
- Unity version: `6000.3.29f1` (IL2CPP, global-metadata v39)
- Mod loader: MelonLoader 0.7.3 (124 `Il2CppAssemblies` generated)

## Progress by Phase
- [Done] 1. IL2CPP metadata dump — `il2cpp_dump/` + `MelonLoader/Il2CppAssemblies/` (124 assemblies)
- [Done] 2. Align with standard rhythm-game custom-chart repo conventions and investigate KALPA song list, jacket, preview, and `WebRequest` injection points
- [Done] 3. Rebuild `KalpaCustomChartMod` standard repo layout — `mod/` (`hwa\` scanner, `SaveCustomKey\config.txt`, native song list/jacket/preview/FMOD BGM/chart injection, Save Guard) + `tests/KalpaCustomChartMod.Tests/`
- [Done] 4. Build, unit tests & live verification — `dotnet build -c Release` 0 warnings / 0 errors, `dotnet test` 4/4 passed, `logs/MelonLoader_Hwa_Latest.log` error-free boot, and verified generation of `hwa\01_Sample_5K_Demo` & `SaveCustomKey\config.txt`
- [Done] 5. Documentation update — `README.md`, `CHANGELOG.md`, `AGENTS.md`, `CLAUDE.md`, `.gitignore`, `PROGRESS.md`
- [Done] 6. v1.1.0 enhancements — detailed config template (`ConfigVersion=2` auto-migration) + expanded boolean parser (`ModConfigParser`), cinema/BGA background video playback & cinema viewing mode (`CustomCinema`), `AllPerfect` hook (`IngameLogic.Hit`)
- [Done] 7. v1.2.0 unified standard features — unified `SaveCustomKey\config.txt` v3 spec (including color parser & challenge reset), uGUI overlay real-time judgment bar (`JudgmentBar`/`ShapeMask`) & 4K/5K key viewer (`KeyViewer`/`KeyLabel`), note visual effects (`NoteEffects`/`NoteCoverMath`: Sudden/Hidden/FadeIn/FadeOut/NoteSway/NoteSpeedChaos), build (0 warnings / 0 errors), deploy, and unit tests 10/10 passed
- [Done] 8. Live in-game verification & hot-path optimization — `Track.SegmentMilliseconds` initialization, `PatternMap` round-trip constructor, 3 FMOD Studio virtualization hooks (`getTimelinePosition`/`getLength`/`getPlaybackState`), 4K key viewer fix, `NoteEffects` dynamic patching, `CREATESAMPLE`, frame caching, and `Overlay._anyVisible` optimization completed and verified in-game
- [Done] 9. v1.3.0 custom song marathon (`CustomMarathon`) & custom note skins (`CustomNoteSkin`), `ConfigVersion=4` migration
- [Done] 10. Sudden/Hidden/Fade now use the real distance to the judgment line (held long notes included); merged with v1.3.0 and deployed, unit tests 17/17 passed (in-game check pending)
- [Done] 11. v1.3.1 `NoteSway`/`NoteSpeedChaos` now use the real distance to the judgment line every frame (long-note length and spawn distance included), unit tests 26/26 passed (in-game check pending)
