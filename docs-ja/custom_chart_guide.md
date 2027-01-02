[한국어](../docs/custom_chart_guide.md) · [English](../docs-en/custom_chart_guide.md) · [日本語](../docs-ja/custom_chart_guide.md) · [简体中文](../docs-zh-CN/custom_chart_guide.md)

> このドキュメントは韓国語版の翻訳です。

# KALPA Custom Chart Mod v1.8.1 使用ガイド

## 1. 基本的な使い方

1. `{GameDir}\hwa\` 配下に曲フォルダを作成し、譜面（`.bms`/`.bme`/`.bml`/`.json`）、音源（`.ogg`/`.mp3`/`.wav`/`.flac`）、ジャケット（`.png`/`.jpg`）、任意で背景動画（`.mp4`/`.webm`/`.mov`/`.m4v`）および `info.txt` を配置します。
2. ゲームを起動し、選曲画面（`ScenePlayList`）の末尾にある **`CUSTOM`** タブを選択します。
3. 4K / 5K モードと難易度を選び、通常曲とまったく同じようにプレイします。
4. カスタム曲プレイ中、または `BlockSave=1` / `AutoPlay=1` / `AllPerfect=1` のときは `IsCanSendApiPlayEnd()` と `IsCanSavePlayRecord()` が自動遮断され、公式記録・ランキングに影響を与えません。

---

## 2. 曲フォルダ構成 (`{GameDir}\hwa\<曲フォルダ>\`)

```text
hwa/
  Discotic Night/
    info.txt
    hwa2.bms
    music.ogg
    Thumbnail.png
    cinema.mp4       # (任意) シネマ / BGA 背景動画
```

### A. メタデータ (`info.txt` / `trackinfo.txt`)
- 半角コロン（`:`）と全角コロン（`：`）、韓・英・日・中のキーをすべてサポートします。
- `STARGAZER` スタイルの `cosmic = 8`、`stellar = 8`、`void = 8` 難易度行も自動認識します。

```text
곡 제목 : Discotic Night
아티스트 : 화영왕
난이도 : 8, 12, 16
```

### B. BMS / BME / BML フォーマット (`*.bms`, `*.bme`, `*.bml`)
- ティック基準（`time = tick * 240 / bpm`）で `#BPM`、`#BPMxx`、`02`（小節長）、`03`/`08`（変速）、`09`（`#STOPxx` 停止）を計算します。
- 2桁の BMS と 3桁の `hwa2.bms` の両方に対応します。文字コードは UTF-8、韓国語（949）、日本語（932）、中国語（936・950）を自動で判別します。
- ロングノートは 4 通りで書けます：キー音の名前（`hold 시작.wav`/`hold 끝.wav`、`홀드 시작`/`홀드 끝`、`Hold`/`Hold end`、`long start`/`long end`、`ホールド開始`/`ホールド終了`）、ロングノートチャンネル（`51`～`59`）、`#LNOBJ`、名前のない 3桁譜面の `002`/`003`。終点のないロングノートは単ノートになります。
- `#RANDOM`・`#SWITCH` の分岐は、常に同じ 1 つだけを読みます。
- 曲の音源を BGM チャンネル（`01`・`21`）で 0 秒より後に置いた譜面は、その分ノートを前にずらして合わせます。
- 1 フォルダーにつき、名前順で先頭の 4 譜面まで使います。

### C. JSON フォーマット (`*.kalpa.json`, `*.json`)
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

### D. シネマ / BGA 背景動画（任意）
- 対応拡張子: `.mp4`, `.webm`, `.mov`, `.m4v`
- 選択優先順位: `cinema`, `bga`, `video`, `mv`, `pv`, `bg`, `movie` の名称優先 → ファイル名に該当キーワードを含む → フォルダ内で最大の動画ファイル。
- 動画自体の音声は自動ミュートされ、FMOD BGM タイムラインと 250ms 以上ずれると自動同期されます。
- カスタム動画が読み込まれる際は、共用ビジュアルテーマの `BACKGROUND` パーツ読み込みをスキップして背景衝突と不要なメモリ使用を防ぎます。

---

## 3. 設定ファイル (`{GameDir}\SaveCustomKey\config.txt`)

- 保存すればゲームを終了しなくても次の曲へ入る際に自動反映されます。
- 旧バージョンの `config.txt` は起動時に `config.txt.bak` へバックアップされたあと、既存の値を維持したまま最新テンプレート（`ConfigVersion=7`）へ自動マイグレーションされます。
- **拡張ブーリアン対応:**
  - 真: `1`, `true`, `t`, `on`, `yes`, `y`, `enable`, `enabled`, `켜짐`, `켜기`, `사용`, `활성화`, `참`, `트루`
  - 偽: `0`, `false`, `f`, `off`, `no`, `n`, `disable`, `disabled`, `꺼짐`, `끄기`, `미사용`, `비활성화`, `거짓`, `폴스`
- **カラー形式対応（キービューア）:** `#RRGGBB`, `#RRGGBBAA`, `R,G,B,A`（0〜1 または 0〜255）、韓国語の色名（`시안`, `마젠타`, `노랑`, `빨강`, `파랑`, `초록`, `흰색`, `검정`, `주황`, `보라`, `분홍`, `하늘`, `민트`）。

### 主な設定項目
- **`[플레이]` (プレイ)**: `AutoPlay`, `AllPerfect`, `BlockSave`, `AudioOffsetMs`
- **`[판정바]` (判定バー)**: `EnableJudgmentBar`, `JudgmentBarVertical`, `JudgmentBarShape`（0=四角, 1=ピル, 2=ダイヤ）, `JudgmentBarRangeShape`（-1=追従）, `JudgmentBarSide`（`Left`/`Right`/`Center`）
- **`[키뷰어]` (キービューア)**: `EnableKeyViewer`, `KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor`（5K 中央レーン）
- **`[노트 흔들림]` (ノーツ揺れ)**: `NoteSway`, `NoteSwayAmplitude`, `NoteSwaySpeed`, `NoteSwayDamping`, `NoteSwayDampingTime`
- **`[노트 속도 카오스]` (ノーツ速度カオス)**: `NoteSpeedChaos`, `NoteSpeedChaosMin`, `NoteSpeedChaosMax`, `NoteSpeedChaosPerLane`
- **`[서든 / 히든 / 페이드]` (Sudden / Hidden / Fade)**: `Sudden`, `Hidden`, `LaneCoverSoftness`, `FadeIn`（`Start`/`Length`）, `FadeOut`（`Start`/`Length`）  
  *(ゲーム再起動時、`Sudden`/`Hidden`/`FadeIn`/`FadeOut` は安全のため自動で `0` に初期化されます。)*
- **`[시네마 / BGA]` (シネマ / BGA)**: `EnableCinema`, `CinemaOpacity`, `CinemaOffsetMs`, `CinemaLoop`
- **`[진단]` (診断)**: `DebugLog`, `SmokeTest`
