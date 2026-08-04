# TapTerm 设计文档

> 奠基文档。设计经多轮拷问定稿，技术经最薄纵切验证通过。

## 一句话定位

私人 WPF 工具，统一管理多个 AI CLI（pi / Claude Code / …）的命令——把**"要记的命令"变成"点的按钮"**，注入到嵌入的真实终端里，并能直接编辑各 CLI 的配置文件。

**诚实的定位**：带活终端的「私人命令速查表」。价值上限 = 你填的 profile 有多全、多准；CLI 更新后命令可能过时，需维护。不追求"自动发现命令"那种无底洞。

---

## 技术栈（已验证可用）

| 项 | 选型 | 理由 |
|---|---|---|
| 框架 | **WPF + .NET 10**，Windows-only | 成熟；MAUI 在 Windows-only 下是纯负担（已否决） |
| 终端嵌入 | **EasyWindowsTerminalControl**（NuGet `1.0.38`，**仅 x64**） | 唯一成熟的 WPF 原生终端控件；ConPTY + 官方 WT 渲染器；微软自己的从没产品化 |
| 上架 | 延后 | 真正可用了再考虑；WinUI3/WPF 打 MSIX 即可上商店，无需 MAUI |

**EWTC 已验证完整可用**：注入 / 换进程 / 鼠标选择复制 / 键盘复制粘贴 / 中断——全通，**判定留下**。
**备胎方案**：xterm.js + WebView2（VS Code 同款栈，复制是原生强项，但要重写整个终端层）。除非 EWTC 后续暴露硬伤，否则不换。

---

## 核心数据模型

### Workspace（工作区）= 工作单位

```
Workspace = { name, profile(引用), folder(项目文件夹), autoResume(bool) }
```

- 多标签，**一标签一工作区**。
- cwd 由 Workspace 拥有 → relaunch 天然在同文件夹重启，不会跑偏。
- **session ID 不持久化**（开的时候用 continue flag 现取）。

### Profile（CLI 配置）= 可复用、可分享的命令目录

- 每个 CLI 一个 JSON，存 `%AppData%\TapTerm\profiles\`。
- Workspace **引用** profile（不复制）→ 改一次，所有用它的 workspace 同步。

### Action（动作）= 一个按钮

```
Action = { label, category, type, payload/args, params[] }
```

**四种 type**：

| type | 干什么 | EWTC 原语 | 例子 |
|---|---|---|---|
| **inject** | 往运行中的会话注入文本 | `ConPTYTerm.WriteToTerm(...)` | `/compact`、`/model` |
| **relaunch** | 杀 PTY、带新参数重启 | 改 `StartupCommandLine` + `RestartTerm()` | `pi -c`、`pi --model X` |
| **edit-config** | 外部编辑器开配置文件 | 启动 VS Code/记事本 | settings.json、AGENTS.md |
| **keyseq** | 注入按键序列 | `ConPTYTerm.WriteToTermBinary(...)` | Ctrl+P（会话内切模型）、Ctrl+C |

- **params**：`text` / `choice`，支持 `${name}` 占位符。点按钮时弹窗填值（如 `${session}`、`${model}`）。
- **category**：侧边栏分组用（会话 / 模型 / 上下文 / 配置）。
- **invoke 包装**：profile 里写**逻辑命令**（如 `pi -c`）；启动器负责解析 + 对 `.cmd/.bat` 自动包 `cmd /c`。profile 作者不用关心 PATHEXT。

---

## 行为

- **打开 Workspace + autoResume** → 用 CLI 自带 continue flag 启动（`pi -c` / `claude -c`），**不解析会话仓库**。
- **会话失效** → 静默开新会话 + 右下角 toast，不打断。
- **invoke 解析**：先搜常见位置 → 搜不到手动指定；非 `.exe`（npm/pipx 全局 CLI）自动经 `cmd /c`。
- **edit-config**：弹 VS Code / 记事本打开目标文件。
- **切标签** → 侧边栏按钮组自动换成当前 CLI 的那套。
- **环境变量**：TapTerm 拉 PTY 时主动合并用户环境变量（API key 等），避免 GUI 进程继承到旧环境块。

---

## 存储 `%AppData%\TapTerm\`

```
settings.json          # app 设置
profiles/*.json        # 每 CLI 一个 profile
workspaces.json        # workspace 列表
```

---

## UI

- **左侧边栏**：动作按 category 分组，随当前标签的 CLI 切换。
- **终端区**：EWTC，鼠标可拖选；键盘 `Ctrl+C`（智能：有选中复制、无选中中断）/ `Ctrl+Shift+C` 复制 / `Ctrl+V` 粘贴。
- **Ctrl+K 命令面板**（二期加速器）。

---

## MVP 范围

- 第一个 profile：**pi**（真实命令已扒，见下）。
- 四种 action type 全上。
- 单 workspace / 单标签起步，多标签随后。

### pi 的真实命令（已落地）

| 动作 | type | 逻辑指令 |
|---|---|---|
| 自动恢复上次（autoResume） | relaunch | `pi -c` |
| 新建会话 | relaunch | `pi`（可 `--name "xxx"`） |
| 选指定会话恢复 | relaunch | `pi -r` / `pi --session ${id}` |
| 切换模型 | relaunch / keyseq | `pi --provider QwenToken --model ${model}` / 会话内 Ctrl+P |
| 配置 PI | edit-config | `~/.pi/agent/settings.json` |
| 项目指令 | edit-config | `<workspace>/AGENTS.md`（pi 会读） |
| 中断 | keyseq | Ctrl+C (0x03) |
| ❓ 压缩上下文 | — | `--help` 没有，是 TUI 内 slash 命令，待进 pi 敲 `/help` 抄出 |

> pi 本体：`@earendil-works/pi-coding-agent`；配置在 `~/.pi/agent/`；会话按项目路径分目录存于 `~/.pi/agent/sessions/`。

---

## ⚠️ 四个已解的坑（建正式版必看，详见 [`src/MainWindow.xaml.cs`](src/MainWindow.xaml.cs) 注释）

1. **EWTC `Start()` 是异步的** → 注入前必须查 `ConPTYTerm.TermProcIsStarted`，否则 `WriteToTerm` 解引用 null → NRE 崩溃。
2. **`CreateProcess` 不解析 PATHEXT** → npm/pipx 全局 CLI（`pi.cmd`）必须经 `cmd /c <name>` 启动，否则切不过去。
3. **GUI 进程可能继承旧环境块**（缺 API key）→ pi 模型不对多半是这个；启动时注入用户环境变量（正式版里 TapTerm 拉 PTY 时主动合并）。
4. **EWTC 包装层没接复制** → 用底层 `TerminalControl.GetSelectedText()` 取选中文本 + `ComponentDispatcher.ThreadFilterMessage` 在消息派发前拦截 `Ctrl+C/Shift+C/V`（终端 HWND 会吞键盘）。

---

## 当前进度

- ✅ **最薄纵切已验证完整可用**（`src/`）：嵌入终端、inject、relaunch、keyseq、复制/粘贴/中断、真实 pi + 正确模型。
- ⏭️ **下一步**：数据模型 → `pi.json` → 动态加载按钮 → Workspace → edit-config。

---

## 二期 / 延后

- **SessionProvider**：选指定会话下拉（读各 CLI 会话仓库，per-CLI 插件；MVP 用 continue flag 不需要）。
- **Ctrl+K 命令面板**。
- **上架**：MSIX 打包（从 Explorer/开始菜单启动则天然带用户环境变量，无 env 问题）。
- **keyseq 扩展**：更复杂的交互序列（列表选择等）。
- **多窗口 / 浮窗**。
