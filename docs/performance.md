# 实测延迟与实时性能

本页记录 Kore Live 原生流式引擎在固定测试环境下的实际测量值，供评估 GPU / CPU 响应速度参考。数值会随显卡、驱动、CPU 负载、模型与系统调度变化，不代表所有设备的下限保证。

## 测试环境

- CPU：Intel Core Ultra 7 265K
- GPU：NVIDIA GeForce RTX 4070 SUPER（Vulkan）
- 引擎：Kore Live `separatit_native.dll`（v1.0.1）
- 测试输入：3 秒 48 kHz 立体声测试混音（另用 1 秒样本复测）；3 秒样本覆盖 41 个 GPU 推理步、7 个 CPU 推理步
- 采集方式：`tools/kore_cli.py separate` 读取接口返回的 `delay_samples`、`step_p95_ms`、`step_audio_ms`、`starved_samples`

## 流式输出延迟

“输出延迟”指从音频进入引擎到首个对齐的分离结果输出所需的时间（引擎延迟线长度）。这是实时听感与交互响应最直接的指标。

| 模型 | 引擎 | 实测输出延迟 | 单步预算 | 单步 p95 | 掉帧采样 |
| --- | --- | ---: | ---: | ---: | ---: |
| 7stems（七轨） | GPU / Vulkan | **337 ms**（约 0.34 s） | 80 ms / 步 | 43–49 ms | 0 |
| Erhu（二胡 / 伴奏） | GPU / Vulkan | **337 ms**（约 0.34 s） | 80 ms / 步 | 36 ms | 0 |
| 7stems（七轨） | CPU / SCNet | **1526–1541 ms**（约 1.5 s） | 683 ms / 步 | 448–467 ms | 0 |
| Erhu（二胡 / 伴奏） | CPU / SCNet | **1467–1478 ms**（约 1.47 s） | 683 ms / 步 | 411–412 ms | 0 |

要点：

- **GPU 模式响应约 0.34 秒**：输出延迟 337 ms；每 80 ms 音频块的单步推理 p95 约 36–49 ms，低于 80 ms 预算，能够持续保持 1.0x 实时。
- **CPU 模式响应约 1.5 秒**：SCNet 伴生模型输出延迟约 1.47–1.54 秒；单步推理 p95 约 0.41–0.47 秒，低于 683 ms 步预算，同样维持 1.0x 实时。
- **1.0x 的含义**：处理 3 秒音频在计入 337 ms GPU 尾部延迟后总耗时约 3.34 秒（CPU 约 4.5 秒），不是离线批量加速倍率。
- 以上测试期间 `starved_samples` 均为 0；若机器实时算力不足，CLI / MCP 结果会在 `diagnostics.starved_samples` 和 `warnings` 中提示。

## 复测方式

Windows 上准备 `separatit_native.dll` 与 `models/` 后运行：

```bat
python tools\kore_cli.py separate input.wav out\7stems --model 7stems --engine gpu --accept-model-license
python tools\kore_cli.py separate input.wav out\erhu --model Erhu --engine cpu --accept-model-license
```

返回 JSON 的 `diagnostics` 包含当前机器的 `delay_ms`、`step_p95_ms`、`step_audio_ms`、`starved_samples` 与 `wall_seconds`；不同设备应以自己的实测值为准。MCP `separate_file` 返回同一组诊断字段。
