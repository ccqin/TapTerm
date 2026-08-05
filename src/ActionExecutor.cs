using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using EasyWindowsTerminalControl;

namespace TapTerm;

/// <summary>具名按键 → ConPTY 字节序列</summary>
public static class KeyMap
{
    public static byte[] ToBytes(string name) => name switch
    {
        "Ctrl+C" or "CtrlC" => new byte[] { 0x03 },
        "Ctrl+D" => new byte[] { 0x04 },
        "Ctrl+P" => new byte[] { 0x10 },
        "Ctrl+Z" => new byte[] { 0x1A },
        "Ctrl+L" => new byte[] { 0x0C },
        "Esc" or "Escape" => new byte[] { 0x1B },
        "Enter" or "Return" => new byte[] { 0x0D },
        "Tab" => new byte[] { 0x09 },
        "Backspace" => new byte[] { 0x7F },
        "Up" => new byte[] { 0x1B, 0x5B, 0x41 },
        "Down" => new byte[] { 0x1B, 0x5B, 0x42 },
        "Right" => new byte[] { 0x1B, 0x5B, 0x43 },
        "Left" => new byte[] { 0x1B, 0x5B, 0x44 },
        _ => Encoding.UTF8.GetBytes(name), // 兜底：当文本注入
    };
}

/// <summary>把一个 CliAction 在给定终端上执行掉</summary>
public class ActionExecutor
{
    private readonly EasyTerminalControl _term;
    private readonly CliProfile _profile;

    public ActionExecutor(EasyTerminalControl term, CliProfile profile)
    {
        _term = term;
        _profile = profile;
    }

    public void Execute(CliAction action, Dictionary<string, string> values)
    {
        // 内置变量
        var cwd = _term.WorkingDirectory ?? "";
        values["WORKSPACE"] = cwd;
        values["CWD"] = cwd;

        switch (action.Type)
        {
            case ActionType.Inject:
                if (_term.ConPTYTerm?.TermProcIsStarted == true && action.Payload != null)
                    _term.ConPTYTerm.WriteToTerm(Substitute(action.Payload, values));
                break;

            case ActionType.Keyseq:
                if (_term.ConPTYTerm?.TermProcIsStarted == true && action.Keys != null)
                    foreach (var k in action.Keys)
                        _term.ConPTYTerm.WriteToTermBinary(KeyMap.ToBytes(k));
                break;

            case ActionType.Relaunch:
                _term.StartupCommandLine = BuildRelaunchCommand(action, values);
                _term.RestartTerm();
                break;

            case ActionType.EditConfig:
                if (action.Target != null)
                    OpenInEditor(ExpandPath(Substitute(action.Target, values)));
                break;
        }
    }

    // npm/pipx 全局 CLI（.cmd）必须经 cmd /c 启动，否则 CreateProcess 解析不了 PATHEXT
    public static string WrapInvoke(string invoke)
    {
        if (string.IsNullOrEmpty(invoke)) return "cmd.exe";
        if (!invoke.StartsWith("cmd ", StringComparison.OrdinalIgnoreCase)
            && !invoke.StartsWith("cmd.exe", StringComparison.OrdinalIgnoreCase))
            invoke = "cmd /c " + invoke;
        return invoke;
    }

    private string BuildRelaunchCommand(CliAction action, Dictionary<string, string> values)
    {
        var invoke = WrapInvoke(_profile.Invoke ?? "");
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(invoke)) parts.Add(invoke);
        if (action.Args != null)
            foreach (var a in action.Args) parts.Add(Quote(Substitute(a, values)));
        return string.Join(" ", parts);
    }

    private static string Substitute(string template, Dictionary<string, string> values)
    {
        var result = template;
        foreach (var kv in values)
            result = result.Replace("${" + kv.Key + "}", kv.Value);
        return result;
    }

    private static string Quote(string arg) =>
        arg.Contains(' ') && !(arg.StartsWith("\"") && arg.EndsWith("\"")) ? "\"" + arg + "\"" : arg;

    private static string ExpandPath(string p)
    {
        p = Environment.ExpandEnvironmentVariables(p);
        if (p.StartsWith("~/") || p.StartsWith("~\\"))
            p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), p.Substring(2));
        return p;
    }

    private static void OpenInEditor(string file)
    {
        if (!File.Exists(file))
        {
            var dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(file, "");
        }
        // 优先 VS Code，失败回退记事本
        try
        {
            Process.Start(new ProcessStartInfo("code", "\"" + file + "\"") { UseShellExecute = false });
        }
        catch
        {
            Process.Start(new ProcessStartInfo("notepad.exe", "\"" + file + "\"") { UseShellExecute = true });
        }
    }
}
