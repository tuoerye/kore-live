# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**曲を分けて聴く。** Kore Live は Windows 向けのローカル・リアルタイム音源分離デスクトップアプリです。再生中の曲を 7 つの楽器トラックに分け、フェーダー、ミュート、ソロで即座にリミックスできます。推論はすべて端末上で完結し、音声はアップロードされません。

> ソースコードは MIT ライセンスです。**モデルの重みはこのリポジトリに含まれず、MIT ライセンスでもありません**。重みは EXE インストーラーとともに配布されます。[Releases](https://github.com/tuoerye/kore-live/releases) をご覧ください。モデルの重みには『Kore コミュニティモデルライセンス 1.0』（個人利用は無料、商用利用は許諾が必要）が適用されます。詳しくは [MODEL_LICENSE.md](MODEL_LICENSE.md) をご覧ください。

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
- UI は 11 言語、ダーク／ライトテーマ（システム連動）、システム言語への追従に対応。初回起動時にはアプリ情報ページが開き、コミュニティモデルライセンスに同意するチェックを入れてからメイン画面へ進みます。設定画面からライセンスを閲覧できます。公式サイトおよびモバイルアプリへの案内を設定画面下部に搭載しています。
- 本リポジトリは現在**ソースコード**のみです。モデルの重みを同梱した正式インストーラーは、モデル学習の完了後に本リポジトリの **Releases** で公開予定です。重みの単体配布は行いません。

## 動作環境

- Windows 10 1809（build 17763）以降 / Windows 11、x64。
- AVX2 と FMA に対応した x64 プロセッサが必要です。
- GPU モード：Vulkan 対応のディスクリート GPU と最新のグラフィックドライバーが必要です。高品質な 7stems と Erhu モデルは GPU モードで動作します。
- CPU モードの最低要件：8 コア 16 スレッド級以上の比較的新しい x64 プロセッサ（Intel Core i7-12700 / AMD Ryzen 7 5800X 以上、ノート PC は Intel Core i7-12700H / AMD Ryzen 7 6800H 以上）。旧式のデュアルコア・クアッドコアや低電圧ノート PC は CPU モードのリアルタイム要件を満たしません。Vulkan 対応のディスクリート GPU を搭載した環境でご利用ください。
- メモリ：最低 8 GB、16 GB 推奨。実際の動作は GPU／ドライバーと選択したモデルによって異なります。

## ダウンロードと使い方

GitHub Releases から `KoreLive-Windows-x64-Setup.exe` をダウンロードしてください。インストーラーにはランタイム、VB-CABLE ドライバーのインストール用コピー（その仮想オーディオドライバーが未導入のときのみインストール）、および許諾済みのモデルの重みが含まれます。初回起動時はアプリ情報ページでコミュニティモデルライセンスを読み、チェックを入れて同意すると続行できます。その他のモバイル向け楽器分離（ボーカル、ギター、ベース、ドラム、ピアノ、ディーズ、エールフー、グージョン、グーチン、ピーパ、フールースー、スオナー、シャオ、ヤンチン、サックス、アコーディオン、クラリネット、ハンドパン、ハーモニカ、ハープ、トランペット、フルート）は公式サイトから入手できます。

公式サイト：<https://www.korepocket.com/> · お問い合わせ：<support@korepocket.com>

## ソースからビルド

モデルの重みはリポジトリに含まれません。ビルド前に、ライセンスに従って `.gguf` ファイルを用意し `models/` に配置してください（ファイル名、サイズ、SHA-256 は [models/README.md](../models/README.md) を参照）。ビルド環境と手順は [windows/README.md](../windows/README.md) をご覧ください。

```powershell
.\windows\publish.ps1
```

Visual Studio 2022 以降（Desktop development with C++）、CMake、.NET 8 SDK、Vulkan SDK、Inno Setup 6 が必要です。ビルドスクリプトは VB-CABLE、Eigen、OpenBLAS などの依存関係を公式配布元からダウンロードして検証します。モデルファイルは事前に用意してください。

## ライセンスと範囲

| 対象 | ライセンス | 説明 |
| --- | --- | --- |
| アプリのソースコード、エンジン適応コード、ビルドスクリプト | [MIT](../LICENSE) | 上流 Separatit（© 2026 Yihui Xiong）の著作権表示を保持。自由な使用、改変、再配布、商用利用が可能 |
| ビルド済みインストーラーに含まれる第三者コンポーネント | それぞれのライセンス | [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) と `../windows/licenses/` を参照 |
| Kore Live 7stems / Erhu / SCNet などのモデルの重み | Kore コミュニティモデルライセンス 1.0 | **オープンソースライセンスではありません**。中国語版が優先。個人は無料（プラットフォーム広告、投げ銭、会員、収益分配を含む）、法人および商用利用は書面による許諾が必要。重みの再配布、オンライン分離サービス、競合モデルの学習は禁止。全文は `../licenses/models/zh-Hans.txt` と他 10 言語の翻訳を参照 |

モデルライセンスとコードライセンスは独立しています。商用製品やサービスに利用する前に、両方のライセンスがその用途をカバーしているか確認してください。

## 謝辞

- [Separatit](https://github.com/open-string/Separatit)（© 2026 Yihui Xiong、MIT）および上流の [SubRoformer](https://github.com/ArchiMickey/SubRoformer)、[ggml](https://github.com/ggml-org/ggml)、[SCNet](https://github.com/starrytong/SCNet) などのオープンソース活動。
- [VB-Audio](https://vb-audio.com/) の VB-CABLE。
- すべてのモデルは本プロジェクトが自ら学習／適応したもので、学習データと重みはリポジトリに含まれません。
