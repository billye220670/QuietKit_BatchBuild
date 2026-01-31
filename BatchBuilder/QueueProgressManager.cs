namespace BatchBuilder;

/// <summary>
/// 多项目队列进度管理器
/// </summary>
public class QueueProgressManager
{
    private int _totalProjects;
    private int _currentProjectIndex;
    private double _currentProjectProgress;
    private string _currentProjectName = string.Empty;
    private string _currentStageDetail = string.Empty;

    /// <summary>
    /// 初始化队列
    /// </summary>
    /// <param name="totalProjects">总项目数</param>
    public void InitializeQueue(int totalProjects)
    {
        _totalProjects = totalProjects;
        _currentProjectIndex = 0;
        _currentProjectProgress = 0.0;
        _currentProjectName = string.Empty;
        _currentStageDetail = string.Empty;
    }

    /// <summary>
    /// 当项目开始时调用
    /// </summary>
    /// <param name="index">项目索引（0-based）</param>
    /// <param name="projectName">项目名称</param>
    public void OnProjectStarted(int index, string projectName)
    {
        _currentProjectIndex = index;
        _currentProjectName = projectName;
        _currentProjectProgress = 0.0;
        _currentStageDetail = "准备中...";
    }

    /// <summary>
    /// 当项目进度变化时调用
    /// </summary>
    /// <param name="progress">项目进度 (0.0 - 1.0)</param>
    /// <param name="stageDetail">阶段详情（例如："Cook 阶段 45%"）</param>
    public void OnProjectProgressChanged(double progress, string stageDetail = "")
    {
        _currentProjectProgress = Math.Clamp(progress, 0.0, 1.0);
        if (!string.IsNullOrEmpty(stageDetail))
        {
            _currentStageDetail = stageDetail;
        }
    }

    /// <summary>
    /// 计算整体队列进度 (0.0 - 1.0)
    /// </summary>
    /// <returns>队列总进度</returns>
    public double CalculateOverallProgress()
    {
        if (_totalProjects == 0) return 0.0;
        return (_currentProjectIndex + _currentProjectProgress) / _totalProjects;
    }

    /// <summary>
    /// 获取状态文本
    /// </summary>
    /// <returns>格式化的状态文本，例如："[2/5] MyProject - Cook 阶段 45%"</returns>
    public string GetStatusText()
    {
        if (_totalProjects == 0) return "空闲";

        return $"[{_currentProjectIndex + 1}/{_totalProjects}] {_currentProjectName} - {_currentStageDetail}";
    }

    /// <summary>
    /// 获取当前项目名称
    /// </summary>
    public string CurrentProjectName => _currentProjectName;

    /// <summary>
    /// 获取当前项目进度 (0.0 - 1.0)
    /// </summary>
    public double CurrentProjectProgress => _currentProjectProgress;

    /// <summary>
    /// 获取当前项目索引（1-based）
    /// </summary>
    public int CurrentProjectNumber => _currentProjectIndex + 1;

    /// <summary>
    /// 获取总项目数
    /// </summary>
    public int TotalProjects => _totalProjects;

    /// <summary>
    /// 重置管理器状态
    /// </summary>
    public void Reset()
    {
        _totalProjects = 0;
        _currentProjectIndex = 0;
        _currentProjectProgress = 0.0;
        _currentProjectName = string.Empty;
        _currentStageDetail = string.Empty;
    }
}
