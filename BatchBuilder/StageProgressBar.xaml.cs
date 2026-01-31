using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BatchBuilder;

/// <summary>
/// 分段进度条控件 - 显示 Git 和 UE 打包各阶段的进度
/// </summary>
public partial class StageProgressBar : UserControl
{
    // 保存每个阶段的进度百分比（用于窗口尺寸改变时重新计算）
    private readonly Dictionary<string, (StageStatus status, double progress)> _stageStates = new();

    public StageProgressBar()
    {
        InitializeComponent();

        // 监听尺寸改变事件
        this.SizeChanged += (s, e) => RefreshAllStages();
    }

    /// <summary>
    /// 刷新所有阶段的显示（在窗口尺寸改变时调用）
    /// </summary>
    private void RefreshAllStages()
    {
        foreach (var (name, state) in _stageStates)
        {
            var rect = name switch
            {
                "Git" => GitProgressFill,
                "Build" => BuildProgressFill,
                "Cook" => CookProgressFill,
                "Stage" => StageProgressFill,
                "Pak" => PakProgressFill,
                "Archive" => ArchiveProgressFill,
                _ => null
            };

            if (rect != null)
            {
                ApplyStageStatus(rect, state.status, state.progress);
            }
        }
    }

    /// <summary>
    /// 更新进度显示
    /// </summary>
    /// <param name="globalProgress">全局进度 (0.0 - 1.0)</param>
    /// <param name="currentStage">当前阶段（可选，用于更精确的显示）</param>
    public void UpdateProgress(double globalProgress, string currentStage = "")
    {
        globalProgress = Math.Clamp(globalProgress, 0.0, 1.0);

        // Git 阶段: 0.0 - 0.10
        if (globalProgress >= 0.0 && globalProgress <= 0.10)
        {
            SetStageStatus(GitProgressFill, StageStatus.InProgress, globalProgress / 0.10);
            SetStageStatus(BuildProgressFill, StageStatus.Pending);
            SetStageStatus(CookProgressFill, StageStatus.Pending);
            SetStageStatus(StageProgressFill, StageStatus.Pending);
            SetStageStatus(PakProgressFill, StageStatus.Pending);
            SetStageStatus(ArchiveProgressFill, StageStatus.Pending);
        }
        // Build 阶段: 0.10 - 0.30
        else if (globalProgress > 0.10 && globalProgress <= 0.30)
        {
            SetStageStatus(GitProgressFill, StageStatus.Completed);
            double buildProgress = (globalProgress - 0.10) / 0.20;
            SetStageStatus(BuildProgressFill, StageStatus.InProgress, buildProgress);
            SetStageStatus(CookProgressFill, StageStatus.Pending);
            SetStageStatus(StageProgressFill, StageStatus.Pending);
            SetStageStatus(PakProgressFill, StageStatus.Pending);
            SetStageStatus(ArchiveProgressFill, StageStatus.Pending);
        }
        // Cook 阶段: 0.30 - 0.72 (0.30 + 0.42)
        else if (globalProgress > 0.30 && globalProgress <= 0.72)
        {
            SetStageStatus(GitProgressFill, StageStatus.Completed);
            SetStageStatus(BuildProgressFill, StageStatus.Completed);
            double cookProgress = (globalProgress - 0.30) / 0.42;
            SetStageStatus(CookProgressFill, StageStatus.InProgress, cookProgress);
            SetStageStatus(StageProgressFill, StageStatus.Pending);
            SetStageStatus(PakProgressFill, StageStatus.Pending);
            SetStageStatus(ArchiveProgressFill, StageStatus.Pending);
        }
        // Stage 阶段: 0.72 - 0.825 (0.72 + 0.105)
        else if (globalProgress > 0.72 && globalProgress <= 0.825)
        {
            SetStageStatus(GitProgressFill, StageStatus.Completed);
            SetStageStatus(BuildProgressFill, StageStatus.Completed);
            SetStageStatus(CookProgressFill, StageStatus.Completed);
            double stageProgress = (globalProgress - 0.72) / 0.105;
            SetStageStatus(StageProgressFill, StageStatus.InProgress, stageProgress);
            SetStageStatus(PakProgressFill, StageStatus.Pending);
            SetStageStatus(ArchiveProgressFill, StageStatus.Pending);
        }
        // Pak 阶段: 0.825 - 0.965 (0.825 + 0.14)
        else if (globalProgress > 0.825 && globalProgress <= 0.965)
        {
            SetStageStatus(GitProgressFill, StageStatus.Completed);
            SetStageStatus(BuildProgressFill, StageStatus.Completed);
            SetStageStatus(CookProgressFill, StageStatus.Completed);
            SetStageStatus(StageProgressFill, StageStatus.Completed);
            double pakProgress = (globalProgress - 0.825) / 0.14;
            SetStageStatus(PakProgressFill, StageStatus.InProgress, pakProgress);
            SetStageStatus(ArchiveProgressFill, StageStatus.Pending);
        }
        // Archive 阶段: 0.965 - 1.0 (0.965 + 0.035)
        else if (globalProgress > 0.965)
        {
            SetStageStatus(GitProgressFill, StageStatus.Completed);
            SetStageStatus(BuildProgressFill, StageStatus.Completed);
            SetStageStatus(CookProgressFill, StageStatus.Completed);
            SetStageStatus(StageProgressFill, StageStatus.Completed);
            SetStageStatus(PakProgressFill, StageStatus.Completed);

            if (globalProgress >= 1.0)
            {
                // 100% 完成，Archive 阶段变绿
                SetStageStatus(ArchiveProgressFill, StageStatus.Completed);
            }
            else
            {
                // Archive 阶段进行中
                double archiveProgress = (globalProgress - 0.965) / 0.035;
                SetStageStatus(ArchiveProgressFill, StageStatus.InProgress, archiveProgress);
            }
        }
    }

    /// <summary>
    /// 设置阶段状态和颜色（使用填充Rectangle）
    /// </summary>
    private void SetStageStatus(System.Windows.Shapes.Rectangle fillRect, StageStatus status, double progress = 1.0)
    {
        progress = Math.Clamp(progress, 0.0, 1.0);

        // 确定阶段名称并保存状态
        string stageName = fillRect.Name switch
        {
            "GitProgressFill" => "Git",
            "BuildProgressFill" => "Build",
            "CookProgressFill" => "Cook",
            "StageProgressFill" => "Stage",
            "PakProgressFill" => "Pak",
            "ArchiveProgressFill" => "Archive",
            _ => ""
        };

        if (!string.IsNullOrEmpty(stageName))
        {
            _stageStates[stageName] = (status, progress);
        }

        // 应用视觉效果
        ApplyStageStatus(fillRect, status, progress);
    }

    /// <summary>
    /// 应用阶段状态的视觉效果
    /// </summary>
    private void ApplyStageStatus(System.Windows.Shapes.Rectangle fillRect, StageStatus status, double progress)
    {
        progress = Math.Clamp(progress, 0.0, 1.0);

        // 获取父级Border的实际宽度
        var parent = fillRect.Parent as Grid;
        double totalWidth = parent?.ActualWidth ?? 100;

        switch (status)
        {
            case StageStatus.Pending:
                // 等待中：宽度为0（不显示填充）
                fillRect.Width = 0;
                break;

            case StageStatus.InProgress:
                // 进行中：蓝色填充，宽度根据进度变化
                fillRect.Fill = new SolidColorBrush(Color.FromRgb(74, 144, 226)); // #4A90E2
                fillRect.Width = totalWidth * progress;
                break;

            case StageStatus.Completed:
                // 已完成：绿色填充，宽度100%
                fillRect.Fill = new SolidColorBrush(Color.FromRgb(76, 175, 80)); // 绿色
                fillRect.Width = totalWidth;
                break;

            case StageStatus.Failed:
                // 失败：红色填充，宽度100%
                fillRect.Fill = new SolidColorBrush(Color.FromRgb(244, 67, 54)); // 红色
                fillRect.Width = totalWidth;
                break;
        }
    }

    /// <summary>
    /// 重置进度条到初始状态
    /// </summary>
    public void Reset()
    {
        SetStageStatus(GitProgressFill, StageStatus.Pending);
        SetStageStatus(BuildProgressFill, StageStatus.Pending);
        SetStageStatus(CookProgressFill, StageStatus.Pending);
        SetStageStatus(StageProgressFill, StageStatus.Pending);
        SetStageStatus(PakProgressFill, StageStatus.Pending);
        SetStageStatus(ArchiveProgressFill, StageStatus.Pending);
    }

    /// <summary>
    /// 设置失败状态（某个阶段失败时调用）
    /// </summary>
    public void SetFailed(string failedStage)
    {
        System.Windows.Shapes.Rectangle? failedRect = failedStage switch
        {
            "Git" => GitProgressFill,
            "Build" => BuildProgressFill,
            "Cook" => CookProgressFill,
            "Stage" => StageProgressFill,
            "Pak" => PakProgressFill,
            "Archive" => ArchiveProgressFill,
            _ => null
        };

        if (failedRect != null)
        {
            SetStageStatus(failedRect, StageStatus.Failed);
        }
    }
}

/// <summary>
/// 阶段状态枚举
/// </summary>
public enum StageStatus
{
    Pending,      // 等待中
    InProgress,   // 进行中
    Completed,    // 已完成
    Failed        // 失败
}
