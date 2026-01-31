using System.Windows.Media;

namespace BatchBuilder;

/// <summary>
/// 日志颜色方案 - 统一管理所有日志输出的颜色配置
/// 为后期 UI 自定义主题功能预留扩展空间
/// </summary>
public class LogColorScheme
{
    #region 基础颜色定义

    /// <summary>
    /// 错误颜色 - 红色
    /// 用于：编译错误、打包错误、Git 冲突、致命错误等
    /// </summary>
    public static Color Error { get; set; } = Color.FromRgb(220, 38, 38); // #DC2626

    /// <summary>
    /// 警告颜色 - 橙黄色
    /// 用于：编译警告、打包警告、超时警告、进程无输出警告等
    /// </summary>
    public static Color Warning { get; set; } = Color.FromRgb(245, 158, 11); // #F59E0B

    /// <summary>
    /// 成功颜色 - 蓝色
    /// 用于：UE 关键阶段完成（如 BUILD COMMAND COMPLETED）
    /// </summary>
    public static Color Success { get; set; } = Color.FromRgb(59, 130, 246); // #3B82F6

    /// <summary>
    /// 信息颜色 - 中灰色
    /// 用于：一般信息、进度信息、状态信息等
    /// </summary>
    public static Color Info { get; set; } = Color.FromRgb(107, 114, 128); // #6B7280

    /// <summary>
    /// 路径颜色 - 黑色
    /// 用于：文件路径、目录路径、脚本路径等
    /// </summary>
    public static Color Path { get; set; } = Color.FromRgb(0, 0, 0); // #000000

    #endregion

    #region 阶段颜色定义

    /// <summary>
    /// Git 阶段颜色 - 蓝色
    /// 用于：Git Pull、Git 进度、仓库更新等
    /// </summary>
    public static Color Git { get; set; } = Color.FromRgb(59, 130, 246); // #3B82F6

    /// <summary>
    /// Build 阶段颜色 - 深蓝色
    /// 用于：代码编译、构建进度等
    /// </summary>
    public static Color Build { get; set; } = Color.FromRgb(37, 99, 235); // #2563EB

    /// <summary>
    /// Cook 阶段颜色 - 深绿色
    /// 用于：资源烹饪、Cook 进度等
    /// </summary>
    public static Color Cook { get; set; } = Color.FromRgb(22, 163, 74); // #16A34A

    /// <summary>
    /// 调试信息颜色 - 品红色
    /// 用于：调试日志、诊断信息等（生产环境应隐藏）
    /// </summary>
    public static Color Debug { get; set; } = Color.FromRgb(217, 70, 239); // #D946EF

    #endregion

    #region 辅助方法

    /// <summary>
    /// 重置为默认颜色方案
    /// </summary>
    public static void ResetToDefault()
    {
        Error = Color.FromRgb(220, 38, 38);
        Warning = Color.FromRgb(245, 158, 11);
        Success = Color.FromRgb(59, 130, 246); // 蓝色
        Info = Color.FromRgb(107, 114, 128);
        Path = Color.FromRgb(0, 0, 0);
        Git = Color.FromRgb(59, 130, 246);
        Build = Color.FromRgb(37, 99, 235);
        Cook = Color.FromRgb(22, 163, 74);
        Debug = Color.FromRgb(217, 70, 239);
    }

    /// <summary>
    /// 加载自定义颜色方案（预留接口）
    /// </summary>
    public static void LoadCustomScheme(string schemeName)
    {
        // TODO: Phase 8 - 从配置文件加载自定义颜色方案
        switch (schemeName.ToLower())
        {
            case "dark":
                // 深色主题配色方案
                Error = Color.FromRgb(248, 113, 113);
                Warning = Color.FromRgb(251, 191, 36);
                Success = Color.FromRgb(74, 222, 128);
                Info = Color.FromRgb(156, 163, 175);
                Path = Color.FromRgb(229, 231, 235);
                break;

            case "high-contrast":
                // 高对比度配色方案
                Error = Color.FromRgb(255, 0, 0);
                Warning = Color.FromRgb(255, 165, 0);
                Success = Color.FromRgb(0, 255, 0);
                Info = Color.FromRgb(128, 128, 128);
                Path = Color.FromRgb(0, 0, 0);
                break;

            default:
                ResetToDefault();
                break;
        }
    }

    #endregion
}

/// <summary>
/// 日志类型枚举
/// </summary>
public enum LogType
{
    /// <summary>错误：编译错误、打包错误、Git 冲突等</summary>
    Error,

    /// <summary>警告：编译警告、打包警告、超时警告等</summary>
    Warning,

    /// <summary>成功：操作成功、阶段完成等</summary>
    Success,

    /// <summary>信息：一般日志输出</summary>
    Info,

    /// <summary>路径：文件路径、目录路径等</summary>
    Path,

    /// <summary>Git 阶段日志</summary>
    Git,

    /// <summary>Build 阶段日志</summary>
    Build,

    /// <summary>Cook 阶段日志</summary>
    Cook,

    /// <summary>调试信息</summary>
    Debug
}

/// <summary>
/// 日志分类器 - 智能识别日志类型
/// </summary>
public static class LogClassifier
{
    /// <summary>
    /// 根据日志内容智能判断日志类型
    /// </summary>
    public static LogType ClassifyLogLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return LogType.Info;

        // 1. 错误检测（最高优先级）
        if (IsError(line))
            return LogType.Error;

        // 2. 警告检测
        if (IsWarning(line))
            return LogType.Warning;

        // 3. 成功检测（UE 特定格式）
        if (IsSuccess(line))
            return LogType.Success;

        // 4. 默认为信息（中灰色）
        return LogType.Info;
    }

    /// <summary>
    /// 判断是否为错误日志（严格匹配）
    /// </summary>
    private static bool IsError(string line)
    {
        // 1. 编译阶段：error C...（如 error C2065）
        if (line.Contains("error c", StringComparison.OrdinalIgnoreCase))
            return true;

        // 2. 打包阶段：": Error:" 或 ": Errors:"
        if (line.Contains(": error:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains(": errors:", StringComparison.OrdinalIgnoreCase))
            return true;

        // 3. Git 冲突和致命错误
        if (line.Contains("fatal", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("conflict", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    /// <summary>
    /// 判断是否为警告日志（严格匹配）
    /// </summary>
    private static bool IsWarning(string line)
    {
        // 1. 编译阶段：warning C...（如 warning C4996）
        if (line.Contains("warning c", StringComparison.OrdinalIgnoreCase))
            return true;

        // 2. 打包阶段：": Warning:"
        if (line.Contains(": warning:", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    /// <summary>
    /// 判断是否为成功日志（仅识别 UE 特定格式）
    /// </summary>
    private static bool IsSuccess(string line)
    {
        // 只识别 UE 输出的关键步骤状态变化（用星号包围）
        // 例如：********** BUILD COMMAND COMPLETED **********
        if (line.Contains("**********"))
        {
            if (line.Contains("completed", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("successful", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("succeed", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 获取日志类型对应的颜色
    /// </summary>
    public static Color GetColorForLogType(LogType logType)
    {
        return logType switch
        {
            LogType.Error => LogColorScheme.Error,
            LogType.Warning => LogColorScheme.Warning,
            LogType.Success => LogColorScheme.Success,
            LogType.Info => LogColorScheme.Info,
            LogType.Path => LogColorScheme.Path,
            LogType.Git => LogColorScheme.Git,
            LogType.Build => LogColorScheme.Build,
            LogType.Cook => LogColorScheme.Cook,
            LogType.Debug => LogColorScheme.Debug,
            _ => LogColorScheme.Info
        };
    }
}
