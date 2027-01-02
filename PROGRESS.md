[한국어](PROGRESS.md) · [English](PROGRESS.en.md) · [日本語](PROGRESS.ja.md) · [简体中文](PROGRESS.zh-CN.md)

# KALPA CosmicSymphony Unity IL2CPP 작업 진행 현황

- 대상 게임: `H:\steam\steamapps\common\KALPA CosmicSymphony\KALPA CosmicSymphony.exe`
- Unity 버전: `6000.3.29f1` (IL2CPP, global-metadata v39)
- 모드 로더: MelonLoader 0.7.5 (2027-01-02 실기 로그 기준, 이전 0.7.3, `Il2CppAssemblies` 124개 생성 완료)

## 단계별 진행
- [완료] 1. IL2CPP 메타데이터 덤프 — `il2cpp_dump/` + `MelonLoader/Il2CppAssemblies/` (124개)
- [완료] 2. 기존 리듬게임 커스텀 차트 레포 규격 정렬 및 KALPA 곡 목록·자켓·프리뷰·WebRequest 주입 지점 조사
- [완료] 3. `KalpaCustomChartMod` 표준 레포 구조 재구축 — `mod/` (`hwa\` 스캐너, `SaveCustomKey\config.txt`, 네이티브 곡 목록/자켓/프리뷰/FMOD BGM/차트 주입, Save Guard) + `tests/KalpaCustomChartMod.Tests/`
- [완료] 4. 빌드·단위 테스트·실기 검증 — `dotnet build -c Release` 경고 0/오류 0, `dotnet test` 4/4 통과, `logs/MelonLoader_Hwa_Latest.log` 무오류 기동 및 `hwa\01_Sample_5K_Demo`·`SaveCustomKey\config.txt` 생성 확인
- [완료] 5. 문서 최신화 — `README.md`, `CHANGELOG.md`, `AGENTS.md`, `CLAUDE.md`, `.gitignore`, `PROGRESS.md`
- [완료] 6. v1.1.0 고도화 — 설정 파일 상세 템플릿(`ConfigVersion=2` 자동 마이그레이션) + 불리언 파서 확장(`ModConfigParser`), 시네마/BGA 배경 영상 재생 및 시네마 감상 모드(`CustomCinema`), `AllPerfect` 훅(`IngameLogic.Hit`) 구현
- [완료] 7. v1.2.0 통합 표준 기능 완성 — `SaveCustomKey\config.txt` v3 통합 표준 규격(색상 파서·도전 초기화 포함), uGUI 오버레이 실시간 판정바(`JudgmentBar`/`ShapeMask`)·4K/5K 키뷰어(`KeyViewer`/`KeyLabel`), 노트 시각 효과(`NoteEffects`/`NoteCoverMath`: Sudden/Hidden/FadeIn/FadeOut/NoteSway/NoteSpeedChaos) 구현, 빌드(경고 0/오류 0)·배포·단위 테스트 10/10 통과
- [완료] 8. 인게임 실기 검증 및 핫패스 최적화 완료 — `Track.SegmentMilliseconds` 초기화, `PatternMap` 라운드트립 생성자, FMOD Studio 가상화 3종(`getTimelinePosition`/`getLength`/`getPlaybackState`), 4K 키뷰어 수정, `NoteEffects` 동적 패치·`CREATESAMPLE`·프레임 캐싱·`Overlay._anyVisible` 최적화 완료 후 인게임 정상 플레이 확인
- [완료] 9. v1.3.0 커스텀 곡 마라톤(`CustomMarathon`) & 커스텀 노트 스킨(`CustomNoteSkin`) 구현, `ConfigVersion=4` 마이그레이션, 빌드(경고 0/오류 0) 및 단위 테스트 11/11 통과 (인게임 실기 확인 대기)
- [완료] 10. 서든·히든·페이드를 판정선까지의 실제 거리로 계산하도록 수정(누르는 롱노트 포함)하고 v1.3.0과 합쳐 배포, 단위 테스트 17/17 통과 (인게임 실기 확인 대기)
- [완료] 11. v1.3.1 `NoteSway`·`NoteSpeedChaos`를 매 프레임 판정선까지의 거리로 계산하도록 수정(롱노트 길이·노트가 나오는 거리 포함), 단위 테스트 26/26 통과 (인게임 실기 확인 대기)
- [완료] 12. v1.8.2~v1.8.3 안정성·리팩토링 10회차 풀코스(2차) — `CustomCinema`/`Overlay`/`JudgmentBar`/`KeyViewer`/`PlayState`/`CustomJackets`/`NoteEffects`/`CustomNoteSkin`/`BarLines`/`HwaScanner`/`ModConfig`/`SoundSettingsCheck`/`CustomTrackRegistry` 방어·캐시·헬퍼 정리 및 `BmsControlFlowTests.cs` 등 단위 테스트 100/100 통과 (오프라인 검증, 실기 미실시)
