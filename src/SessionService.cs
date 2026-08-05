using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TapTerm;

/// <summary>
/// pi 的会话仓库读取（SessionProvider，目前 pi 专用）。
/// pi 会话存于 ~/.pi/agent/sessions/&lt;编码后的cwd&gt;/&lt;时间戳&gt;_&lt;UUID&gt;.jsonl
/// </summary>
public static class SessionService
{
    private static readonly string PiSessionsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".pi", "agent", "sessions");

    // pi 的 cwd→目录名编码：":" "\" "/" → "-"，前后包 "--"
    public static string EncodeCwd(string cwd) =>
        "--" + Regex.Replace(cwd ?? "", @"[:\\/]", "-") + "--";

    /// <summary>列出某工作区的历史会话：label = "首条用户消息 · 时间"，value = 会话 UUID，最新在前。</summary>
    public static List<ChoiceItem> ListSessions(string workspaceFolder)
    {
        var rows = new List<(string ts, string uuid, string title)>();
        var dir = Path.Combine(PiSessionsDir, EncodeCwd(workspaceFolder ?? ""));
        if (!Directory.Exists(dir)) return new List<ChoiceItem>();

        foreach (var f in Directory.GetFiles(dir, "*.jsonl"))
        {
            var name = Path.GetFileNameWithoutExtension(f); // <timestamp>_<uuid>
            var idx = name.LastIndexOf('_');
            if (idx <= 0) continue;
            var ts = name.Substring(0, idx);
            var uuid = name.Substring(idx + 1);
            rows.Add((ts, uuid, FirstUserMessage(f)));
        }

        return rows
            .OrderByDescending(x => x.ts)
            .Select(x => new ChoiceItem
            {
                Label = string.IsNullOrEmpty(x.title)
                    ? FormatTs(x.ts)
                    : $"{x.title}  ·  {FormatTs(x.ts)}",
                Value = x.uuid,
            })
            .ToList();
    }

    /// <summary>读取会话首条用户消息，作为标题（找不到返回空）。</summary>
    private static string FirstUserMessage(string file)
    {
        try
        {
            using var sr = new StreamReader(file);
            string? line;
            while ((line = sr.ReadLine()) != null)
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.TryGetProperty("type", out var t) && t.GetString() == "message"
                    && root.TryGetProperty("message", out var msg)
                    && msg.TryGetProperty("role", out var role) && role.GetString() == "user"
                    && msg.TryGetProperty("content", out var content) && content.GetArrayLength() > 0)
                {
                    if (content[0].TryGetProperty("text", out var textEl))
                        return CleanTitle(textEl.GetString());
                }
            }
        }
        catch { }
        return "";
    }

    private static string CleanTitle(string? text)
    {
        var t = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        if (string.IsNullOrEmpty(t)) return "";
        return t.Length > 60 ? t.Substring(0, 60) + "…" : t;
    }

    // 文件名时间戳 "2026-08-05T01-55-38-765Z" → "2026-08-05 01:55:38"
    private static string FormatTs(string ts)
    {
        try
        {
            var d = ts.Split('T');
            if (d.Length < 2) return ts;
            var t = d[1].Split('-');
            return $"{d[0]} {t[0]}:{t[1]}:{t[2]}";
        }
        catch { return ts; }
    }
}
