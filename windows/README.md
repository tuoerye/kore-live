# Kore Live for Windows

Windows x64 客户端（WPF / .NET 8），使用 WASAPI 采集、本地分离引擎（Vulkan GPU 或 CPU）和 NAudio 播放/路由。支持 7stems 七轨模型和 Erhu 二胡模型，模型权重按《Kore 社区模型许可协议 1.0》单独授权，随本仓库 `models/` 分发。

## 目录

| 路径 | 内容 |
| --- | --- |
| `Separatit/` | WPF 应用源码（程序集与主程序文件名为 `Kore Live`，源码目录沿用 `Separatit`） |
| `native/` | Windows 原生库桥接（CMake，构建 `separatit_native.dll`） |
| `licenses/` | 随包分发的第三方许可文本 |
| `KoreLive.iss` | Inno Setup 安装脚本（安装模型、VB-CABLE 并创建 Kore Live 快捷方式） |
| `publish.ps1` | 构建应用与安装包 |
| `../engine/` | 共享的原生推理引擎源码（ggml / SubRoformer / SCNet 适配） |

## 构建环境

- Windows 10 22H2 或 Windows 11 x64
- Visual Studio 2022 或更新版本，安装 **Desktop development with C++**
- CMake 3.21+、.NET 8 SDK
- [Vulkan SDK](https://vulkan.lunarg.com/sdk/home)（需要 `VULKAN_SDK` 环境变量，新开终端后生效）
- Inno Setup 6（将 `ISCC.exe` 加入 PATH，或通过 `INNO_SETUP_COMPILER` 指定）
- Git（仅下载源码用）

## 模型

仓库的 `models/` 目录已包含以下 `.gguf` 权重文件（适用《Kore 社区模型许可协议 1.0》）：

- `sprime7_350000_f16.gguf`
- `scnet7_500000.gguf`
- `erhu_v350000_f16.gguf`
- `scnet_erhu_180000.gguf`

`models/models.json` 已包含所需清单，无需改动（如果更换文件名需同步修改）。文件的大小与 SHA-256 见 [../models/README.md](../models/README.md)。

## 构建与打包

在仓库根目录运行（普通 PowerShell 终端即可，只要 CMake、dotnet 和 ISCC 可用）：

```powershell
.\windows\publish.ps1
```

脚本依次执行：

1. 检查 `models/` 下的模型文件；
2. 用 CMake 构建 `windows/native`（生成 `build/native/Release/separatit_native.dll`；首次构建需联网获取 Eigen、OpenBLAS 并编译 Vulkan shader，耗时较长）；
3. `dotnet publish` 生成自包含的 `build/payload`；
4. 复制模型、许可和 `models.json` 到 payload；
5. 下载并校验 VB-CABLE 驱动压缩包，解压到 `build/vbcable`；
6. 调用 Inno Setup 生成 `dist/KoreLive-Windows-x64-Setup.exe`。

可选参数：`-Configuration Release`、`-SkipNative`（跳过 CMake 重建，复用已有 DLL）、`-InnoCompiler <ISCC.exe 路径>`。

仅编译 .NET 应用（使用已安装目录的 DLL 验证界面）：

```powershell
dotnet build .\windows\Separatit\Separatit.csproj -c Release -p:SeparatitNativeDll="C:\Path\To\separatit_native.dll"
```

## 安装器行为

- 安装到当前用户的 `Program Files\Kore Live`（`{autopf}`，需要管理员权限），清理旧版 `Separatit.lnk` 与旧 `Separatit.exe` 等文件，创建指向 `Kore Live.exe` 的 `Kore Live` 快捷方式。
- 将随包的 VB-CABLE 安装副本释放到临时目录；若系统没有 `VBAudioVACMME` 驱动则静默执行安装，完成页提示重启 Windows。
- 不修改系统全局配置；卸载时保留用户设置和模型许可同意记录在 `%LOCALAPPDATA%\Separatit\` 下。

## 许可

- 本目录及 `../engine/` 源代码：MIT（保留上游 Separatit 和第三方版权声明，见 `../LICENSE`、`../docs/THIRD_PARTY_NOTICES.md`）。
- 模型权重：单独适用《Kore 社区模型许可协议 1.0》，见 `../docs/MODEL_LICENSE.md` 和 `../licenses/models/zh-Hans.txt`。
- VB-CABLE 由 VB-Audio 提供（donationware），分发前请核对 VB-Audio 的许可条款并保留 `VBCable-NOTICE.txt`。
