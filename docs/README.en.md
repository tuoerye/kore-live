# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**Take a song apart.** Kore Live is a local, real-time music source separation desktop app for Windows. It splits the song that is playing into seven instrument stems, and you can remix them instantly with faders, mute and solo. All inference runs on your own machine; audio is never uploaded.

**[Download Windows x64 installer](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Release notes](https://github.com/tuoerye/kore-live/releases/latest) · [Website](https://www.korepocket.com/)

| Platform | Separation models | Runtime | License |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** (7 stems) · **Erhu** (erhu / backing) | On-device inference · Vulkan GPU or CPU · audio never uploaded | Code MIT · model weights under Community Model License 1.0 |

Measured latency (Core Ultra 7 265K + RTX 4070 SUPER): GPU mode output latency is about 0.34 s (per-step p95 about 36–49 ms); CPU mode is about 1.47–1.54 s (per-step p95 about 0.41–0.47 s). Both sustain 1.0x real time; see [measured performance](performance.md).

Agent guide [AGENTS.md](../AGENTS.md) · Machine summary [llms.txt](../llms.txt) · Models manifest [models.json](../models/models.json) · Weights & checksums [models/README.md](../models/README.md) · Build from source [windows/README.md](../windows/README.md) · Model license [MODEL_LICENSE.md](MODEL_LICENSE.md) · Local CLI / MCP [mcp-server.md](mcp-server.md)

> The source code is licensed under MIT. Model weights are governed by the Kore Community Model License 1.0 (free for personal use; commercial use requires authorization). See [MODEL_LICENSE.md](MODEL_LICENSE.md).

## Screenshots

Light theme shown; the theme and interface language can both be changed in the app or set to follow the system.

| 7stems · Simplified Chinese | 7stems · English | Erhu · Simplified Chinese | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="7stems main window (Simplified Chinese)"> | <img src="screenshots/7stems-en.png" width="210" alt="7stems main window (English)"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Erhu main window (Simplified Chinese)"> | <img src="screenshots/erhu-en.png" width="210" alt="Erhu main window (English)"> |

<details>
<summary>Show the expanded 7stems Spatial Audio panel (Simplified Chinese / English)</summary>

| Simplified Chinese | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="7stems Spatial Audio (Simplified Chinese)"> | <img src="screenshots/spatial-en.png" width="360" alt="7stems Spatial Audio (English)"> |

</details>

## Current version

- Windows x64 (Windows 10 1809+ / Windows 11), WPF (.NET 8) + native local inference engine (Vulkan GPU / CPU).
- Available models: **7stems** (vocals, bass, drums, other, electric guitar, acoustic guitar, piano) and **Erhu** (erhu / backing).
- GPU mode runs the 7stems and Erhu models. CPU mode runs the lightweight SCNet companion models for 7stems and Erhu; audio quality is slightly lower and speed is slower, and Settings recommends GPU.
- When the GPU cannot keep up, the engine steps down automatically tier by tier; if even the lightest GPU tier falls short, it switches to the CPU companion model without manual settings.
- UI in 11 languages, dark/light theme (follow system), and follow-system language; the About page opens on first launch, and you must check the box to agree to the community model license before entering the main window; an in-app license viewer is available in Settings; links to the official website and mobile apps are at the bottom of Settings.
- This repository includes the source code and the model weights under `models/`; the official installer with bundled weights is available under **Releases**.

## System requirements

- Windows 10 1809 (build 17763) or later / Windows 11, x64.
- Requires an x64 processor with AVX2 and FMA support.
- GPU mode: a discrete Vulkan-capable graphics card with current vendor drivers; the high-quality 7stems and Erhu models run in GPU mode.
- CPU mode minimum: a recent 8-core/16-thread-class x64 processor (Intel Core i7-12700 / AMD Ryzen 7 5800X or higher; laptops: Intel Core i7-12700H / AMD Ryzen 7 6800H or higher). Older dual-core, quad-core or low-power laptops do not meet the real-time requirement for CPU mode; use a device with a Vulkan-capable discrete GPU instead.
- Memory: 8 GB minimum, 16 GB recommended; actual usability depends on your GPU/driver and the selected model.

## Download and use

Download `KoreLive-Windows-x64-Setup-1.0.1.exe` from GitHub Releases. The installer bundles the runtime, a copy of the VB-CABLE driver installer (installed only when that virtual audio driver is missing) and licensed model weights. On first launch, read and check the box to agree to the community model license on the About page to continue. More mobile instrument separation is available (vocals, guitar, bass, drums, piano, dizi, erhu, guzheng, guqin, pipa, hulusi, suona, xiao, yangqin, saxophone, accordion, clarinet, handpan, harmonica, harp, trumpet, flute); visit our official website.

Website: <https://www.korepocket.com/> · Contact: <support@korepocket.com>

## Build from source

Before building, note that the `.gguf` weights are included in `models/` (file names, sizes and SHA-256 are listed in [models/README.md](../models/README.md)). Build environment and steps: [windows/README.md](../windows/README.md).

```powershell
.\windows\publish.ps1
```

Requires Visual Studio 2022+ (Desktop development with C++), CMake, .NET 8 SDK, Vulkan SDK and Inno Setup 6. The build script downloads and verifies VB-CABLE, Eigen, OpenBLAS and other dependencies from official sources; the build uses the model files included in the repository.

## License and boundaries

| Component | License | Notes |
| --- | --- | --- |
| Application source code, engine adaptation code, build scripts | [MIT](../LICENSE) | Free to use, modify, redistribute and use commercially |
| Third-party components included in the prebuilt installer | Their own licenses | See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and `../windows/licenses/` |
| Kore Live 7stems / Erhu / SCNet model weights | Kore Community Model License 1.0 | **Not an open-source license**; the Chinese text prevails. Free for individuals (including platform ads, tips, memberships and revenue sharing); organizations and commercial use require written authorization; no redistribution of weights, online separation services or training competing models. Full text in `../licenses/models/zh-Hans.txt` and 10 other translations |

The model license and the code license are independent; before using this project in a commercial product or service, confirm that both cover your intended use.

## Acknowledgements

- [Separatit](https://github.com/open-string/Separatit) (© 2026 Yihui Xiong, MIT) and its upstream projects [SubRoformer](https://github.com/ArchiMickey/SubRoformer), [ggml](https://github.com/ggml-org/ggml), [SCNet](https://github.com/starrytong/SCNet) and other open-source work.
- VB-CABLE by [VB-Audio](https://vb-audio.com/).
- All models were trained/adapted by this project; weights are distributed with the repository under the Kore Community Model License 1.0.
