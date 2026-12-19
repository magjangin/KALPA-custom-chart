[한국어](PROGRESS.md) · [English](PROGRESS.en.md) · [日本語](PROGRESS.ja.md) · [简体中文](PROGRESS.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# KALPA CosmicSymphony Unity IL2CPP 作業進捗状況

- 対象ゲーム: `H:\steam\steamapps\common\KALPA CosmicSymphony\KALPA CosmicSymphony.exe`
- Unity バージョン: `6000.3.29f1` (IL2CPP, global-metadata v39)
- Mod ローダー: MelonLoader 0.7.3（`Il2CppAssemblies` 124 個生成完了）

## 段階別進捗
- [完了] 1. IL2CPP メタデータダンプ — `il2cpp_dump/` + `MelonLoader/Il2CppAssemblies/`（124 個）
- [完了] 2. 既存リズムゲームカスタム譜面リポジトリ規格の整合および KALPA 曲一覧・ジャケット・プレビュー・WebRequest 注入箇所の調査
- [完了] 3. `KalpaCustomChartMod` 標準リポジトリ構成の再構築 — `mod/`（`hwa\` スキャナー、`SaveCustomKey\config.txt`、ネイティブ曲一覧/ジャケット/プレビュー/FMOD BGM/譜面注入、Save Guard）+ `tests/KalpaCustomChartMod.Tests/`
- [完了] 4. ビルド・単体テスト・実機検証 — `dotnet build -c Release` 警告 0 / エラー 0、`dotnet test` 4/4 通過、`logs/MelonLoader_Hwa_Latest.log` エラーなし起動、および `hwa\01_Sample_5K_Demo`・`SaveCustomKey\config.txt` 生成確認
- [完了] 5. ドキュメント最新化 — `README.md`、`CHANGELOG.md`、`AGENTS.md`、`CLAUDE.md`、`.gitignore`、`PROGRESS.md`
- [完了] 6. v1.1.0 高度化 — 設定ファイル詳細テンプレート（`ConfigVersion=2` 自動マイグレーション）+ ブーリアンパーサー拡張（`ModConfigParser`）、シネマ/BGA 背景動画再生およびシネマ鑑賞モード（`CustomCinema`）、`AllPerfect` フック（`IngameLogic.Hit`）実装
- [完了] 7. v1.2.0 統合標準機能の完成 — `SaveCustomKey\config.txt` v3 統合標準規格（カラーパーサー・チャレンジ初期化含む）、uGUI オーバーレイリアルタイム判定バー（`JudgmentBar`/`ShapeMask`）・4K/5K キービューア（`KeyViewer`/`KeyLabel`）、ノーツ視覚効果（`NoteEffects`/`NoteCoverMath`: Sudden/Hidden/FadeIn/FadeOut/NoteSway/NoteSpeedChaos）実装、ビルド（警告 0 / エラー 0）・デプロイ・単体テスト 10/10 通過
- [完了] 8. ゲーム内実機検証およびホットパス最適化完了 — `Track.SegmentMilliseconds` 初期化、`PatternMap` ラウンドトリップコンストラクタ、FMOD Studio 仮想化 3 種（`getTimelinePosition`/`getLength`/`getPlaybackState`）、4K キービューア修正、`NoteEffects` 動的パッチ・`CREATESAMPLE`・フレームキャッシング・`Overlay._anyVisible` 最適化完了後、ゲーム内正常プレイ確認
- [完了] 9. v1.3.0 カスタム曲マラソン（`CustomMarathon`）とカスタムノーツスキン（`CustomNoteSkin`）を実装、`ConfigVersion=4` マイグレーション
- [完了] 10. サドゥン・ヒドゥン・フェードを判定線までの実距離で計算するよう修正（押下中のロングノーツを含む）、v1.3.0 と統合してデプロイ、単体テスト 17/17 通過（ゲーム内確認は未実施）
- [完了] 11. v1.3.1 `NoteSway`・`NoteSpeedChaos` を毎フレーム判定線までの実距離で計算するよう修正（ロングノーツの長さ・ノーツの出現距離を含む）、単体テスト 26/26 通過（ゲーム内確認は未実施）
