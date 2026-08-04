using System;
using System.IO;

namespace TapTerm;

/// <summary>路径模板展开：${WORKSPACE}/${CWD} → 工作区目录，%ENV% → 环境变量，~/ → 用户目录。</summary>
public static class PathUtil
{
    public static string Expand(string path, string? workspace)
    {
        if (string.IsNullOrEmpty(path)) return path;
        if (!string.IsNullOrEmpty(workspace))
        {
            path = path.Replace("${WORKSPACE}", workspace)
                       .Replace("${CWD}", workspace);
        }
        path = Environment.ExpandEnvironmentVariables(path);
        if (path.StartsWith("~/") || path.StartsWith("~\\"))
        {
            path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                path.Substring(2));
        }
        return path;
    }
}
