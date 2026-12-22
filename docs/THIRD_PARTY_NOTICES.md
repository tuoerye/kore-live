# Third-party notices

Kore Live 的应用程序源代码采用 [MIT License](../LICENSE)；引擎中包含的第三方组件和随安装包分发的第三方二进制按其各自许可证授权。模型权重位于仓库 `models/` 目录，适用单独的《Kore 社区模型许可协议 1.0》（见 [MODEL_LICENSE.md](MODEL_LICENSE.md)）。VB-CABLE 不存入源码仓库，只在官方安装包构建/分发时按 VB-Audio 的条款附带。

| 组件 | 位置 / 用途 | 许可证与声明 |
| --- | --- | --- |
| [Separatit](https://github.com/open-string/Separatit) | 本项目源自其 Windows 实现，保留原 MIT 版权声明 | MIT，© 2026 Yihui Xiong，见 [LICENSE](../LICENSE) |
| [ggml](https://github.com/ggml-org/ggml)，含 SubRoformer 自定义算子补丁 | `engine/ggml_custom/` | MIT，© The ggml authors，见 `engine/ggml_custom/LICENSE` |
| [SCNet](https://github.com/starrytong/SCNet)，© 2024 starrytong | `engine/src/scnet/` 及其移植/适配代码 | MIT；保留来源说明 |
| [SubRoformer](https://github.com/ArchiMickey/SubRoformer) | 流式引擎的原型与可选 SDR 评测工具 `engine/tools/subroformer_eval/` | MIT，© 2026 ArchiMickey，见 `engine/tools/subroformer_eval/LICENSE`；评测工具不随安装包内置 |
| VST 3 SDK 接口头文件，Steinberg Media Technologies | `engine/plugins/vendor/vst3/` | MIT，见 `engine/plugins/vendor/vst3/LICENSE.txt` |
| [OpenBLAS 0.3.30](https://github.com/OpenMathLib/OpenBLAS/releases/tag/v0.3.30) | Windows 下 SCNet 的矩阵内核，构建时获取；安装包内附 `licenses/OpenBLAS.txt` | BSD，见 [windows/OpenBLAS-NOTICE.txt](../windows/OpenBLAS-NOTICE.txt) |
| [Eigen 3.4.0](https://gitlab.com/libeigen/eigen/-/tree/3.4.0) | Windows 下 SCNet 的数学内核，构建时获取 | MPL-2.0，见 `windows/licenses/Eigen-SOURCE.txt` 与安装包内 `licenses/SCNet-Eigen-LICENSE.txt` |
| [NAudio 2.2.1](https://www.nuget.org/packages/NAudio/2.2.1) | Windows 音频与 MIDI 访问 | MIT，许可证随 NuGet 包分发并复制到安装目录 `licenses/NAudio-LICENSE.txt` |
| [.NET 8 与 Windows Desktop 运行时](https://github.com/dotnet/core/blob/main/license-information.md) | Windows 自包含安装包 | MIT 及第三方声明，随构建解析出的 runtime pack 的 `licenses/` 目录分发 |
| [VB-CABLE](https://vb-audio.com/Cable/)，VB-Audio Software | Windows 虚拟声卡；官方安装包构建时从官方地址下载校验并附带，不存于仓库 | Donationware；见 [windows/VBCable-NOTICE.txt](../windows/VBCable-NOTICE.txt)、<https://vb-audio.com/Services/licensing.htm> |

说明：

- Windows 应用通过系统安装的显卡驱动提供的 Vulkan 运行时（`vulkan-1.dll`）调用 GPU，不随项目分发 Vulkan 运行时。
- 构建脚本会下载 Eigen、OpenBLAS、NAudio 等上游包；再分发基于本仓库构建的产物时，请保留各自许可证文本。
- VB-CABLE 属于 VB-Audio；其重分发/商业分发条款请以 VB-Audio 官方许可说明为准，必要时直接向 VB-Audio 取得授权。
