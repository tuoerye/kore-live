# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**把歌拆開聽。** Kore Live 是面向 Windows 的本機即時音源分離桌面應用程式：把正在播放的歌曲拆成七軌樂器，用推桿、靜音和獨奏即時重混；所有推論都在本機完成，不上傳音訊。

**[下載 Windows x64 安裝程式](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Release 說明](https://github.com/tuoerye/kore-live/releases/latest) · [官網](https://www.korepocket.com/)

| 平台 | 可分離模型 | 執行方式 | 授權 |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** 七軌 · **Erhu** 二胡 / 伴奏 | 本機推論 · Vulkan GPU 或 CPU · 音訊不上傳 | 程式碼 MIT · 模型權重社群授權 1.0 |

實測延遲（Core Ultra 7 265K + RTX 4070 SUPER）：GPU 模式輸出延遲約 0.34 秒（單步 p95 約 36–49 ms）；CPU 模式約 1.47–1.54 秒（單步 p95 約 0.41–0.47 秒）；皆維持 1.0x 即時，詳見 [效能實測](performance.md)。

代理指南 [AGENTS.md](../AGENTS.md) · 機器摘要 [llms.txt](../llms.txt) · 模型清單 [models/models.json](../models/models.json) · 權重與校驗值 [models/README.md](../models/README.md) · 從原始碼建置 [windows/README.md](../windows/README.md) · 模型授權 [MODEL_LICENSE.md](MODEL_LICENSE.md) · 本機 CLI／MCP [mcp-server.md](mcp-server.md)

> 原始碼採用 MIT 授權；模型權重適用《Kore 社群模型授權協議 1.0》（個人免費、商業使用須授權），詳見 [MODEL_LICENSE.md](MODEL_LICENSE.md)。

## 介面預覽

以下為淺色主題介面；主題與介面語言均可在軟體內切換，也可跟隨系統。

| 7stems · 簡體中文 | 7stems · English | Erhu · 簡體中文 | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="7stems 主畫面（簡體中文）"> | <img src="screenshots/7stems-en.png" width="210" alt="7stems 主畫面（English）"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Erhu 主畫面（簡體中文）"> | <img src="screenshots/erhu-en.png" width="210" alt="Erhu 主畫面（English）"> |

<details>
<summary>展開查看 7stems 空間音訊面板（簡體中文 / English）</summary>

| 簡體中文 | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="7stems 空間音訊（簡體中文）"> | <img src="screenshots/spatial-en.png" width="360" alt="7stems 空間音訊（English）"> |

</details>

## 目前版本

- Windows x64（Windows 10 1809+ / Windows 11），WPF (.NET 8) + 本機原生推論引擎（Vulkan GPU / CPU）。
- 可分離模型：**7stems**（七軌：人聲、貝斯、鼓、其他樂器、電吉他、木吉他、鋼琴）與 **Erhu**（二胡 / 伴奏）。
- GPU 模式執行 7stems 與 Erhu 模型；CPU 模式執行 7stems 與 Erhu 的輕量 SCNet 伴生模型，音質略低、速度較慢，設定頁會提示優先使用 GPU。
- 顯示卡算力不足時會自動逐檔降載，仍不夠則自動改用 CPU 伴生模型，無需手動切換設定。
- 介面支援 11 種語言、深色/淺色主題（跟隨系統）、跟隨系統語言；首次啟動會開啟關於頁，須勾選同意社群模型授權協議後進入主介面，設定頁內建模型授權查閱；官網與行動端 App 指引位於設定頁底部。
- 本倉庫包含原始碼與 `models/` 目錄下的模型權重；含模型權重的正式安裝包已發布於本倉庫 **Releases**。

## 系統需求

- Windows 10 1809（build 17763）或更新版本 / Windows 11，x64。
- 處理器需支援 AVX2 與 FMA 指令集。
- GPU 模式：支援 Vulkan 的獨立顯示卡及最新顯示卡驅動；高品質 7stems 與 Erhu 模型在 GPU 模式下執行。
- CPU 模式最低：8 核 16 執行緒級別及以上的較新 x64 處理器（Intel Core i7-12700 / AMD Ryzen 7 5800X 或更高；筆電對應 Intel Core i7-12700H / AMD Ryzen 7 6800H 或更高）。老款雙核、四核或低電壓筆電不符合 CPU 模式的即時要求，請改用配備 Vulkan 獨立顯示卡的裝置。
- 記憶體：最低 8 GB，建議 16 GB；實際可用性取決於顯示卡/驅動與所選模型。

## 下載與使用

從 GitHub Releases 下載 `KoreLive-Windows-x64-Setup-1.0.1.exe`。安裝包已內建執行階段、虛擬音效卡驅動的安裝副本（僅在系統缺少該驅動時安裝）與獲授權的模型權重。首次啟動需在關於頁閱讀並勾選同意社群模型授權協議後繼續。更多行動裝置樂器分離（人聲、吉他、貝斯、鼓、鋼琴、笛子、二胡、古箏、古琴、琵琶、葫蘆絲、嗩吶、簫、揚琴、薩克斯、手風琴、單簧管、手碟、口琴、豎琴、小號、長笛），可訪問官網獲取。

官網：<https://www.korepocket.com/> · 聯絡：<support@korepocket.com>

## 從原始碼建置

從原始碼建置前，請確認 `models/` 中已有倉庫附帶的 `.gguf` 權重（檔案名稱、大小、SHA-256 見 [models/README.md](../models/README.md)）。建置環境與步驟見 [windows/README.md](../windows/README.md)。

```powershell
.\windows\publish.ps1
```

需要 Visual Studio 2022+（Desktop development with C++）、CMake、.NET 8 SDK、Vulkan SDK、Inno Setup 6。建置腳本會從官方位址下載並校驗 VB-CABLE 壓縮檔、Eigen、OpenBLAS 等相依套件；建置直接使用倉庫自帶的模型檔案。

## 授權與邊界

| 內容 | 授權 | 說明 |
| --- | --- | --- |
| 應用程式原始碼、引擎適配程式碼、建置腳本 | [MIT](../LICENSE) | 可自由使用、修改、再散布、商用 |
| 預編譯安裝包內包含的第三方元件 | 各自授權 | 見 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 與 `../windows/licenses/` |
| Kore Live 7stems / Erhu / SCNet 等模型權重 | 《Kore 社群模型授權協議 1.0》 | **非開源授權**，以中文為準；個人免費（含平台廣告/打賞/會員/流量分成），商業機構及商業使用須書面授權；不得再散布權重或用於線上服務/訓練競品。全文見 `../licenses/models/zh-Hans.txt` 與其他 10 種譯本 |

模型授權與程式碼授權相互獨立；將本專案用於商業產品或服務前，請先確認兩項授權分別涵蓋你的使用方式。

## 致謝

- [Separatit](https://github.com/open-string/Separatit)（© 2026 Yihui Xiong，MIT）與其上游 [SubRoformer](https://github.com/ArchiMickey/SubRoformer)、[ggml](https://github.com/ggml-org/ggml)、[SCNet](https://github.com/starrytong/SCNet) 等開源工作。
- [VB-Audio](https://vb-audio.com/) 的 VB-CABLE。
- 所有模型為本專案自行訓練/適配，權重隨倉庫分發並依《Kore 社群模型授權協議 1.0》授權。
