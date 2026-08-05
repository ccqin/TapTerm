# TapTerm 架构文档

> 面向「想读代码 / 改实现 / 扩展新 CLI」的人。设计与决策溯源见 [DESIGN.md](DESIGN.md)，上架见 [STORE.md](STORE.md)。

## 一句话

WPF 桌面应用：把 AI CLI 的命令/快捷键/配置抽象成**数据驱动的「动作」**，点按钮即注入到嵌入的真实终端（ConPTY）。

## 技术栈与选型

| 项 | 选型 | 理由 |
|---|---|---|
| 框架 | **WPF + .NET 10**（Windows-only） | 成熟、WebView2/EWTC 一等公民；MAUI 在 Windows-only 下是纯负担（已否决） |
| 终端嵌入 | [EasyWindowsTerminalControl](https://github.com/mitchcapper/EasyWindowsTerminalControl) 1.0.38（**仅 x64**） | 唯一成熟的 WPF 原生终端控件，ConPTY + 官方 WT 渲染器；`WriteToTerm` 可靠注入 |
| 备胎 | xterm.js + WebView2 | 复制/选择原生更强，但需重写终端层；EWTC 验证可满足当前需求 |

## 代码结构

```
src/
  App.xaml(.cs)            应用入口；全局深色主题（Button/ComboBox/MenuItem/ListBox 模板集中处）
  MainWindow.xaml(.cs)     主窗口：多标签、菜单栏、快捷键行、终端宿主、键盘钩子（Ctrl+C/K/V）
  Models.cs                数据模型：CliProfile / CliAction / ActionParam / SkillDir / ChoiceItem / Workspace + 枚举
  ActionExecutor.cs        动作执行（4 类）+ KeyMap(具名键→字节) + WrapInvoke(智能 cmd /c 包装)
  ProfileService.cs        profile 加载/列出 + 首次播种到 AppData
  WorkspaceService.cs      工作区列表持久化
  SessionService.cs        pi 会话仓库读取（SessionProvider：列出/编码 cwd）
  SkillService.cs          技能目录管理（列/增/删/解析 SKILL.md）
  PathUtil.cs              路径模板展开（${WORKSPACE} / ~ / %ENV%）
  DefaultProfiles.cs       内置默认 pi.json（首次运行写入 AppData）
  ParamPromptDialog        动作参数收集（text/choice；支持 source:session 动态）
  WorkspaceDialog          新建/编辑工作区（选 CLI + 文件夹 + autoResume）
  AddSkillDialog           新建技能（名称 + 描述）
  CommandPalette           Ctrl+K 命令面板（模糊搜索 + 执行）
  SkillsWindow             技能管理窗口（目录下拉 + 列表 + 搜索 + 增删改）
msix/                      MSIX 打包（清单 + logo + 构建脚本），见 STORE.md
```

## 核心数据模型

```
Workspace  = { Name, ProfileId(引用), Folder(项目文件夹=cwd), AutoResume }
Profile    = { Id, DisplayName, Invoke(启动命令), ResumeArg, Actions[], SkillDirs[] }
Action     = { Label, Category, Type, Payload/Args/Keys/Target, Params[], Pin }
SkillDir   = { Label, Path(模板) }          # 一个 CLI 的技能目录
ChoiceItem = { Label, Value }                # 下拉选项（标签≠值，如会话）
```

**四种动作类型** → EWTC 原语：

| Type | 干什么 | 原语 |
|---|---|---|
| `inject` | 往运行中的会话注入文本 | `ConPTYTerm.WriteToTerm(...)` |
| `relaunch` | 换启动命令重启 PTY | 改 `StartupCommandLine` + `RestartTerm()` |
| `edit-config` | 外部编辑器开文件 | `Process.Start("code"/"notepad", file)` |
| `keyseq` | 注入按键序列 | `ConPTYTerm.WriteToTermBinary(KeyMap.ToBytes(...))` |

动作示例（pi.json）：

```json
{ "label": "切换模型", "category": "模型", "type": "Relaunch",
  "args": ["--model", "${model}"], "pin": true,
  "params": [{ "name": "model", "type": "Choice",
               "choices": ["QwenToken/qwen3.8-max-preview", "QwenCode/qwen3.7-plus"] }] }
```

## 运行时机制

- **多标签**：每个标签 = 一个 Workspace + 自己的 `EasyTerminalControl`，叠在同一 Grid，按活跃标签显隐（`Visibility=Hidden` 保活，不杀会话）。菜单/快捷键/复制粘贴/技能跟活跃标签走。
- **就绪检测**：EWTC `Start()` 异步，注入/复制前查 `ConPTYTerm.TermProcIsStarted`；relaunch 后重开就绪定时器翻状态。
- **智能 invoke 包装**：`WrapInvoke` 对非 `cmd` 开头的命令自动加 `cmd /c`（npm/pipx 全局 CLI 是 `.cmd`，`CreateProcess` 不解析 PATHEXT）。
- **键盘钩子**：`ComponentDispatcher.ThreadFilterMessage` 在终端 HWND 吞键前拦截 Ctrl+C（有选中复制、无选中中断）/ Ctrl+Shift+C / Ctrl+V / Ctrl+K；对话框打开时（`!IsActive`）放行。
- **复制**：EWTC 包装层没接复制，用底层 `TerminalControl.GetSelectedText()` + `Clipboard`。
- **SessionProvider**：`SessionService` 按 cwd 编码（`: \ /`→`-`，前后包 `--`）定位 `~/.pi/agent/sessions/<编码>/`，列 `<时间戳>_<UUID>.jsonl`，标题取首条用户消息。
- **技能目录**：profile 声明 `SkillDirs`（支持 `${WORKSPACE}`），技能窗口下拉随当前 CLI 变。

## 配置与持久化（`%AppData%\TapTerm\`）

```
profiles/<id>.json    CLI profile（动作/技能目录/启动命令）—— 改它重启即生效，免重编译
workspaces.json       工作区列表
```

首次运行把内置 `DefaultProfiles.Pi` 种入 `profiles/pi.json`。

## 已知坑（详见 [DESIGN.md](DESIGN.md)）

1. EWTC `Start()` 异步——注入前查 `TermProcIsStarted`，否则 `WriteToTerm` NRE。
2. `CreateProcess` 不认 PATHEXT——`.cmd` CLI 经 `cmd /c`（`WrapInvoke`）。
3. GUI 进程可能继承旧环境块（缺 API key）——从 Explorer 启动则正常；开发时启动脚本注入。
4. EWTC 包装层没接复制——`GetSelectedText()` + 消息钩子。

## 相关文档

- [DESIGN.md](DESIGN.md) —— 完整设计（定位、决策、选项权衡）
- [STORE.md](STORE.md) —— MSIX 打包与 Store 上架
- [README.md](README.md) —— 项目介绍与使用指南
