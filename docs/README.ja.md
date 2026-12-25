# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**曲を分けて聴く。** Kore Live は Windows 向けのローカル・リアルタイム音源分離デスクトップアプリです。再生中の曲を 7 つの楽器トラックに分け、フェーダー、ミュート、ソロで即座にリミックスできます。推論はすべて端末上で完結し、音声はアップロードされません。

**[Windows x64 インストーラーをダウンロード](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [リリースノート](https://github.com/tuoerye/kore-live/releases/latest) · [公式サイト](https://www.korepocket.com/)

| 対応環境 | 分離モデル | 実行方式 | ライセンス |
| --- | --- | --- | --- |
| Windows 10 1809 以降 / 11 · x64 | **7stems**（7 トラック） · **Erhu**（二胡／伴奏） | 端末内推論 · Vulkan GPU または CPU · 音声はアップロードしません | コード MIT · モデル重みはコミュニティモデルライセンス 1.0 |

実測レイテンシー（Core Ultra 7 265K + RTX 4070 SUPER）：GPU モードの出力遅延は約 0.34 秒（1 ステップ p95 約 36–49 ms）、CPU モードは約 1.47–1.54 秒（1 ステップ p95 約 0.41–0.47 秒）。いずれも 1.0x のリアルタイム動作を維持します。詳細は [実測性能](performance.md) を参照。

エージェント向けガイド [AGENTS.md](../AGENTS.md) · 機械可読要約 [llms.txt](../llms.txt) · モデル一覧 [models/models.json](../models/models.json) · 重みとチェックサム [models/README.md](../models/README.md) · ソースからビルド [windows/README.md](../windows/README.md) · モデルライセンス [MODEL_LICENSE.md](MODEL_LICENSE.md) · ローカル CLI / MCP [mcp-server.md](mcp-server.md)

> ソースコードは MIT ライセンスです。モデルの重みには『Kore コミュニティモデルライセンス 1.0』（個人利用は無料、商用利用は許諾が必要）が適用されます。詳しくは [MODEL_LICENSE.md](MODEL_LICENSE.md) をご覧ください。

## 画面プレビュー

ライトテーマの画面です。テーマと表示言語はアプリ内で切り替えられ、システム設定に追従させることもできます。

| 7stems · 簡体字中国語 | 7stems · English | Erhu · 簡体字中国語 | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="7stems メイン画面（簡体字中国語）"> | <img src="screenshots/7stems-en.png" width="210" alt="7stems メイン画面（English）"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Erhu メイン画面（簡体字中国語）"> | <img src="screenshots/erhu-en.png" width="210" alt="Erhu メイン画面（English）"> |

<details>
<summary>7stems の空間オーディオパネルを展開して表示（簡体字中国語 / English）</summary>

| 簡体字中国語 | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="7stems 空間オーディオ（簡体字中国語）"> | <img src="screenshots/spatial-en.png" width="360" alt="7stems 空間オーディオ（English）"> |

</details>

## 現在のバージョン

- Windows x64（Windows 10 1809 以降 / Windows 11）、WPF (.NET 8) + ローカルネイティブ推論エンジン（Vulkan GPU / CPU）。
- 利用可能なモデル：**7stems**（ボーカル、ベース、ドラム、その他楽器、エレキギター、アコースティックギター、ピアノの 7 トラック）と **Erhu**（二胡／伴奏）。
- GPU モードでは 7stems と Erhu モデルを実行します。CPU モードでは 7stems と Erhu 用の軽量な SCNet 付随モデルを実行し、音質はやや低く速度も遅いため、設定画面で GPU 優先を案内しています。
- GPU の処理能力が追いつかない場合は自動で段階的に負荷を下げ、最も軽い設定でも不足する場合は CPU の付随モデルへ自動的に切り替えます（設定操作は不要）。
- UI は 11 言語、ダーク／ライトテーマ（システム連動）、システム言語への追従に対応。初回起動時にはアプリ情報ページが開き、コミュニティモデルライセンスに同意するチェックを入れてからメイン画面へ進みます。設定画面からライセンスを閲覧できます。公式サイトおよびモバイルアプリへの案内を設定画面下部に搭載しています。
- 本リポジトリには**ソースコード**と `models/` 配下のモデルの重みが含まれます。モデルの重みを同梱した正式インストーラーは本リポジトリの **Releases** で公開済みです。

## 動作環境

- Windows 10 1809（build 17763）以降 / Windows 11、x64。
- AVX2 と FMA に対応した x64 プロセッサが必要です。
- GPU モード：Vulkan 対応のディスクリート GPU と最新のグラフィックドライバーが必要です。高品質な 7stems と Erhu モデルは GPU モードで動作します。
- CPU モードの最低要件：8 コア 16 スレッド級以上の比較的新しい x64 プロセッサ（Intel Core i7-12700 / AMD Ryzen 7 5800X 以上、ノート PC は Intel Core i7-12700H / AMD Ryzen 7 6800H 以上）。旧式のデュアルコア・クアッドコアや低電圧ノート PC は CPU モードのリアルタイム要件を満たしません。Vulkan 対応のディスクリート GPU を搭載した環境でご利用ください。
- メモリ：最低 8 GB、16 GB 推奨。実際の動作は GPU／ドライバーと選択したモデルによって異なります。

## ダウンロードと使い方

GitHub Releases から `KoreLive-Windows-x64-Setup-1.0.1.exe` をダウンロードしてください。インストーラーにはランタイム、VB-CABLE ドライバーのインストール用コピー（その仮想オーディオドライバーが未導入のときのみインストール）、および許諾済みのモデルの重みが含まれます。初回起動時はアプリ情報ページでコミュニティモデルライセンスを読み、チェックを入れて同意すると続行できます。その他のモバイル向け楽器分離（ボーカル、ギター、ベース、ドラム、ピアノ、ディーズ、エールフー、グージョン、グーチン、ピーパ、フールースー、スオナー、シャオ、ヤンチン、サックス、アコーディオン、クラリネット、ハンドパン、ハーモニカ、ハープ、トランペット、フルート）は公式サイトから入手できます。

公式サイト：<https://www.korepocket.com/> · お問い合わせ：<support@korepocket.com>

## ソースからビルド

ビルド前に、`models/` にリポジトリ同梱の `.gguf` ファイルがあることを確認してください（ファイル名、サイズ、SHA-256 は [models/README.md](../models/README.md) を参照）。ビルド環境と手順は [windows/README.md](../windows/README.md) をご覧ください。

```powershell
.\windows\publish.ps1
```

Visual Studio 2022 以降（Desktop development with C++）、CMake、.NET 8 SDK、Vulkan SDK、Inno Setup 6 が必要です。ビルドスクリプトは VB-CABLE、Eigen、OpenBLAS などの依存関係を公式配布元からダウンロードして検証します。ビルドにはリポジトリ同梱のモデルファイルをそのまま使用します。

## ライセンスと範囲

| 対象 | ライセンス | 説明 |
| --- | --- | --- |
| アプリのソースコード、エンジン適応コード、ビルドスクリプト | [MIT](../LICENSE) | 自由な使用、改変、再配布、商用利用が可能 |
| ビルド済みインストーラーに含まれる第三者コンポーネント | それぞれのライセンス | [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) と `../windows/licenses/` を参照 |
| Kore Live 7stems / Erhu / SCNet などのモデルの重み | Kore コミュニティモデルライセンス 1.0 | **オープンソースライセンスではありません**。中国語版が優先。個人は無料（プラットフォーム広告、投げ銭、会員、収益分配を含む）、法人および商用利用は書面による許諾が必要。重みの再配布、オンライン分離サービス、競合モデルの学習は禁止。全文は `../licenses/models/zh-Hans.txt` と他 10 言語の翻訳を参照 |

モデルライセンスとコードライセンスは独立しています。商用製品やサービスに利用する前に、両方のライセンスがその用途をカバーしているか確認してください。

## 謝辞

- [Separatit](https://github.com/open-string/Separatit)（© 2026 Yihui Xiong、MIT）および上流の [SubRoformer](https://github.com/ArchiMickey/SubRoformer)、[ggml](https://github.com/ggml-org/ggml)、[SCNet](https://github.com/starrytong/SCNet) などのオープンソース活動。
- [VB-Audio](https://vb-audio.com/) の VB-CABLE。
- すべてのモデルは本プロジェクトが自ら学習／適応したもので、重みはリポジトリに含まれ、『Kore コミュニティモデルライセンス 1.0』に基づいて提供されます。
