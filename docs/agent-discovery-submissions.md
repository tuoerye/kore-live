# MCP 与应用目录提交清单

本文件记录 Kore Live 本地 CLI / MCP server 对外分发所需的提交文案与当前完成状态。状态截至 2026-12-22：仓库内入口已实现并测试通过；需要第三方账号或发布凭据的外部提交尚待执行（见文末阻塞项）。

## 可直接复用的项目文案

- 名称：`Kore Live`
- 仓库：<https://github.com/tuoerye/kore-live>
- MCP Server 文档：<https://github.com/tuoerye/kore-live/blob/main/docs/mcp-server.md>
- 一句话（≤100 字符，适用于 MCP 目录）：`Offline Windows audio stem separation (7stems/Erhu) over local CLI and stdio MCP.`
- 简介（中文）：`Kore Live 是面向 Windows 的本地实时音源分离桌面应用与 stdio MCP server：把歌曲拆成 7 轨或二胡/伴奏，支持 GPU（Vulkan）与 CPU，全程离线、不上传音频。`
- 工具：`list_models`、`get_model_info`、`get_license_info`、`separate_file`
- 许可：代码 MIT；模型权重适用《Kore 社区模型许可协议 1.0》（个人免费，商业使用须书面授权，不属于 MIT）。
- 运行方式：`python tools/kore_mcp.py`（Windows x64，Python 3.10+，标准库实现；需要本机 `separatit_native.dll` 与模型文件；可选环境变量 `KORE_NATIVE_DLL`、`KORE_MODELS_DIR`）。
- 安全边界：仅 stdio 本地进程，无网络端口，不上传音频。

## 1. 官方 MCP Registry

参考：<https://github.com/modelcontextprotocol/registry/blob/main/docs/modelcontextprotocol-io/quickstart.mdx>

官方 Registry 只托管元数据，不托管代码；包需要先发布到受支持的包仓库（PyPI / npm / NuGet / OCI / MCPB），并带所有权校验标记：

- PyPI：在包 README 中加入一行 `mcp-name: io.github.tuoerye/kore-live`，再发布 `kore-live-mcp` 包。
- 身份：`io.github.tuoerye/kore-live`（命名空间归属 GitHub 账号 `tuoerye`）。
- 登录与发布：`mcp-publisher login github`（浏览器设备码授权）后执行 `mcp-publisher publish`；或配置 GitHub Actions OIDC 自动发布（仓库只需在 `server.json` 提交后由 workflow 调用）。

`server.json` 草案（**必须先完成 PyPI 发布与登录后再提交到仓库并校验**，当前不可直接发布）：

```json
{
  "$schema": "https://static.modelcontextprotocol.io/schemas/2025-12-11/server.schema.json",
  "name": "io.github.tuoerye/kore-live",
  "title": "Kore Live",
  "description": "Offline Windows audio stem separation (7stems/Erhu) over local CLI and stdio MCP.",
  "repository": {
    "url": "https://github.com/tuoerye/kore-live",
    "source": "github"
  },
  "version": "1.0.1",
  "packages": [
    {
      "registryType": "pypi",
      "identifier": "kore-live-mcp",
      "version": "1.0.1",
      "transport": {
        "type": "stdio"
      },
      "environmentVariables": [
        {
          "name": "KORE_NATIVE_DLL",
          "description": "Path to separatit_native.dll from an installed Kore Live or a local native build.",
          "isRequired": false,
          "format": "string",
          "isSecret": false
        },
        {
          "name": "KORE_MODELS_DIR",
          "description": "Directory containing models.json and the licensed .gguf weights.",
          "isRequired": false,
          "format": "string",
          "isSecret": false
        }
      ]
    }
  ]
}
```

## 2. Smithery

1. 使用 GitHub 登录 Smithery 并授权仓库 `tuoerye/kore-live`。
2. 以 stdio server 导入仓库（入口 `python tools/kore_mcp.py`），补充文档链接与工具说明；如需托管远端版本，需另设可公网访问的远程端点（当前项目不提供云端服务）。
3. 发布后把 Smithery 页面链接加入 README 的 MCP 文档。

## 3. mcp.so

通过 mcp.so 的提交表单/仓库提交入口，填写：

- 名称：`Kore Live`
- 仓库：`https://github.com/tuoerye/kore-live`
- 描述：使用上方一句话
- 安装：本地配置 `python tools/kore_mcp.py`，详见 `docs/mcp-server.md`
- 标签：`audio`、`music`、`windows`、`local`、`offline`、`stem-separation`

## 4. Awesome 清单与目录 PR

优先搜索现有相关清单后提交条目，避免重复或错分类：

- `punkpeye/awesome-mcp-servers`（Audio / Music 或 Multimedia 分类）
- `modelcontextprotocol/servers` 社区生态列表（若接受第三方提交）
- 音频分离 / 音频处理 / 本地优先开源工具类 Awesome 清单

建议条目文案：

```markdown
- [Kore Live](https://github.com/tuoerye/kore-live) - Local, offline Windows audio source separation (7stems and Erhu/backing) with a CLI and stdio MCP server (`list_models`, `get_model_info`, `get_license_info`, `separate_file`); audio is never uploaded.
```

提交前确认条目与清单语言风格一致，并遵守其 PR 模板；不要在多个清单重复刷同一文案。

## 5. 模型卡片入口

模型权重目前托管在 GitHub `models/`。若后续在 Hugging Face 建立模型卡，卡片应：

- 链接回 GitHub 仓库、`models/README.md` 与 `docs/MODEL_LICENSE.md`；
- 明确模型权重按《Kore 社区模型许可协议 1.0》授权，不是 MIT，商业使用须书面授权；
- 不单独重新分发权重或暗示开源权重；
- 写入四个模型文件的用途与 SHA-256。

## 当前阻塞项（需账号/凭据）

- GitHub 令牌仅限 `tuoerye/kore-live`：尝试 Fork 清单仓库返回 `403 Resource not accessible by personal access token`，无法直接向第三方清创建 PR。
- 本机未登录 npm/PyPI，暂无 `kore-live-mcp` 包发布凭据，因此官方 MCP Registry 尚不能发布。
- 当前没有 Smithery、mcp.so、Hugging Face 的登录态或 API Token。

执行任一外部提交前，请确认使用具备相应权限的账号；仓库内的代码、文档、工具 schema 与验证记录已就绪。
