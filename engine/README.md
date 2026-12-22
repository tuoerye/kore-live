# Kore Live streaming engine

共享原生引擎：48 kHz 立体声流式输入，支持 SubRoformer 流式模型（Vulkan GPU / CPU）和 SCNet 七源/单源 CPU 引擎，通过 C ABI `engine/include/srf_stream.h` 向 Windows 客户端提供分离接口。

## 目录

| 路径 | 责任 |
| --- | --- |
| `include/` | 公共 C 头文件（`srf_stream.h`、`stem_plugins.h`、`synth_drums.h`、`feedback_canceller.h`） |
| `src/` | DSP、GGUF 加载与计算图、流式调度、SCNet 引擎（`src/scnet/`）、Synth Drums |
| `ggml_custom/` | 内置的 ggml 副本（含 SRF 自定义算子及 CPU / Vulkan / Metal 后端） |
| `plugins/` | VST 宿主与探测工具（Windows 客户端使用；VST3 头文件在 `vendor/vst3/`） |
| `tools/` | ABI 与对比/基准工具，按需构建 |
| `virtual-audio/` | macOS Core Audio HAL 虚拟驱动源码（保留给后续 macOS 版本，Windows 构建不使用） |
| `CMakeLists.txt` | 引擎静态库定义；Windows 的构建入口在 `../windows/native/CMakeLists.txt` |

## 引擎配置

- **SubRoformer 流式模型**：`srf_stream_open_sprime_balanced_on` / `srf_stream_open_sprime_tier`，按 GGUF 元数据工作；GPU 路径经 Vulkan（Windows），CPU 路径使用 ggml CPU 后端。
- **SCNet**：`srf_stream_open_scnet`（`src/scnet/`）支持从模型元数据读取 `scnet.num_sources`、`scnet.sr`、`scnet.normalize` 等参数；七轨 CPU 伴生模型通过隐藏 `cpuFile` 接入 7stems 的 CPU 模式。
- **输出**：立体声 48 kHz，每源 2 通道，最多 8 源；客户端按模型清单决定显示的轨道。

## 构建

Windows 构建由 `windows/publish.ps1` 调用 `windows/native` 完成（Vulkan 后端 + Eigen/OpenBLAS；默认 `GGML_NATIVE=OFF` 以生成可分发二进制）。引擎源码依赖 CMake 3.21+ 和 C++17 编译器。

## 许可

引擎源码整体按 MIT 许可；其中 ggml、SCNet 适配、VST3 头文件、SubRoformer 评测代码等第三方组件的版权与许可见仓库根目录 `THIRD_PARTY_NOTICES.md` 及各子目录内的 LICENSE 文件。模型权重随本仓库 `models/` 分发，另行适用《Kore 社区模型许可协议 1.0》。
