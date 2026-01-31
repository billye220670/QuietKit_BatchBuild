using Newtonsoft.Json;

namespace BatchBuilder;

/// <summary>
/// 应用全局配置
/// </summary>
public class AppConfig
{
    /// <summary>
    /// UE 引擎路径
    /// </summary>
    [JsonProperty("ueEnginePath")]
    public string UeEnginePath { get; set; } = string.Empty;

    /// <summary>
    /// Git 可执行文件路径
    /// </summary>
    [JsonProperty("gitPath")]
    public string GitPath { get; set; } = "git";

    /// <summary>
    /// 项目列表
    /// </summary>
    [JsonProperty("projects")]
    public List<ProjectConfig> Projects { get; set; } = new();

    /// <summary>
    /// 进度显示设置
    /// </summary>
    [JsonProperty("progressSettings")]
    public ProgressSettings ProgressSettings { get; set; } = new();
}

/// <summary>
/// 项目配置
/// </summary>
public class ProjectConfig
{
    /// <summary>
    /// 项目名称
    /// </summary>
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 项目根目录
    /// </summary>
    [JsonProperty("rootPath")]
    public string RootPath { get; set; } = string.Empty;

    /// <summary>
    /// Git Pull 脚本路径
    /// </summary>
    [JsonProperty("gitPullScript")]
    public string GitPullScript { get; set; } = string.Empty;

    /// <summary>
    /// .uproject 文件路径
    /// </summary>
    [JsonProperty("uprojectPath")]
    public string UprojectPath { get; set; } = string.Empty;

    /// <summary>
    /// 打包输出路径
    /// </summary>
    [JsonProperty("outputPath")]
    public string OutputPath { get; set; } = string.Empty;

    /// <summary>
    /// 目标平台 (Win64, Android, Linux 等)
    /// </summary>
    [JsonProperty("platform")]
    public string Platform { get; set; } = "Win64";

    /// <summary>
    /// Cook Flavor (仅 Android 平台使用，如 ASTC, ETC2 等)
    /// </summary>
    [JsonProperty("cookFlavor")]
    public string CookFlavor { get; set; } = string.Empty;

    /// <summary>
    /// 配置类型
    /// </summary>
    [JsonProperty("configuration")]
    public string Configuration { get; set; } = "Development";

    /// <summary>
    /// 是否启用该项目
    /// </summary>
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 额外的构建参数
    /// </summary>
    [JsonProperty("extraArgs")]
    public string ExtraArgs { get; set; } = string.Empty;
}

/// <summary>
/// 进度显示设置
/// </summary>
public class ProgressSettings
{
    /// <summary>
    /// 是否启用进度条显示
    /// </summary>
    [JsonProperty("enableProgressBar")]
    public bool EnableProgressBar { get; set; } = true;

    /// <summary>
    /// Git 阶段权重 (0.0 - 1.0)
    /// </summary>
    [JsonProperty("gitStageWeight")]
    public double GitStageWeight { get; set; } = 0.20;

    /// <summary>
    /// UE 打包阶段权重 (0.0 - 1.0)
    /// </summary>
    [JsonProperty("ueBuildStageWeight")]
    public double UeBuildStageWeight { get; set; } = 0.80;

    /// <summary>
    /// UE 打包子阶段权重分配
    /// </summary>
    [JsonProperty("ueStageWeights")]
    public UEStageWeights UeStageWeights { get; set; } = new();

    /// <summary>
    /// 进度刷新间隔（毫秒）
    /// </summary>
    [JsonProperty("refreshIntervalMs")]
    public int RefreshIntervalMs { get; set; } = 100;

    /// <summary>
    /// 是否启用平滑动画
    /// </summary>
    [JsonProperty("enableSmoothAnimation")]
    public bool EnableSmoothAnimation { get; set; } = true;
}

/// <summary>
/// UE 打包各阶段权重配置
/// </summary>
public class UEStageWeights
{
    /// <summary>
    /// Cook 阶段权重
    /// </summary>
    [JsonProperty("cook")]
    public double Cook { get; set; } = 0.60;

    /// <summary>
    /// Stage 阶段权重
    /// </summary>
    [JsonProperty("stage")]
    public double Stage { get; set; } = 0.15;

    /// <summary>
    /// Pak 阶段权重
    /// </summary>
    [JsonProperty("pak")]
    public double Pak { get; set; } = 0.20;

    /// <summary>
    /// Archive 阶段权重
    /// </summary>
    [JsonProperty("archive")]
    public double Archive { get; set; } = 0.05;
}
