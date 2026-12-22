# Kore Live 本地 CLI 与 MCP Server

为 Agent 提供可直接调用的本地音源分离入口。两部分都只依赖 Python 3.10+ 标准库，在 Windows x64 上通过 `ctypes` 调用 Kore Live 自带的 `separatit_native.dll` 和 `models/` 下已授权的 GGUF 权重，整个过程离线、不上传音频。

## 前置条件

- Windows 10 1809+ / Windows 11，x64。
- Python 3.10+（命令行 `python` 可用）。
- 原生推理库 `separatit_native.dll`：安装 Kore Live 后位于 `%ProgramFiles%\Kore Live\separatit_native.dll`，或从源码构建得到 `build/native/Release/separatit_native.dll`。也可用环境变量 `KORE_NATIVE_DLL` 指定。
- 模型目录：本仓库的 `models/`（含 `models.json` 与四个 `.gguf`）；也可用 `KORE_MODELS_DIR` 指向安装目录下的 `models`。
- 首次使用前阅读 [MODEL_LICENSE.md](MODEL_LICENSE.md)：模型权重适用《Kore 社区模型许可协议 1.0》，个人免费，商业机构及商业使用须书面授权，不得单独再分发权重或用于在线服务、训练竞品。调用 `separate_file` 必须显式传入 `accept_model_license: true`（CLI 为 `--accept-model-license`）。

## 快速检查

在仓库根目录运行：

```powershell
python tools\kore_cli.py models
python tools\kore_cli.py model-info Erhu
python tools\kore_cli.py license
```

成功时输出 JSON，退出码为 `0`；失败时在 stderr 输出 `{"ok": false, "error": "..."}` 并返回非 0。

## 本地分离（CLI）

```powershell
# 7stems：GPU（Vulkan）输出 7 个分轨
python tools\kore_cli.py separate input.wav out\7stems --model 7stems --engine gpu --accept-model-license

# Erhu：CPU 伴随模型，输出 instrument.wav 和残差 backing.wav
python tools\kore_cli.py separate input.wav out\erhu --model Erhu --engine cpu --accept-model-license

# 16 位 WAV 输出（默认输出为 32 位浮点 WAV）
python tools\kore_cli.py separate input.wav out\erhu16 --model Erhu --engine cpu --format wav16 --accept-model-license
```

`--overwrite` 允许覆盖同名输出文件；默认遇到已有输出会报错而不是覆盖。

## MCP Server

`tools/kore_mcp.py` 是一个 stdio MCP server，实现 `initialize`、`tools/list`、`tools/call`，使用换行分隔的 JSON-RPC 2.0。只监听标准输入/输出，不开放网络端口。原生库的诊断日志被导向 stderr，不会污染协议流。

示例配置（路径按实际修改）：

```json
{
  "mcpServers": {
    "kore-live": {
      "command": "python",
      "args": ["C:\\path\\to\\kore-live\\tools\\kore_mcp.py"],
      "env": {
        "KORE_NATIVE_DLL": "C:\\Program Files\\Kore Live\\separatit_native.dll",
        "KORE_MODELS_DIR": "C:\\path\\to\\kore-live\\models"
      }
    }
  }
}
```

### 提供的工具

| 工具 | 参数 | 返回与说明 |
| --- | --- | --- |
| `list_models` | 无 | 模型列表：名称、GGUF 文件、轨道、是否残差、GPU/CPU 可用性与校验值 |
| `get_model_info` | `model`: `"7stems"` 或 `"Erhu"`（也接受 GGUF 文件名） | 单模型详情：轨道、残差机制、GPU/CPU 文件、大小、SHA-256、可用引擎与输出轨道名 |
| `get_license_info` | `language`（默认 `zh-Hans`）、`include_full_text`（默认 `false`） | 代码 MIT 与模型许可的边界摘要；原文路径与 11 种语言列表；可选返回完整许可文本 |
| `separate_file` | 必填 `input_path`、`output_dir`、`accept_model_license: true`；可选 `model`（默认 `7stems`）、`engine`（`gpu`/`cpu`，默认 `gpu`）、`format`（`wav32f`/`wav16`，默认 `wav32f`）、`overwrite`（默认 `false`） | 输出各分轨 WAV 的路径、帧数、时长、输入信息与推理诊断；不满足许可确认或文件已存在时返回 `isError: true` |

### `separate_file` 行为

- **7stems**：输出 `vocals.wav`、`bass.wav`、`drums.wav`、`other.wav`、`electric_guitar.wav`、`acoustic_guitar.wav`、`piano.wav`。
- **Erhu**：引擎输出二胡乐器轨 `instrument.wav`；`backing.wav` 由对齐延迟后的原始输入减去乐器轨得到残差伴奏。
- **输入**：单声道或立体声 WAV，支持 PCM 8/16/24/32 位与 IEEE float 32/64 位；非 48 kHz 输入会线性重采样到 48 kHz（线性重采样仅作兼容，正式生产请先高质量转换）。不支持 MP3/FLAC 等压缩格式。
- **输出**：48 kHz 立体声，默认 `wav32f`（32 位浮点，保留原始电平、不做归一化或增益）；`wav16` 仅在写 16 位时对超出范围样本做限幅。
- **节奏**：使用与桌面端相同的实时流式引擎，按 1 倍音频时长节拍推进，并处理引擎首尾延迟；因此 3 分钟音频约需 3 分钟加模型加载/尾部延迟时间。MCP 客户端应设置足够长的超时（建议不少于音频时长 + 120 秒）。
- **实测延迟（Core Ultra 7 265K + RTX 4070 SUPER）**：GPU 模式输出延迟约 **337 ms**（单步 p95 约 36–49 ms，步预算 80 ms）；CPU 模式输出延迟约 **1.47–1.54 s**（单步 p95 约 0.41–0.47 s，步预算 683 ms）。两种模式均维持 1.0x 实时；其他设备以返回的 `diagnostics` 为准，详见 [performance.md](performance.md)。
- **诊断**：返回 `delay_samples`、`steps`、`step_p95_ms`、`starved_samples` 等；`starved_samples > 0` 时会在 `warnings` 中提示输出可能出现静音掉帧，通常意味着实时算力不足或 GPU/CPU 被其他任务占用。
- **隐私**：全程本机推理，不联网、不上传音频。
- **并发**：每次调用独立打开模型；服务本身单线程顺序处理请求，避免同时运行多路实时推理互相抢占算力。

## 代码位置

- `tools/kore_core.py`：模型清单、许可信息、WAV 读写与原生引擎调用。
- `tools/kore_cli.py`：命令行入口。
- `tools/kore_mcp.py`：MCP stdio server（零第三方依赖）。
