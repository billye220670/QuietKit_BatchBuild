using System.Text.RegularExpressions;

namespace BatchBuilder;

/// <summary>
/// UE 打包阶段定义和权重模型
/// </summary>
public static class UEBuildStages
{
    /// <summary>
    /// 各阶段在 UE 打包总时长中的权重（总和为 1.0）
    /// 权重分配：Git 10%, Build 20%, Cook 42%, Stage 10.5%, Pak 14%, Archive 3.5%
    /// </summary>
    public static readonly Dictionary<BuildStage, double> Weights = new()
    {
        [BuildStage.Build] = 0.20,    // Build 阶段占 20%
        [BuildStage.Cook] = 0.42,     // Cook 阶段占 42% (70% * 60%)
        [BuildStage.Stage] = 0.105,   // Stage 阶段占 10.5% (70% * 15%)
        [BuildStage.Pak] = 0.14,      // Pak 阶段占 14% (70% * 20%)
        [BuildStage.Archive] = 0.035  // Archive 阶段占 3.5% (70% * 5%)
    };

    /// <summary>
    /// 将阶段内进度转换为全局进度 (考虑 Git 10% + UE 90% 的分配)
    /// </summary>
    /// <param name="stage">当前阶段</param>
    /// <param name="stageProgress">阶段内进度 (0.0 - 1.0)</param>
    /// <returns>全局进度 (0.0 - 1.0)</returns>
    public static double ToGlobalProgress(BuildStage stage, double stageProgress)
    {
        const double gitWeight = 0.10;  // Git 占总进度的 10%

        double stageStart = gitWeight + GetStageStart(stage);
        double stageWeight = Weights.GetValueOrDefault(stage, 0);

        return stageStart + stageWeight * stageProgress;
    }

    /// <summary>
    /// 获取阶段的起始位置（在总体进度中的相对位置）
    /// </summary>
    private static double GetStageStart(BuildStage stage)
    {
        return stage switch
        {
            BuildStage.Build => 0.00,      // Build 从 10% 开始 (Git后)
            BuildStage.Cook => 0.20,       // Cook 从 30% 开始 (10% + 20%)
            BuildStage.Stage => 0.62,      // Stage 从 72% 开始 (10% + 20% + 42%)
            BuildStage.Pak => 0.725,       // Pak 从 82.5% 开始 (10% + 20% + 42% + 10.5%)
            BuildStage.Archive => 0.865,   // Archive 从 96.5% 开始 (10% + 20% + 42% + 10.5% + 14%)
            _ => 0.0
        };
    }

    /// <summary>
    /// 获取阶段的显示名称
    /// </summary>
    public static string GetDisplayName(BuildStage stage)
    {
        return stage switch
        {
            BuildStage.Build => "Build (编译项目)",
            BuildStage.Cook => "Cook (烹饪资源)",
            BuildStage.Stage => "Stage (暂存文件)",
            BuildStage.Pak => "Pak (打包资源)",
            BuildStage.Archive => "Archive (归档输出)",
            BuildStage.Complete => "完成",
            BuildStage.Failed => "失败",
            _ => "空闲"
        };
    }
}

/// <summary>
/// UE 打包阶段枚举
/// </summary>
public enum BuildStage
{
    Idle,
    Build,
    Cook,
    Stage,
    Pak,
    Archive,
    Complete,
    Failed
}

/// <summary>
/// UE 自动化工具日志解析器
/// </summary>
public class UATLogParser
{
    private readonly Dictionary<BuildStage, Regex[]> _stagePatterns;
    private BuildStage _currentStage = BuildStage.Idle;
    private int _currentStageLineCount = 0; // 当前阶段的输出行数

    /// <summary>
    /// 获取当前构建阶段
    /// </summary>
    public BuildStage CurrentStage => _currentStage;

    public UATLogParser()
    {
        // 定义各阶段的日志锚点匹配模式
        _stagePatterns = new()
        {
            [BuildStage.Build] = new[]
            {
                new Regex(@"\*+ BUILD COMMAND STARTED \*+", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Building.*Editor.*\.\.\.|Building.*Target.*\.\.\.", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"LogCompile:\s*Display:|Compiling C\+\+ source files", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"@progress push", RegexOptions.Compiled | RegexOptions.IgnoreCase)
            },

            [BuildStage.Cook] = new[]
            {
                new Regex(@"\*+ COOK COMMAND STARTED \*+", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"LogCook:\s*Display:\s*Cooking", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Cooking \d+ packages", RegexOptions.Compiled | RegexOptions.IgnoreCase)
            },

            [BuildStage.Stage] = new[]
            {
                new Regex(@"\*+ STAGE COMMAND STARTED \*+", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Staging files", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Deploying now", RegexOptions.Compiled | RegexOptions.IgnoreCase)
            },

            [BuildStage.Pak] = new[]
            {
                new Regex(@"\*+ PAK COMMAND STARTED \*+", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"LogPakFile:\s*Display:\s*Creating pak", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Creating pak file", RegexOptions.Compiled | RegexOptions.IgnoreCase)
            },

            [BuildStage.Archive] = new[]
            {
                new Regex(@"\*+ ARCHIVE COMMAND STARTED \*+", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Archiving to", RegexOptions.Compiled | RegexOptions.IgnoreCase),
                new Regex(@"Copying to archive", RegexOptions.Compiled | RegexOptions.IgnoreCase)
            }
        };
    }

    /// <summary>
    /// 解析日志行，检测阶段切换和进度
    /// </summary>
    /// <param name="line">日志行</param>
    /// <returns>构建进度更新，如果该行不包含进度信息则返回 null</returns>
    public BuildProgressUpdate? ParseLine(string line)
    {
        // 1. 检测阶段切换（只允许向前推进，不允许倒退）
        foreach (var (stage, patterns) in _stagePatterns)
        {
            if (patterns.Any(p => p.IsMatch(line)))
            {
                // 检查是否是阶段推进（防止倒退）
                if (stage != _currentStage && IsStageProgression(_currentStage, stage))
                {
                    _currentStage = stage;
                    _currentStageLineCount = 0; // 重置行计数
                    return new BuildProgressUpdate
                    {
                        Stage = stage,
                        StageProgress = 0.0,
                        GlobalProgress = UEBuildStages.ToGlobalProgress(stage, 0.0),
                        Message = $"开始 {UEBuildStages.GetDisplayName(stage)} 阶段..."
                    };
                }
            }
        }

        // 2. 检测完成标记
        if (Regex.IsMatch(line, @"BUILD SUCCESSFUL|AutomationTool exiting with ExitCode=0", RegexOptions.IgnoreCase))
        {
            return new BuildProgressUpdate
            {
                Stage = BuildStage.Complete,
                GlobalProgress = 1.0,
                Message = "打包完成！"
            };
        }

        // 3. 检测错误
        if (Regex.IsMatch(line, @"Error:|BUILD FAILED|AutomationTool exiting with ExitCode=[^0]", RegexOptions.IgnoreCase))
        {
            return new BuildProgressUpdate
            {
                Stage = BuildStage.Failed,
                IsError = true,
                Message = line.Trim()
            };
        }

        // 4. 尝试提取子进度（优先使用真实进度）
        double? subProgress = TryExtractSubProgress(line);
        if (subProgress.HasValue && _currentStage != BuildStage.Idle)
        {
            return new BuildProgressUpdate
            {
                Stage = _currentStage,
                StageProgress = subProgress.Value,
                GlobalProgress = UEBuildStages.ToGlobalProgress(_currentStage, subProgress.Value)
            };
        }

        // 5. 如果没有真实进度，根据输出行数模拟进度增长
        if (_currentStage != BuildStage.Idle && !string.IsNullOrWhiteSpace(line))
        {
            _currentStageLineCount++;

            // 根据不同阶段估算行数来计算模拟进度
            // Build: 约500行 (编译很多文件)
            // Cook: 约1000行 (Cook很多资源)
            // Stage: 约200行
            // Pak: 约300行
            // Archive: 约100行
            int estimatedLines = _currentStage switch
            {
                BuildStage.Build => 500,
                BuildStage.Cook => 1000,
                BuildStage.Stage => 200,
                BuildStage.Pak => 300,
                BuildStage.Archive => 100,
                _ => 100
            };

            // 计算模拟进度：缓慢增长，最多到 95%（留5%给真实完成信号）
            double simulatedProgress = Math.Min(0.95, (double)_currentStageLineCount / estimatedLines);

            return new BuildProgressUpdate
            {
                Stage = _currentStage,
                StageProgress = simulatedProgress,
                GlobalProgress = UEBuildStages.ToGlobalProgress(_currentStage, simulatedProgress),
                Message = $"{UEBuildStages.GetDisplayName(_currentStage)} 进行中..."
            };
        }

        return null;
    }

    /// <summary>
    /// 尝试从日志行中提取子进度百分比
    /// </summary>
    private double? TryExtractSubProgress(string line)
    {
        // 方案 1：匹配 UAT 自带的 [X/Y] 格式
        var match = Regex.Match(line, @"\[(\d+)/(\d+)\]");
        if (match.Success)
        {
            int current = int.Parse(match.Groups[1].Value);
            int total = int.Parse(match.Groups[2].Value);
            if (total > 0)
            {
                return (double)current / total;
            }
        }

        // 方案 2：匹配显式百分比（如果 UAT 输出包含）
        match = Regex.Match(line, @"(\d+)%");
        if (match.Success)
        {
            int percent = int.Parse(match.Groups[1].Value);
            if (percent >= 0 && percent <= 100)
            {
                return percent / 100.0;
            }
        }

        return null;
    }

    /// <summary>
    /// 检查阶段切换是否是有效的向前推进
    /// </summary>
    /// <param name="currentStage">当前阶段</param>
    /// <param name="newStage">新阶段</param>
    /// <returns>如果是有效的向前推进则返回 true</returns>
    private bool IsStageProgression(BuildStage currentStage, BuildStage newStage)
    {
        // 定义阶段顺序
        var stageOrder = new List<BuildStage>
        {
            BuildStage.Idle,
            BuildStage.Build,
            BuildStage.Cook,
            BuildStage.Stage,
            BuildStage.Pak,
            BuildStage.Archive,
            BuildStage.Complete
        };

        int currentIndex = stageOrder.IndexOf(currentStage);
        int newIndex = stageOrder.IndexOf(newStage);

        // 只允许向前推进（newIndex > currentIndex）或从 Idle 开始
        return currentStage == BuildStage.Idle || newIndex > currentIndex;
    }

    /// <summary>
    /// 重置解析器状态（用于开始新的构建）
    /// </summary>
    public void Reset()
    {
        _currentStage = BuildStage.Idle;
        _currentStageLineCount = 0;
    }
}

/// <summary>
/// 构建进度更新事件
/// </summary>
public record BuildProgressUpdate
{
    /// <summary>
    /// 当前阶段
    /// </summary>
    public BuildStage Stage { get; init; }

    /// <summary>
    /// 当前阶段内的进度 (0.0 - 1.0)
    /// </summary>
    public double StageProgress { get; init; }

    /// <summary>
    /// 全局进度 (0.0 - 1.0)，考虑了 Git 和 UE 阶段的权重分配
    /// </summary>
    public double GlobalProgress { get; init; }

    /// <summary>
    /// 进度消息
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// 是否为错误信息
    /// </summary>
    public bool IsError { get; init; }
}
