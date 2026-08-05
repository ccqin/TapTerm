namespace TapTerm;

/// <summary>内置默认 profile（首次运行写入 %AppData%\TapTerm\profiles\，之后以那份文件为准）。</summary>
public static class DefaultProfiles
{
    public const string Pi = """
{
  "id": "pi",
  "displayName": "PI.dev",
  "invoke": "pi --model QwenToken/qwen3.8-max-preview",
  "resumeArg": "-c",

  "skillDirs": [
    { "label": "用户 · AGENTS 共享",  "path": "~/.agents/skills" },
    { "label": "用户 · pi 专属",      "path": "~/.pi/agent/skills" },
    { "label": "项目 · .agents/skills", "path": "${WORKSPACE}/.agents/skills" }
  ],

  "actions": [
    { "label": "新建会话",        "category": "会话", "type": "Relaunch", "args": [], "pin": true },
    { "label": "恢复上次会话",     "category": "会话", "type": "Relaunch", "args": ["-c"] },
    { "label": "选指定会话恢复",   "category": "会话", "type": "Relaunch", "args": ["--session", "${session}"], "pin": true,
      "params": [ { "name": "session", "label": "选择会话", "type": "Choice", "source": "session" } ] },
    { "label": "中断 (Ctrl+C)",   "category": "会话", "type": "Keyseq",  "keys": ["Ctrl+C"], "pin": true },

    { "label": "切换模型",        "category": "模型", "type": "Relaunch", "args": ["--model", "${model}"], "pin": true,
      "params": [
        { "name": "model", "label": "模型", "type": "Choice",
          "choices": ["QwenToken/qwen3.8-max-preview", "QwenCode/qwen3.7-plus", "deepseek/deepseek-v4-pro", "deepseek/deepseek-v4-flash"],
          "default": "QwenToken/qwen3.8-max-preview" }
      ]
    },
    { "label": "会话内切模型 (Ctrl+P)", "category": "模型", "type": "Keyseq", "keys": ["Ctrl+P"], "pin": true },

    { "label": "配置 PI settings.json", "category": "配置", "type": "EditConfig", "target": "~/.pi/agent/settings.json" },
    { "label": "编辑 models.json",      "category": "配置", "type": "EditConfig", "target": "~/.pi/agent/models.json" },
    { "label": "编辑项目 AGENTS.md",     "category": "配置", "type": "EditConfig", "target": "${WORKSPACE}/AGENTS.md" }
  ]
}
""";
}
