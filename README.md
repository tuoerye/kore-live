# <img src="docs/assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](README.md) | [繁體中文](docs/README.zh-Hant.md) | [English](docs/README.en.md) | [日本語](docs/README.ja.md) | [한국어](docs/README.ko.md) | [Español](docs/README.es.md) | [Français](docs/README.fr.md) | [Deutsch](docs/README.de.md) | [Русский](docs/README.ru.md) | [Português](docs/README.pt-BR.md) | [العربية](docs/README.ar.md)

**把歌拆开听。** Kore Live 是面向 Windows 的本地实时音源分离桌面应用：把正在播放的歌曲拆成七轨乐器，用推子、静音和独奏即时重混；所有推理在本机完成，不上传音频。

**[下载 Windows x64 安装包](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Release 说明](https://github.com/tuoerye/kore-live/releases/latest) · [官网](https://www.korepocket.com/)

| 平台 | 可分离模型 | 运行方式 | 许可 |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** 七轨 · **Erhu** 二胡 / 伴奏 | 本机推理 · Vulkan GPU 或 CPU · 音频不上传 | 代码 MIT · 模型权重社区许可 1.0 |

实测延迟（Core Ultra 7 265K + RTX 4070 SUPER）：GPU 模式输出延迟约 0.34 秒（单步 p95 约 36–49 ms）；CPU 模式约 1.47–1.54 秒（单步 p95 约 0.41–0.47 秒）；均维持 1.0x 实时，详见 [性能实测](docs/performance.md)。

智能体指南 [AGENTS.md](AGENTS.md) · 机器摘要 [llms.txt](llms.txt) · 模型清单 [models/models.json](models/models.json) · 权重与校验值 [models/README.md](models/README.md) · 源码构建 [windows/README.md](windows/README.md) · 模型许可 [docs/MODEL_LICENSE.md](docs/MODEL_LICENSE.md) · 本地 CLI / MCP [docs/mcp-server.md](docs/mcp-server.md)

> 源代码采用 MIT 许可；模型权重适用《Kore 社区模型许可协议 1.0》（个人免费、商业使用须授权），详见 [MODEL_LICENSE.md](docs/MODEL_LICENSE.md)。

## 界面预览

以下为浅色主题界面；主题与界面语言均可在软件内切换，也可跟随系统。

| 7stems · 简体中文 | 7stems · English | Erhu · 简体中文 | Erhu · English |
| --- | --- | --- | --- |
| <img src="docs/screenshots/7stems-zh-Hans.png" width="210" alt="7stems 主界面（简体中文）"> | <img src="docs/screenshots/7stems-en.png" width="210" alt="7stems 主界面（English）"> | <img src="docs/screenshots/erhu-zh-Hans.png" width="210" alt="Erhu 主界面（简体中文）"> | <img src="docs/screenshots/erhu-en.png" width="210" alt="Erhu 主界面（English）"> |

<details>
<summary>展开查看 7stems 空间音频面板（简体中文 / English）</summary>

| 简体中文 | English |
| --- | --- |
| <img src="docs/screenshots/spatial-zh-Hans.png" width="360" alt="7stems 空间音频（简体中文）"> | <img src="docs/screenshots/spatial-en.png" width="360" alt="7stems 空间音频（English）"> |

</details>

## 当前版本

- Windows x64（Windows 10 1809+ / Windows 11），WPF (.NET 8) + 本地原生推理引擎（Vulkan GPU / CPU）。
- 可分离模型：**7stems**（七轨：人声、贝斯、鼓、其他乐器、电吉他、木吉他、钢琴）与 **Erhu**（二胡 / 伴奏）。
- GPU 模式运行 7stems 与 Erhu 模型；CPU 模式运行 7stems 与 Erhu 的轻量 SCNet 伴生模型，音质略低、速度较慢，设置页会提示优先使用 GPU。
- 显卡算力不足时会自动逐档降载，仍不够则自动改用 CPU 伴生模型，无需手动切换设置。
- 界面支持 11 种语言、深色/浅色主题（跟随系统）、跟随系统语言；首次启动会打开关于页，勾选同意社区模型许可协议后进入主界面，设置页内置模型许可查阅；官网与移动端 App 指引位于设置页底部。
- 本仓库包含源码与 `models/` 目录下的模型权重；带模型权重的正式安装包已发布于本仓库 **Releases**。

## 系统要求

- Windows 10 1809（build 17763）或更高 / Windows 11，x64。
- 处理器需支持 AVX2 与 FMA 指令集。
- GPU 模式：支持 Vulkan 的独立显卡及最新显卡驱动；高质量 7stems 与 Erhu 模型在 GPU 模式下运行。
- CPU 模式最低：8 核 16 线程级别及以上的较新 x64 处理器（Intel Core i7-12700 / AMD Ryzen 7 5800X 或更高；笔记本对应 Intel Core i7-12700H / AMD Ryzen 7 6800H 或更高）。老款双核、四核或低电压笔记本不满足 CPU 模式的实时要求，请改用带 Vulkan 独立显卡的设备。
- 内存：最低 8 GB，建议 16 GB；实际可用性取决于显卡/驱动与所选模型。

## 下载与使用

从 GitHub Releases 下载 `KoreLive-Windows-x64-Setup-1.0.1.exe`。安装包已内置运行时、虚拟声卡驱动的安装副本（仅在系统缺少该驱动时安装）与获授权的模型权重。首次启动需在关于页阅读并勾选同意社区模型许可协议后继续。更多移动端乐器分离（人声、吉他、贝斯、鼓、钢琴、笛子、二胡、古筝、古琴、琵琶、葫芦丝、唢呐、箫、扬琴、萨克斯、手风琴、单簧管、手碟、口琴、竖琴、小号、长笛），可访问官网获取。

官网：<https://www.korepocket.com/> · 联系：<support@korepocket.com>

## 从源码构建

源码构建前，请确认 `models/` 中已有仓库附带的 `.gguf` 权重（文件名、大小、SHA-256 见 [models/README.md](models/README.md)）。构建环境与步骤见 [windows/README.md](windows/README.md)。

```powershell
.\windows\publish.ps1
```

需要 Visual Studio 2022+（Desktop development with C++）、CMake、.NET 8 SDK、Vulkan SDK、Inno Setup 6。构建脚本会从官方地址下载并校验 VB-CABLE 压缩包、Eigen、OpenBLAS 等依赖；构建直接使用仓库自带的模型文件。

## 许可与边界

| 内容 | 许可 | 说明 |
| --- | --- | --- |
| 应用程序源代码、引擎适配代码、构建脚本 | [MIT](LICENSE) | 可自由使用、修改、再分发、商用 |
| 预编译安装包内包含的第三方组件 | 各自许可 | 见 [THIRD_PARTY_NOTICES.md](docs/THIRD_PARTY_NOTICES.md) 与 `windows/licenses/` |
| Kore Live 7stems / Erhu / SCNet 等模型权重 | 《Kore 社区模型许可协议 1.0》 | **非开源许可**，中文为准；个人免费（含平台广告/打赏/会员/流量分成），商业机构及商业使用须书面授权；不得再分发权重或用于在线服务/训练竞品。全文见 `licenses/models/zh-Hans.txt` 与其他 10 种译本 |

模型许可与代码许可相互独立；将本项目用于商业产品或服务前，请先确认两项许可分别覆盖你的使用方式。

## 致谢

- [Separatit](https://github.com/open-string/Separatit)（© 2026 Yihui Xiong，MIT）与其上游 [SubRoformer](https://github.com/ArchiMickey/SubRoformer)、[ggml](https://github.com/ggml-org/ggml)、[SCNet](https://github.com/starrytong/SCNet) 等开源工作。
- [VB-Audio](https://vb-audio.com/) 的 VB-CABLE。
- 所有模型为本项目自行训练/适配，权重随仓库分发并按《Kore 社区模型许可协议 1.0》授权。
