# TapTerm

> Windows 上的 AI CLI 命令管理器：把「要记的命令」变成「点的按钮」，注入到嵌入的真实终端，并能编辑各 CLI 的配置、管理技能。

_状态：早期 / 个人工具_

## 它解决什么

AI CLI 太多（pi / Claude Code / Codex …），每个的命令、快捷键、配置位置都不一样，记不住。TapTerm 挡在这些 CLI 前面：

- **点按钮注入命令**——不用记 `/compact`、`--resume`、`--model` 这些。
- **编辑配置**——一键打开 `settings.json` / `AGENTS.md`。
- **管理技能**——查看 / 搜索 / 添加 / 删除技能。

> 跟 [Nebula](https://github.com/Kuddev/nebula) 的区别：Nebula 卖点是「会话不死 + 完成通知」；TapTerm 卖点是「命令记忆外包 + 配置/技能中心」。两者解决不同问题——Nebula 不做动作注入。

## 功能

- **嵌入终端**（ConPTY + 官方 Windows Terminal 渲染器），鼠标选择 + 复制粘贴 + 智能 Ctrl+C（有选中复制、无选中中断）
- **动作四类**：`inject`（注入文本）/ `relaunch`（换进程带参数）/ `edit-config`（开配置文件）/ `keyseq`（注入按键序列）
- **工作区**：新建 / 切换 / 编辑，选项目文件夹 + 自动恢复上次会话
- **技能管理**：查看 / 搜索 / 添加 / 删除 / 编辑，目录随当前 CLI 变
- **数据驱动**：菜单 / 快捷键 / 技能目录全由 profile JSON 决定，改 JSON 不用重编译

## 运行

前置：**.NET 10 SDK（x64）**、Windows 10/11。

```bash
dotnet build src -c Debug
# 你的 CLI 若需要 API key，确保它们在 Windows 用户环境变量里（GUI 进程要能继承到）
src\bin\Debug\net10.0-windows\win-x64\TapTerm.exe
# 或
dotnet run --project src
```

## 配置（`%AppData%\TapTerm\`）

| 文件 | 作用 |
|---|---|
| `profiles/pi.json` | pi 的动作 / 技能目录 / 启动命令。**改它重启即生效** |
| `workspaces.json` | 工作区列表 |

首次运行会自动种入默认 `pi.json`。

## 数据模型

- **Workspace** = {名称, CLI, 项目文件夹, 自动恢复}
- **Profile** = 一个 CLI 的配置（动作 + 技能目录 + 启动命令）
- **Action** = `{label, type, payload/args, params, pin}` —— inject / relaunch / edit-config / keyseq
- **SkillDir** = CLI 的一个技能目录

动作示例（pi.json 片段）：

```json
{ "label": "切换模型", "category": "模型", "type": "Relaunch",
  "args": ["--model", "${model}"], "pin": true,
  "params": [{ "name": "model", "type": "Choice",
               "choices": ["qwen3.8-max-preview", "deepseek-v4-pro"] }] }
```

完整设计见 [DESIGN.md](DESIGN.md)。

## 技术栈

- **WPF + .NET 10**（Windows-only；MAUI 已否决）
- [EasyWindowsTerminalControl](https://github.com/mitchcapper/EasyWindowsTerminalControl)（ConPTY + 官方 WT 渲染器，**仅 x64**）

## 已知坑（详见 [DESIGN.md](DESIGN.md)）

1. EWTC `Start()` 异步——注入前必须查 `TermProcIsStarted`，否则 `WriteToTerm` NRE。
2. `CreateProcess` 不认 PATHEXT——npm 全局 CLI（`.cmd`）必须经 `cmd /c`。
3. GUI 进程可能继承到旧环境块（缺 API key）——启动时注入用户环境变量。
4. EWTC 包装层没接复制——用底层 `GetSelectedText()` + `ComponentDispatcher` 消息钩子。

## 路线图

多标签并行会话 · SessionProvider（选指定会话）· Ctrl+K 命令面板 · MSIX 上架 · 智能 invoke 包装（自动 `cmd /c`）· 更多 CLI profile（claude-code 等）

## License

暂无（个人项目）。
