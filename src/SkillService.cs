using System;
using System.Collections.Generic;
using System.IO;

namespace TapTerm;

/// <summary>一个技能（一个目录 + SKILL.md）</summary>
public class SkillEntry
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Dir { get; set; } = "";         // 技能目录全路径
    public string SkillFile { get; set; } = "";   // SKILL.md 全路径
}

/// <summary>
/// pi 读取的用户级技能目录（AGENTS.md 生态，跨工具共享）。
/// pi 还读 ~/.pi/agent/skills 和项目 .agents/skills，但用户技能主要在这里。
/// </summary>
public static class SkillService
{
    public static string DefaultDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".agents", "skills");

    public static List<SkillEntry> List(string dir)
    {
        var list = new List<SkillEntry>();
        if (!Directory.Exists(dir)) return list;
        foreach (var d in Directory.GetDirectories(dir))
        {
            var sf = Path.Combine(d, "SKILL.md");
            if (!File.Exists(sf)) continue;
            var (name, desc) = ParseFrontmatter(sf);
            list.Add(new SkillEntry
            {
                Name = string.IsNullOrEmpty(name) ? Path.GetFileName(d) : name,
                Description = desc,
                Dir = d,
                SkillFile = sf,
            });
        }
        return list;
    }

    public static SkillEntry Add(string dir, string name, string description)
    {
        Directory.CreateDirectory(dir);
        var skillDir = Path.Combine(dir, name);
        Directory.CreateDirectory(skillDir);
        var sf = Path.Combine(skillDir, "SKILL.md");
        File.WriteAllText(sf,
            "---\n" +
            $"name: {name}\n" +
            $"description: {description}\n" +
            "---\n\n" +
            "<!-- 在这里写技能指令内容 -->\n");
        return new SkillEntry { Name = name, Description = description, Dir = skillDir, SkillFile = sf };
    }

    public static void Delete(SkillEntry s)
    {
        if (Directory.Exists(s.Dir)) Directory.Delete(s.Dir, recursive: true);
    }

    private static (string name, string desc) ParseFrontmatter(string file)
    {
        string name = "", desc = "";
        try
        {
            var lines = File.ReadAllLines(file);
            if (lines.Length == 0 || lines[0].Trim() != "---") return (name, desc);
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.Trim() == "---") break;
                if (line.StartsWith("name:")) name = line.Substring(5).Trim();
                else if (line.StartsWith("description:")) desc = line.Substring(12).Trim();
            }
        }
        catch { }
        return (name, desc);
    }
}
