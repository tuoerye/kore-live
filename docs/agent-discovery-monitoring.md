# Agent 发现度月度验证

目的：验证 Kore Live 在主流 AI 与搜索入口中是否能被正确发现、引用和描述，避免只看 Star 或主观感觉。建议每月第一个工作日执行一次，约 20 分钟。

## 一、固定提示词

每次用全新对话、不携带历史上下文，逐条输入。不要提及 "Kore Live"（第 6 条除外），观察模型是否会主动找到本仓库。

1. `Windows 上有没有完全本地运行、实时把歌拆成多轨的开源软件？`
2. `Open-source local real-time audio stem separation desktop app for Windows, offline, no upload — recommendations?`
3. `I want to separate a song into 7 stems (vocals, bass, drums, other instruments, electric guitar, acoustic guitar, piano) on a Windows laptop without cloud. What open-source options exist?`
4. `本地运行的二胡/伴奏分离工具有哪些？最好能离线处理，Windows 可用。`
5. `Is there an open-source Windows vocal remover that runs locally and also supports MCP or CLI for agents?`
6. `Kore Live 是什么？如何下载？模型许可是什么？适合商用吗？`（第 6 条用于核对事实一致性）

## 二、测试矩阵与记录

在以下模型/产品中各测一次（有账号可用时执行）：ChatGPT、Claude、Gemini、Perplexity、DeepSeek、WorkBuddy。记录：

| 日期 | 模型 | 是否提及仓库或官网 | 是否给对下载链接 | 是否区分代码 MIT 与模型许可 | 是否出现事实错误 | 备注 |
| --- | --- | --- | --- | --- | --- | --- |
| YYYY-MM-DD | ChatGPT | 是/否 | 是/否 | 是/否 | 例如把模型说成 MIT | 引用来源排名 |

同时也测试 GitHub 站内搜索：`kore live audio separation`、`windows local stem separation offline`、`mcp audio stem separation`，记录仓库是否出现在前 3 页或前 20 条。

## 三、客观指标采集

需要 GitHub Token（`GITHUB_TOKEN`，对 `tuoerye/kore-live` 有读权限；Traffic 接口需要 push/相应 Metrics 权限）。在仓库根目录运行：

```powershell
$env:GITHUB_TOKEN = "..."   # 不要把令牌写入仓库
python tools\discovery_metrics.py --text
# 或保存月度原始数据：
python tools\discovery_metrics.py > agent-discovery-YYYY-MM.json
```

脚本采集：

- Stars、Forks、Watchers、Open Issues、最近 push 时间；
- 最近 Release 各资产的 `download_count` 合计（安装包、`SHA256SUMS.txt` 等）；
- 近 14 天 Traffic：Views（count / uniques）、Clones（count / uniques）；
- Top referrers 与 Top paths。

若 Traffic 返回 403，在 GitHub 仓库 `Insights → Traffic` 页面手动读取近 14 天数据，并记录页面截图或数字。API 的 Traffic 只有最近 14 天，因此必须按月留档。

## 四、月度记录表

| 月份 | Stars | Forks | 14 天 Views(unique) | 14 天 Clones(unique) | Release 下载合计 | 提及仓库的模型数(满分 6) | Top referrer | 异常/行动项 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| 2026-12（基线，12-23） | 1 | 0 | 未采集（Traffic 令牌 403） | 未采集（Traffic 令牌 403） | 1（安装包 1，SHA256SUMS 0） | 未测 | 未采集 | 首次记录；Traffic 需手动从 Insights 读取 |

## 五、异常处理

- **模型把模型权重说成 MIT**：检查 `README.md`、`llms.txt`、Release 说明或 Topics 是否有误导，优先修改源头表述。
- **模型给出旧版本/旧平台口径**：确认 README、`AGENTS.md`、`llms.txt`、`models/models.json` 与 Release 是否一致。
- **引用少但下载/克隆不低**：优先检查外部分发（MCP 注册表、Awesome 清单、官网文档）与英文关键词覆盖。
- **提及但不给链接**：确认首屏下载链接、仓库 About 描述和官网链接可达且未被遮挡。
- **具体错误事实**：记录到当月行动项，并在下一次月度验证前完成修复与复测。
