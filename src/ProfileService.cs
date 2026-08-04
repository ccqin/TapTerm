using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TapTerm;

/// <summary>profile 的加载 + 首次运行播种（%AppData%\TapTerm\profiles\）</summary>
public static class ProfileService
{
    private static readonly string AppDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TapTerm");

    public static string ProfilesDir => Path.Combine(AppDir, "profiles");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static CliProfile? Load(string profileId)
    {
        var file = Path.Combine(ProfilesDir, profileId + ".json");
        if (!File.Exists(file)) return null;
        try { return JsonSerializer.Deserialize<CliProfile>(File.ReadAllText(file), JsonOpts); }
        catch { return null; }
    }

    /// <summary>列出所有可用 profile（供工作区对话框选 CLI）。</summary>
    public static List<CliProfile> ListAll()
    {
        var list = new List<CliProfile>();
        if (!Directory.Exists(ProfilesDir)) return list;
        foreach (var f in Directory.GetFiles(ProfilesDir, "*.json"))
        {
            try
            {
                var p = JsonSerializer.Deserialize<CliProfile>(File.ReadAllText(f), JsonOpts);
                if (p != null) list.Add(p);
            }
            catch { /* 忽略坏文件 */ }
        }
        return list;
    }

    /// <summary>首次运行把默认 profile 种进 AppData，之后用户可直接编辑那份文件。</summary>
    public static void EnsureSeeded()
    {
        Directory.CreateDirectory(ProfilesDir);
        var piFile = Path.Combine(ProfilesDir, "pi.json");
        if (!File.Exists(piFile))
            File.WriteAllText(piFile, DefaultProfiles.Pi);
    }
}
