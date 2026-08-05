<div align="center">

# TapTerm

**把 AI CLI 的命令变成「点的按钮」**

一个 Windows 桌面工具：嵌入真实终端，点按钮就把命令注入进去，统一管理多个 AI CLI（pi / Claude Code / …）的命令、工作区、技能、配置——**不用再记那些 `/compact`、`--resume`、`--model`**。

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/WPF-Windows%2010%2F11-0078D6?logo=windows11&logoColor=white)
![Platform](https://img.shields.io/badge/platform-x64-5C2D91)
![Status](https://img.shields.io/badge/status-早期%2F个人工具-orange)

<!-- 截图：放进 docs/screenshot.png 后取消注释 -->
<!-- ![TapTerm 截图](docs/screenshot.png) -->

</div>

---

## 它解决什么

AI CLI 越来越多，每个的命令、快捷键、配置位置都不一样，**记不住**。TapTerm 挡在这些 CLI 前面：

- 🖱 **点按钮注入命令** —— 切模型、恢复会话、压缩上下文，一键搞定
- 📝 **一键编辑配置** —— 打开 `settings.json` / `AGENTS.md`
- 🧩 **管理技能** —— 查看 / 搜索 / 添加 / 删除技能
- 🗂 **多工作区** —— 每个 CLI + 项目文件夹一个标签，**切换不丢会话**

> 跟 [Nebula](https://github.com/Kuddev/nebula) 的区别：Nebula 卖点是「会话驻留 + 完成通知」；TapTerm 卖点是「命令记忆外包 + 配置/技能中心」。两者解决不同问题。

## 特性

- **嵌入真实终端**（ConPTY + 官方 Windows Terminal 渲染器）
- **鼠标选择 + 复制粘贴 + 智能 Ctrl+C**（有选中→复制，无选中→中断）
- **动作四类**：注入文本 / 换进程带参数 / 开配置文件 / 注入按键
- **Ctrl+K 命令面板** —— 模糊搜索 + 执行任意动作
- **选指定会话恢复** —— 下拉历史会话（标题=首条消息），直接 `--session` 恢复
- **数据驱动** —— 菜单/快捷键/技能全由 profile JSON 决定，**改 JSON 不用重编译**
- **深色主题**

## 快速开始

前置：**.NET 10 SDK（x64）** · Windows 10/11

```bash
git clone <repo>
cd TapTerm
dotnet build src -c Debug
```

运行（任选其一）：

```bash
dotnet run --project src
# 或双击
src\bin\Debug\net10.0-windows\win-x64\TapTerm.exe
```

> ⚠ 你的 AI CLI 若需要 API key，确保它们在 **Windows 用户环境变量**里（GUI 进程要能继承到）。

## 怎么用

1. **建工作区**：`工作区 ▸ 新建…` → 选 CLI（如 pi）+ 项目文件夹。
2. **点动作**：菜单栏按类别下拉，或快捷键行点 pinned 动作，或 **Ctrl+K** 搜。
3. **技能**：`技能 ▸ 管理技能…` → 目录随当前 CLI 变，可增删查改。
4. **复制粘贴**：终端里鼠标拖选 → `Ctrl+C` 复制；`Ctrl+V` 粘贴。
5. **改命令**：直接编辑 `%AppData%\TapTerm\profiles\pi.json`，**重启即生效**。

<details>
<summary>动作 JSON 示例</summary>

```json
{ "label": "切换模型", "category": "模型", "type": "Relaunch",
  "args": ["--model", "${model}"], "pin": true,
  "params": [{ "name": "model", "type": "Choice",
               "choices": ["QwenToken/qwen3.8-max-preview", "QwenCode/qwen3.7-plus"] }] }
```

- `type`：`Relaunch`(换进程) / `Inject`(注入文本) / `EditConfig`(开文件) / `Keyseq`(注入按键)
- `pin: true` → 固定到快捷键行
- `params` + `${name}` → 点按钮时弹窗填值

</details>

## 配置

`%AppData%\TapTerm\`：

| 文件 | 作用 |
|---|---|
| `profiles/pi.json` | pi 的动作 / 技能目录 / 启动命令（**改它重启生效**） |
| `workspaces.json` | 工作区列表 |

首次运行自动种入默认 `pi.json`。

## 打包上架

```bash
powershell -ExecutionPolicy Bypass -File msix/build-msix.ps1   # → msix/TapTerm.msix
```

生成 self-contained 的 MSIX，可直接上传 Windows Store。完整步骤见 [STORE.md](STORE.md)。

## 文档

- 📘 [README.md](README.md) —— 你正在看（介绍 + 使用）
- 🏗 [ARCHITECTURE.md](ARCHITECTURE.md) —— 项目架构（代码结构 / 数据模型 / 运行机制）
- 🧠 [DESIGN.md](DESIGN.md) —— 设计文档（定位 / 决策 / 选型权衡）
- 📦 [STORE.md](STORE.md) —— MSIX 打包与 Store 上架

## 路线图

- [x] 嵌入终端 + 动作四类 + 工作区
- [x] 多标签（保活）/ 技能管理 / SessionProvider / Ctrl+K 面板
- [x] MSIX 打包
- [ ] claude-code 等 profile
- [ ] 真实 logo / 每标签 ×关闭 / pi 压缩上下文命令

## License

暂无（个人项目）。
