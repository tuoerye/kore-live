# 模型权重

本目录包含 `models.json` 清单与以下 `.gguf` 权重文件。`.gguf` 权重适用《Kore 社区模型许可协议 1.0》（见 `../docs/MODEL_LICENSE.md` 与 `../licenses/models/zh-Hans.txt`），不是 MIT 开源内容；官方安装包也会将这些权重直接打入 EXE。四个文件的 SHA-256 校验值另见 [SHA256SUMS.txt](SHA256SUMS.txt)。

| 文件 | 作用 | 大小（字节） | SHA-256 |
| --- | --- | ---: | --- |
| `sprime7_350000_f16.gguf` | 7stems 高质量七轨模型（GPU / Vulkan） | 58,131,456 | `7e7c30442bb2160577dbbeda9ec0a8fc46c456ffbcde83d08ea11e5de8c059da` |
| `scnet7_500000.gguf` | 7stems 在 CPU 引擎下的隐藏伴生模型（SCNet 七源） | 42,609,728 | `8db7a887a4b12f2f2e353a5c6e336d8fb9bfb1deddd4b48df144a8df491f78eb` |
| `erhu_v350000_f16.gguf` | Erhu 二胡模型（GPU / Vulkan） | 58,031,936 | `902e672dd515f1f8f6f8815a0260e191eae9e715250ecaa6c0d2fec0eb41d83d` |
| `scnet_erhu_180000.gguf` | Erhu 在 CPU 引擎下的隐藏伴生模型（SCNet 单源） | 42,538,784 | `6b3d4f9daf91fdd249cb42f7fcf3b0566de9379423e3bf8226cf22f583801d1a` |

说明：

- `models.json` 中 7stems 与 Erhu 条目的 `cpuFile` 分别指向隐藏的 SCNet 伴生权重；它们不会作为单独模型出现在模型列表里，只在对应模型 + CPU 模式时使用。
- 模型文件不是 MIT 开源内容；使用前请阅读并同意 `../docs/MODEL_LICENSE.md` 与 `../licenses/models/zh-Hans.txt`。
- 修改模型文件名时须同步更新 `models.json`；文件名不同也会被自动发现为单乐器模型，但轨道布局可能不符。
