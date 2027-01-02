[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。（`CHANGELOG.md` は韓国語で書かれています。）

# KALPA: Cosmic Symphony Custom Chart Mod

Unity 6 IL2CPP（`MelonLoader 0.7.3`）ベースの **KALPA: Cosmic Symphony** 用カスタム譜面ローダー＆プレイ補助 MOD です。  
既存のリズムゲーム用カスタム譜面 MOD（`Sixtar Gate: STARTRAIL`、`PIU RISE`、`DEFLATE`）と同じ `{GameDir}\hwa\` の楽曲フォルダ構造と、`{GameDir}\SaveCustomKey\config.txt` の統合設定規格を使います。

## 主な機能

- **ネイティブの選曲リスト（`CUSTOM` タブ）：** `{GameDir}\hwa\` のカスタム曲を、ゲーム内の `ScenePlayList` の `CUSTOM` タブ（4K / 5K 対応）に直接注入
- **ジャケット＆プレビュー音源：** 楽曲フォルダの `cover.png`/`jacket.png`/`Thumbnail.png`/`*.png`/`*.jpg` を自動読み込みし、`preview.*`（なければ本曲）を FMOD でプレビュー再生
- **BMS / BME / BML + JSON デュアルパーサー：** ティックベースの式（`time = tick * 240 / bpm`）で `#BPM`/`#BPMxx`/`#002`/`#003`/`#008` の BPM 変化、3 桁の `hwa2.bms`、4K/5K のタップ・ロングノーツに対応
- **FMOD Core System によるカスタム BGM＆精密な同期：** `.ogg`/`.mp3`/`.wav`/`.flac` を RAM に事前デコード（`CREATESAMPLE`）+ フレームキャッシュで、プレイ中のディスク I/O やストリームロックのボトルネックを解消
- **リアルタイム判定バー（`JudgmentBar`）：** プーリングベースの uGUI オーバーレイで、縦／横、形状（四角・ピル・ダイヤモンド）、位置（`Left`/`Right`/`Center`）、FAST/SLOW の誤差（ms）をリアルタイム表示
- **リアルタイム 4K / 5K キービューア（`KeyViewer`）：** 4K/5K に自動対応、InputSystem のキーバインドを自動表示、通常／押下／5K 中央キーの色をカスタマイズ可能
- **ノーツチャレンジ効果（`NoteEffects`）：** `Sudden`、`Hidden`、`FadeIn`、`FadeOut`、`NoteSway`、`NoteSpeedChaos` に対応（効果 OFF 時は動的なアンパッチによりオーバーヘッド 0%）
- **シネマ / BGA 背景動画（`CustomCinema`）：** 楽曲フォルダの `.mp4`/`.webm`/`.mov`/`.m4v` をゲーム内の背景レイヤーで再生 + オーディオ同期補正。体力ゲージとスコアは動画の上に表示され、`CinemaOpacity` で動画を暗くできる
- **カスタムノーツスキン（`CustomNoteSkin`）：** `{GameDir}\CustomNotes\` フォルダの PNG（`Note`/`Short`/`Odd`/`Even`/`Hold`/`Body`/`Tail` など）でゲーム内のノーツ画像を差し替え
- **カスタム曲マラソン（`CustomMarathon`）：** カスタム曲を始めると残りのカスタム曲をランダム順に並べ、リザルト画面から続けてプレイ（`CustomMarathonAutoNext` による自動切り替え、`Esc` で中断）
- **プレイ補助＆Save Guard：** `AutoPlay`、`AllPerfect` に対応し、カスタム曲／補助モードの使用時は公式記録の保存・サーバーへのアップロード（`IsCanSendApiPlayEnd`、`IsCanSavePlayRecord`）を自動でブロック

## インストール方法

1. ゲームフォルダに **MelonLoader 0.7.3**（`net6` ランタイム）をインストールし、ゲームを一度起動して `MelonLoader\Il2CppAssemblies\` を生成します。
2. [リリース](https://github.com/magjangin/KALPA-custom-chart/releases/latest)からダウンロードした（または自分でビルドした）`KalpaCustomChartMod.dll` を `{GameDir}\Mods\` に入れます。
3. ゲームを起動すると、`{GameDir}\hwa\` と `{GameDir}\SaveCustomKey\config.txt` が自動生成されます。

## おすすめのサウンド設定

ゲームの **Settings → SOUND** で次の値に合わせることをおすすめします。音楽が大きすぎる、音がおかしいと感じたら、MOD の設定を変える前にまずこの値を試してください。括弧内は韓国語メニューでの名前です。

| 項目 | おすすめ |
| :--- | :--- |
| マスター音量 (`마스터 볼륨`) | 50 |
| システムBGM音量 (`시스템 BGM 볼륨`) | 50 |
| システム効果音音量 (`시스템 효과음 볼륨`) | 50 |
| プレイBGM音量 (`플레이 BGM 볼륨`) | 50 |
| バックグラウンド再生 (`백그라운드 사운드 재생`) | ON |
| プレイ効果音 (`플레이 효과음`) | ON |
| プレイ効果音音量 (`플레이 효과음 볼륨`) | 50 |
| サウンドバッファ (`사운드 버퍼`) | `(보통) 512` |

サウンドデバイス（`사운드 장치`）は実際に使うスピーカーやヘッドホンを選んでください。プレイ中の音楽だけを変えたいときはプレイBGM音量を、打撃音だけを変えたいときはプレイ効果音音量を動かします。

プレイを始めるたびに、MOD が現在の設定値をログ（MelonLoader のコンソール画面と `MelonLoader\Latest.log`）に `[SoundSettings]` として残します。おすすめと違う項目があれば、どれをいくつに変えればよいかも書きます（表示は韓国語）。画面には何も表示せず、ゲームの設定も変えません。

## カスタム曲のフォルダ構造（`{GameDir}\hwa\<SongFolder>\`）

```text
hwa/
  MyCustomSong/
    info.txt          # 曲名 / アーティスト / 難易度（韓・英・日・中のキーに対応、省略時は BMS / フォルダ名にフォールバック）
    chart.bms         # .bms / .bme / .bml / .kalpa.json / .json（最大 4 つの難易度スロット）
    music.ogg         # .ogg / .mp3 / .wav / .flac
    preview.ogg       # （任意）選曲プレビュー専用の音源
    cover.png         # （任意）ジャケット画像（cover / jacket / thumbnail を優先）
    cinema.mp4        # （任意）背景動画（.mp4 / .webm / .mov / .m4v）
```

## 設定ファイル（`{GameDir}\SaveCustomKey\config.txt`）

ゲームを再起動しなくても、保存後に次の楽曲へ入ると自動でホットリロードされます。  
オン／オフ（ブール）の値は `1/0`、`true/false`、`on/off`、`yes/no`、`enable/disable`、`켜짐/꺼짐`、`사용/미사용`、`참/거짓` などすべてに対応し、値の後に `#` または `//` のインラインコメントも書けます。

| セクション | 主なキー | デフォルト値 | 説明 |
| :--- | :--- | :--- | :--- |
| `[플레이]`（プレイ） | `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs` | `0`, `0`, `1`, `0` | オートプレイ、オールパーフェクト（どちらもゴースト・マルチプレイでは自動でオフ）、記録保存のブロック、オーディオオフセット（ms） |
| `[판정바]`（判定バー） | `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape`, `JudgmentBarSide` | `1`, `1`, `0`, `Center` | リアルタイム判定バーの表示・向き・形状（0～2）・位置 |
| `[키뷰어]`（キービューア） | `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor` | `1`, `#26BFD9D9`, `#141414A6`, `#FF4081E6` | 4K/5K リアルタイムキービューアとその色 |
| `[노트 효과]`（ノーツ効果） | `NoteSway`, `NoteSpeedChaos`, `Sudden`, `Hidden`, `FadeIn`, `FadeOut` | `0` | ノーツの揺れ・速度カオス・サドゥン・ヒドゥン・フェード（`Sudden`/`Hidden`/`FadeIn`/`FadeOut` はゲーム再起動時に自動で 0 にリセット） |
| `[시네마 / BGA]`（シネマ / BGA） | `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop` | `1`, `1.0`, `0`, `0` | カスタム背景動画の再生 |
| `[커스텀 노트 스킨]`（カスタムノーツスキン） | `CustomNotes` | `1` | `{GameDir}\CustomNotes\` の PNG ノーツスキンを適用 |
| `[커스텀 곡 마라톤]`（カスタム曲マラソン） | `CustomMarathon`, `CustomMarathonAutoNext` | `0`, `0` | カスタム曲の連続プレイと、リザルト画面の自動切り替え時間（秒） |
| `[진단]`（診断） | `DebugLog` | `0` | MelonLoader の詳細デバッグログ出力 |
| `[진단]`（診断） | `SmokeTest` | `0` | 無人チェック。`1` にして起動すると、無音でカスタム曲を 1 曲自動演奏し、ログに `[SmokeTest] PASS`/`FAIL` を残す（記録は保存されない） |

## ビルドと単体テスト

```powershell
# MOD のビルド + $(GameDir)\Mods\KalpaCustomChartMod.dll への自動配置
# （ゲームのパスが異なる場合は -p:GameDir="パス" または環境変数 KALPA_GAME_DIR を指定、配置を省略するには -p:SkipDeploy=true）
dotnet build mod/KalpaCustomChartMod.csproj -c Release

# 純粋モジュールの単体テスト（ゲームの DLL 不要、72/72 合格）
dotnet test tests/KalpaCustomChartMod.Tests/KalpaCustomChartMod.Tests.csproj -c Release
```

## ドキュメント

- [カスタム譜面＆設定の詳細ガイド](docs-ja/custom_chart_guide.md)
- [フックのパイプライン＆アーキテクチャ](docs-ja/hooks.md)
- [変更履歴（CHANGELOG）](CHANGELOG.md)

## 注意事項

- この MOD は、**正当に所有しているローカル PC 上のコピーで、個人的にカスタム譜面をプレイ・テストする目的**で制作されました。
- ゲームのオリジナルアセット・バイナリ・逆コンパイルのダンプはリポジトリに含めず、カスタム曲および補助機能の使用時は、オンライン記録のアップロードとローカルのベストスコアの上書きをブロックします。
