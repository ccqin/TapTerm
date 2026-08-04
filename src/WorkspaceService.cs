using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace TapTerm;

/// <summary>工作区列表的加载/保存（%AppData%\TapTerm\workspaces.json）</summary>
public static class WorkspaceService
{
    private static readonly string AppDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TapTerm");
    private static readonly string WorkspacesFile = Path.Combine(AppDir, "workspaces.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    public static List<Workspace> Load()
    {
        if (!File.Exists(WorkspacesFile))
        {
            var seed = new List<Workspace>
            {
                new()
                {
                    Name = "默认",
                    ProfileId = "pi",
                    Folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    AutoResume = false,
                }
            };
            Save(seed);
            return seed;
        }
        try { return JsonSerializer.Deserialize<List<Workspace>>(File.ReadAllText(WorkspacesFile), JsonOpts) ?? new(); }
        catch { return new(); }
    }

    public static void Save(List<Workspace> workspaces)
    {
        Directory.CreateDirectory(AppDir);
        File.WriteAllText(WorkspacesFile, JsonSerializer.Serialize(workspaces, JsonOpts));
    }
}
