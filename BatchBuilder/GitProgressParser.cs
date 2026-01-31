using System.Text.RegularExpressions;

namespace BatchBuilder;

/// <summary>
/// Git 进度解析器 - 解析 Git 命令的进度输出
/// </summary>
public class GitProgressParser
{
    private static readonly Regex ProgressRegex = new Regex(
        @"(?:Receiving objects|Resolving deltas):\s*(\d+)%\s*\((\d+)/(\d+)\)",
        RegexOptions.Compiled);

    /// <summary>
    /// 解析 Git 输出行，提取进度信息
    /// </summary>
    /// <param name="line">Git 输出行</param>
    /// <returns>解析出的进度信息，如果行中不包含进度则返回 null</returns>
    public GitSubProgress? ParseLine(string line)
    {
        // 解析格式：Receiving objects:  45% (1234/2700)
        // 或：Resolving deltas:  85% (850/1000)
        var match = ProgressRegex.Match(line);
        if (!match.Success) return null;

        return new GitSubProgress
        {
            Percentage = int.Parse(match.Groups[1].Value),
            Current = int.Parse(match.Groups[2].Value),
            Total = int.Parse(match.Groups[3].Value),
            Phase = line.Contains("Receiving") ? "Receiving objects" : "Resolving deltas"
        };
    }
}

/// <summary>
/// Git 子进度信息
/// </summary>
public record GitSubProgress
{
    /// <summary>
    /// 百分比 (0-100)
    /// </summary>
    public int Percentage { get; init; }

    /// <summary>
    /// 当前数量
    /// </summary>
    public int Current { get; init; }

    /// <summary>
    /// 总数量
    /// </summary>
    public int Total { get; init; }

    /// <summary>
    /// 阶段名称 ("Receiving objects" 或 "Resolving deltas")
    /// </summary>
    public string Phase { get; init; } = string.Empty;
}

/// <summary>
/// Git 进度更新事件
/// </summary>
public record GitProgressUpdate
{
    /// <summary>
    /// 仓库名称
    /// </summary>
    public string RepoName { get; init; } = string.Empty;

    /// <summary>
    /// 仓库索引 (0-based)
    /// </summary>
    public int RepoIndex { get; init; }

    /// <summary>
    /// 总仓库数
    /// </summary>
    public int TotalRepos { get; init; }

    /// <summary>
    /// 仓库状态
    /// </summary>
    public GitRepoStatus Status { get; init; }

    /// <summary>
    /// 当前仓库内的子进度 (0.0 - 1.0)
    /// </summary>
    public double SubProgressPercent { get; init; }

    /// <summary>
    /// 错误消息（如果失败）
    /// </summary>
    public string ErrorMessage { get; init; } = string.Empty;

    /// <summary>
    /// 详细信息（例如："Receiving objects 45%"）
    /// </summary>
    public string DetailMessage { get; init; } = string.Empty;

    /// <summary>
    /// 计算总体 Git 阶段进度 (0.0 - 1.0)
    /// </summary>
    public double OverallProgress =>
        (RepoIndex + SubProgressPercent) / TotalRepos;
}

/// <summary>
/// Git 仓库状态
/// </summary>
public enum GitRepoStatus
{
    /// <summary>
    /// 等待中
    /// </summary>
    Pending,

    /// <summary>
    /// 已开始
    /// </summary>
    Started,

    /// <summary>
    /// 拉取中
    /// </summary>
    Pulling,

    /// <summary>
    /// 已完成
    /// </summary>
    Completed,

    /// <summary>
    /// 失败
    /// </summary>
    Failed
}
