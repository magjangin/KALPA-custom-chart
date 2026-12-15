# 대상 게임, 환경, 덤프 및 빌드 가이드

## 1. 대상 게임 및 환경
- **게임:** KALPA CosmicSymphony (개발사: `QueseraGames`, Steam AppID: `2717010`)
- **설치 경로:** `H:\steam\steamapps\common\KALPA CosmicSymphony`
- **엔진 / 백엔드:** Unity `6000.3.29f1` / IL2CPP (`global-metadata.dat` v39)
- **GameAssembly.dll SHA-256:** `c336f45f199c526e14fb5a7b4266eee498eadb84acfea489b907a75a4a3077c8` (ImageBase: `0x180000000`)
- **모드 로더:** MelonLoader 0.7.3 (`net6.0` 런타임, `MelonLoader\Il2CppAssemblies` 124개 DLL 생성 완료)

## 2. 런타임 데이터 경로 (기존 리듬게임 커스텀 차트 레포 공통 규격)
- `{GameDir}\hwa\` — 커스텀 곡 폴더 (`info.txt`, `.bms`/`.bme`/`.bml`/`.json`, `.ogg`/`.mp3`/`.wav`/`.flac`, `cover.png`/`jacket.png`, 시네마/BGA `.mp4`/`.webm`/`.mov`/`.m4v`)
- `{GameDir}\SaveCustomKey\config.txt` — Sixtar Gate / PIU RISE / DEFLATE 통합 표준 템플릿(v4, 자동 마이그레이션·핫리로드·확장 불리언·색상 파서·인라인 주석·실행 시 도전 옵션 자동 초기화 지원):
  - `[플레이]`, `[판정바]`, `[키뷰어]`, `[노트 흔들림]`, `[노트 속도 카오스]`, `[서든 / 히든]`, `[페이드 인 / 페이드 아웃]`, `[시네마 / BGA]`, `[커스텀 노트 스킨]`, `[커스텀 곡 마라톤]`, `[진단]`
- `{GameDir}\CustomNotes\` — 커스텀 노트 스킨 PNG 폴더 (`Note`/`Short`/`Odd`/`Even`/`Hold`/`Body`/`Tail` 등)

## 3. 메타데이터 덤프 및 레퍼런스 경로
- **v39 메타데이터:** `il2cpp_dump\rea_metadata_v39.json`, `il2cpp_dump\script.json`, `il2cpp_dump\dump.cs`, `il2cpp_dump\ghidra_seeds.json`
- **Interop 어셈블리:** `H:\steam\steamapps\common\KALPA CosmicSymphony\MelonLoader\Il2CppAssemblies\` (124개 DLL)
- **문서:** `README.md`, `CHANGELOG.md`, `docs\hooks.md`

## 4. 빌드, 테스트 및 배포
- **빌드 & 자동 배포:**
  ```powershell
  dotnet build mod/KalpaCustomChartMod.csproj -c Release
  ```
  - 출력/배포 경로: `$(GameDir)\Mods\KalpaCustomChartMod.dll` (배포 생략 시 `-p:SkipDeploy=true`, 게임 경로 오버라이드 시 `KALPA_GAME_DIR` 환경변수/MSBuild 프로퍼티 사용)
- **순수 단위 테스트 (`InvariantGlobalization=true`, 11/11 통과):**
  ```powershell
  dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release
  ```
- **실기 검증 로그:** `logs\MelonLoader_Hwa_Latest.log`
