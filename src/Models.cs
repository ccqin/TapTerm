using System.Collections.Generic;

namespace TapTerm;

/// <summary>动作类型（一个按钮 = 一个动作）</summary>
public enum ActionType { Inject, Relaunch, EditConfig, Keyseq }

/// <summary>参数类型</summary>
public enum ParamType { Text, Choice }

/// <summary>动作的参数（点按钮时弹窗收集）</summary>
public class ActionParam
{
    public string Name { get; set; } = "";        // ${name} 占位符的名
    public string Label { get; set; } = "";        // UI 标签
    public ParamType Type { get; set; } = ParamType.Text;
    public List<string>? Choices { get; set; }     // Choice 时的静态可选项
    public string? Source { get; set; }            // "session" = 运行时从会话仓库动态填充（忽略 Choices）
    public string? Default { get; set; }
}

/// <summary>下拉选项：显示标签 + 实际值（会话恢复等场景 标签≠值）</summary>
public class ChoiceItem
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
}

/// <summary>一个动作（菜单项 / 快捷键按钮）</summary>
public class CliAction
{
    public string Label { get; set; } = "";
    public string? Category { get; set; }          // 菜单分组
    public ActionType Type { get; set; }
    public string? Payload { get; set; }            // inject：要注入的文本
    public List<string>? Args { get; set; }         // relaunch：附加参数模板（拼到 profile.Invoke 后）
    public List<string>? Keys { get; set; }         // keyseq：具名按键（Ctrl+C / Ctrl+P / Esc …）
    public string? Target { get; set; }             // edit-config：目标文件路径模板
    public List<ActionParam>? Params { get; set; }
    public bool Pin { get; set; }                   // true = 固定到快捷键行
}

/// <summary>一个技能目录（CLI 读取技能的位置）</summary>
public class SkillDir
{
    public string Label { get; set; } = "";         // 下拉显示名
    public string Path { get; set; } = "";          // 路径模板（支持 ~ / %ENV% / ${WORKSPACE}）
}

/// <summary>一个 CLI 的配置（一个 JSON，可复用可分享）</summary>
public class CliProfile
{
    public string Id { get; set; } = "";            // "pi"
    public string DisplayName { get; set; } = "";   // "PI.dev"
    public string? Invoke { get; set; }             // 基础启动前缀，如 "cmd /c pi --provider X --model Y"
    public string? ResumeArg { get; set; }          // 自动恢复时附加的参数，如 "-c"
    public List<CliAction> Actions { get; set; } = new();
    public List<SkillDir> SkillDirs { get; set; } = new();  // 该 CLI 的技能目录列表
}

/// <summary>工作区 = 工作单位（一个标签 / 一个项目）</summary>
public class Workspace
{
    public string Name { get; set; } = "";
    public string ProfileId { get; set; } = "";     // 引用 CliProfile.Id
    public string Folder { get; set; } = "";        // 项目文件夹（终端 cwd）
    public bool AutoResume { get; set; } = false;   // 打开时用 CLI 的 resume 参数
}
