
# Phase 7: 分阶段进度条系统 - 需求规格说明

> **基于已完成的 Phase 1-6**，本阶段目标是为现有的 Git + UE 打包流程添加**可视化分阶段进度条**

---

## 一、总体目标

### 1.1 核心功能
在现有的单/多项目打包流程中，提供**统一的分阶段进度可视化**：

```
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Git 阶段 (20%)              UE 打包阶段 (80%)
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[Repo A][Repo B][Repo C] → [Cook  ][Stage][Pak][Archive]
  ✓      ✓       ▶ 45%       待处理  待处理 待处理 待处理
```

### 1.2 设计原则
- **非侵入性**：不破坏现有 Phase 1-6 的架构
- **可配置性**：阶段权重、锚点模式可通过 JSON 配置
- **向后兼容**：无进度信息时降级为传统日志模式
- **多项目支持**：队列处理时正确切换进度上下文

---

## 二、Phase 7-1：Git 拉取进度增强

### 2.1 当前状态评估
**Phase 1-2 已实现**：
- ✅ Git 命令执行
- ✅ .bat 脚本执行
- ✅ 输出重定向到 UI

**缺失功能**：
- ❌ 无法感知多个仓库的总进度
- ❌ 无法解析 Git 自身的进度信息
- ❌ 无法在 UI 中显示"正在拉取 Repo X (Y%)"

---

### 2.2 改造方案

#### 2.2.1 改造目标
| 改造点 | 原方案 | 新方案 |
|--------|--------|--------|
| **进度感知** | 仅显示滚动日志 | 识别仓库数量 + 解析 Git 进度输出 |
| **阶段标记** | 无 | 输出 `##REPO_BEGIN\|END\|FAIL` 标记 |
| **UI 展示** | 单一进度条（或无进度） | 分段进度条：Git 阶段占 20% |

#### 2.2.2 实现方式
**选项 A：改造现有 .bat 脚本**
```batch
@echo off
setlocal enabledelayedexpansion

:: 定义仓库列表（从配置读取）
set "repos=RepoA RepoB RepoC"

for %%R in (%repos%) do (
    echo ##REPO_BEGIN %%R
    cd /d "%%R" || (
        echo ##REPO_FAIL %%R Directory not found
        exit /b 1
    )
    
    :: 关键：添加 --progress 参数
    git pull --progress origin main 2>&1
    
    if errorlevel 1 (
        echo ##REPO_FAIL %%R Git pull failed
        exit /b 1
    )
    echo ##REPO_END %%R
)
```

**选项 B：在 C# 中直接调用 Git（推荐）**
```csharp
public class GitProgressExecutor
{
    public async Task<bool> UpdateRepositoriesAsync(
        List<RepositoryConfig> repos, 
        IProgress<GitProgressUpdate> progress,
        CancellationToken ct)
    {
        int totalRepos = repos.Count;
        
        for (int i = 0; i < totalRepos; i++)
        {
            var repo = repos[i];
            progress.Report(new GitProgressUpdate
            {
                RepoName = repo.Name,
                RepoIndex = i,
                TotalRepos = totalRepos,
                Status = GitRepoStatus.Started
            });
            
            bool success = await ExecuteGitPullAsync(repo, progress, ct);
            
            if (!success)
            {
                progress.Report(new GitProgressUpdate 
                { 
                    Status = GitRepoStatus.Failed, 
                    ErrorMessage = GetLastError() 
                });
                return false;
            }
            
            progress.Report(new GitProgressUpdate 
            { 
                Status = GitRepoStatus.Completed 
            });
        }
        
        return true;
    }
    
    private async Task<bool> ExecuteGitPullAsync(...)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = $"pull --progress origin {repo.Branch}",
            WorkingDirectory = repo.Path,
            RedirectStandardError = true,  // Git 进度在 stderr
            // ... 其他配置
        };
        
        // 使用现有的 ProcessHelper（Phase 1）
        return await ProcessHelper.ExecuteAsync(psi, OnGitOutput, ct);
    }
}
```

**推荐方案 B 的理由**：
- 利用现有的 `ProcessHelper`（Phase 1）
- 更精确的进度控制
- 避免 .bat 脚本解析的复杂性
- 跨平台兼容性更好

---

#### 2.2.3 进度解析器设计

```csharp
public class GitProgressParser
{
    private static readonly Regex ProgressRegex = new Regex(
        @"(?:Receiving objects|Resolving deltas):\s*(\d+)%\s*\((\d+)/(\d+)\)",
        RegexOptions.Compiled);
    
    public GitSubProgress? ParseLine(string line)
    {
        // 解析格式：Receiving objects:  45% (1234/2700)
        var match = ProgressRegex.Match(line);
        if (!match.Success) return null;
        
        return new GitSubProgress
        {
            Percentage = int.Parse(match.Groups[1].Value),
            Current = int.Parse(match.Groups[2].Value),
            Total = int.Parse(match.Groups[3].Value)
        };
    }
}

public record GitProgressUpdate
{
    public string RepoName { get; init; }
    public int RepoIndex { get; init; }
    public int TotalRepos { get; init; }
    public GitRepoStatus Status { get; init; }
    public double SubProgressPercent { get; init; }  // 当前仓库内的进度 0-1
    public string ErrorMessage { get; init; }
    
    // 计算总体进度：[0, 1]
    public double OverallProgress => 
        (RepoIndex + SubProgressPercent) / TotalRepos;
}

public enum GitRepoStatus
{
    Pending,
    Started,
    Pulling,
    Completed,
    Failed
}
```

---

#### 2.2.4 配置文件扩展

**在现有 JSON 配置（Phase 3）中添加**：
```json
{
  "GitSettings": {
    "Repositories": [
      {
        "Name": "MainRepo",
        "Path": ".",
        "Branch": "main",
        "Remote": "origin"
      },
      {
        "Name": "ArtAssets",
        "Path": "Content/ExternalArt",
        "Branch": "develop",
        "Remote": "origin"
      }
    ],
    "EnableProgressParsing": true,
    "TimeoutSeconds": 300
  },
  
  "ProgressWeights": {
    "GitStage": 0.20,
    "UEBuildStage": 0.80
  }
}
```

---

### 2.3 UI 改造要点

#### 2.3.1 主进度条分段显示
```xml
<!-- MainWindow.xaml 改造 -->
<Grid>
    <!-- 总进度条 -->
    <ProgressBar x:Name="TotalProgressBar" Height="30" />
    
    <!-- 阶段分割线标记 -->
    <Canvas>
        <!-- Git 阶段结束线 (20% 位置) -->
        <Line X1="20%" Y1="0" X2="20%" Y2="30" 
              Stroke="White" StrokeThickness="2"/>
        
        <!-- Cook 阶段结束线 (68% 位置: 20% + 80%*0.6) -->
        <Line X1="68%" Y1="0" X2="68%" Y2="30" 
              Stroke="White" StrokeThickness="2"/>
        
        <!-- 其他阶段线... -->
    </Canvas>
    
    <!-- 阶段标签 -->
    <StackPanel Orientation="Horizontal">
        <TextBlock Text="Git" Width="20%" TextAlignment="Center"/>
        <TextBlock Text="Cook" Width="48%" TextAlignment="Center"/>
        <TextBlock Text="Stage" Width="12%" TextAlignment="Center"/>
        <!-- ... -->
    </StackPanel>
</Grid>
```

#### 2.3.2 当前阶段详情
```xml
<StackPanel x:Name="CurrentStagePanel">
    <TextBlock x:Name="StageTitle" 
               Text="正在拉取仓库..."
               FontSize="16" FontWeight="Bold"/>
    
    <TextBlock x:Name="StageDetail" 
               Text="[2/5] ArtAssets: Receiving objects 45%"
               Foreground="Gray"/>
    
    <ProgressBar x:Name="SubProgressBar" 
                 Height="10" Margin="0,5"/>
</StackPanel>
```

---

## 三、Phase 7-2：UE 打包进度增强

### 3.1 当前状态评估
**Phase 4 已实现**：
- ✅ 调用 RunUAT.bat 执行打包
- ✅ 捕获输出日志
- ✅ 错误处理

**缺失功能**：
- ❌ 无法识别 Cook/Stage/Pak/Archive 阶段
- ❌ 无法提供可预测的进度（仅日志滚动）
- ❌ 用户不知道"还需要多久"

---

### 3.2 改造方案

#### 3.2.1 阶段权重模型

```csharp
public static class UEBuildStages
{
    // 基础权重（在 UE 打包的 80% 总权重内分配）
    public static readonly Dictionary<BuildStage, double> Weights = new()
    {
        [BuildStage.Cook]    = 0.60,  // 占 UE 阶段的 60%
        [BuildStage.Stage]   = 0.15,  // 占 UE 阶段的 15%
        [BuildStage.Pak]     = 0.20,  // 占 UE 阶段的 20%
        [BuildStage.Archive] = 0.05   // 占 UE 阶段的 5%
    };
    
    // 转换为全局进度（Git 占 20%，UE 占 80%）
    public static double ToGlobalProgress(BuildStage stage, double stageProgress)
    {
        double gitWeight = 0.20;
        double ueWeight = 0.80;
        
        double stageStart = gitWeight + ueWeight * GetStageStart(stage);
        double stageWeight = ueWeight * Weights[stage];
        
        return stageStart + stageWeight * stageProgress;
    }
    
    private static double GetStageStart(BuildStage stage)
    {
        return stage switch
        {
            BuildStage.Cook => 0.00,
            BuildStage.Stage => 0.60,
            BuildStage.Pak => 0.75,
            BuildStage.Archive => 0.95,
            _ => 0.0
        };
    }
}

public enum BuildStage
{
    Idle,
    Cook,
    Stage,
    Pak,
    Archive,
    Complete,
    Failed
}
```

---

#### 3.2.2 日志锚点解析器

```csharp
public class UATLogParser
{
    private readonly Dictionary<BuildStage, Regex[]> _stagePatterns;
    private BuildStage _currentStage = BuildStage.Idle;
    
    public UATLogParser()
    {
        // 从配置加载或使用默认值
        _stagePatterns = new()
        {
            [BuildStage.Cook] = new[]
            {
                new Regex(@"\*+ COOK COMMAND STARTED \*+", RegexOptions.Compiled),
                new Regex(@"LogCook:\s*Display:\s*Cooking", RegexOptions.Compiled)
            },
            
            [BuildStage.Stage] = new[]
            {
                new Regex(@"\*+ STAGE COMMAND STARTED \*+", RegexOptions.Compiled),
                new Regex(@"Staging files", RegexOptions.Compiled)
            },
            
            [BuildStage.Pak] = new[]
            {
                new Regex(@"\*+ PAK COMMAND STARTED \*+", RegexOptions.Compiled),
                new Regex(@"LogPakFile:\s*Display:\s*Creating pak", RegexOptions.Compiled)
            },
            
            [BuildStage.Archive] = new[]
            {
                new Regex(@"\*+ ARCHIVE COMMAND STARTED \*+", RegexOptions.Compiled),
                new Regex(@"Archiving to", RegexOptions.Compiled)
            }
        };
    }
    
    public BuildProgressUpdate? ParseLine(string line)
    {
        // 1. 检测阶段切换
        foreach (var (stage, patterns) in _stagePatterns)
        {
            if (patterns.Any(p => p.IsMatch(line)))
            {
                if (stage != _currentStage)
                {
                    _currentStage = stage;
                    return new BuildProgressUpdate
                    {
                        Stage = stage,
                        StageProgress = 0.0,
                        GlobalProgress = UEBuildStages.ToGlobalProgress(stage, 0.0),
                        Message = $"开始 {stage} 阶段..."
                    };
                }
            }
        }
        
        // 2. 检测完成标记
        if (Regex.IsMatch(line, @"BUILD SUCCESSFUL|AutomationTool exiting with ExitCode=0"))
        {
            return new BuildProgressUpdate
            {
                Stage = BuildStage.Complete,
                GlobalProgress = 1.0,
                Message = "打包完成！"
            };
        }
        
        // 3. 检测错误
        if (Regex.IsMatch(line, @"Error:|BUILD FAILED|AutomationTool exiting with ExitCode=[^0]"))
        {
            return new BuildProgressUpdate
            {
                Stage = BuildStage.Failed,
                IsError = true,
                Message = line
            };
        }
        
        // 4. 尝试提取子进度（可选）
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
        
        return null;
    }
    
    private double? TryExtractSubProgress(string line)
    {
        // 方案 1：匹配 UAT 自带百分比
        var match = Regex.Match(line, @"\[(\d+)/(\d+)\]");
        if (match.Success)
        {
            int current = int.Parse(match.Groups[1].Value);
            int total = int.Parse(match.Groups[2].Value);
            return (double)current / total;
        }
        
        // 方案 2：匹配显式百分比（如果 UAT 输出包含）
        match = Regex.Match(line, @"(\d+)%");
        if (match.Success)
        {
            return int.Parse(match.Groups[1].Value) / 100.0;
        }
        
        return null;
    }
}

public record BuildProgressUpdate
{
    public BuildStage Stage { get; init; }
    public double StageProgress { get; init; }  // 当前阶段内进度 [0, 1]
    public double GlobalProgress { get; init; }  // 全局进度 [0, 1]
    public string Message { get; init; }
    public bool IsError { get; init; }
}
```

---

#### 3.2.3 配置化日志锚点

**扩展 Phase 3 的配置文件**：
```json
{
  "UEBuildSettings": {
    "LogAnchors": {
      "Cook": {
        "StartPatterns": [
          "\\*+ COOK COMMAND STARTED \\*+",
          "LogCook:\\s*Display:\\s*Cooking"
        ],
        "EndPatterns": [
          "LogCook: Display: Cooking complete"
        ],
        "ProgressPatterns": [
          "\\[(\\d+)/(\\d+)\\]\\s*Cooking"
        ]
      },
      "Stage": {
        "StartPatterns": ["\\*+ STAGE COMMAND STARTED \\*+"],
        "EndPatterns": ["Staging complete"]
      },
      "Pak": {
        "StartPatterns": ["\\*+ PAK COMMAND STARTED \\*+"],
        "EndPatterns": ["Pak file creation complete"]
      },
      "Archive": {
        "StartPatterns": ["\\*+ ARCHIVE COMMAND STARTED \\*+"],
        "EndPatterns": ["Archive complete"]
      }
    },
    
    "ErrorPatterns": [
      "Error:",
      "BUILD FAILED",
      "AutomationTool exiting with ExitCode=[^0]"
    ]
  }
}
```

---

### 3.3 集成到现有流程

#### 3.3.1 改造 BuildExecutor（Phase 4）

```csharp
public class BuildExecutor
{
    private readonly UATLogParser _logParser;
    private readonly IProgress<BuildProgressUpdate> _progress;
    
    public async Task<bool> ExecuteBuildAsync(
        BuildConfig config,
        CancellationToken ct)
    {
        // Git 阶段（Phase 7-1）
        var gitProgress = new Progress<GitProgressUpdate>(update =>
        {
            // 映射到全局进度（0-0.2）
            double globalProgress = update.OverallProgress * 0.2;
            UpdateUI(globalProgress, $"Git: {update.RepoName} {update.SubProgressPercent:P0}");
        });
        
        bool gitSuccess = await _gitExecutor.UpdateRepositoriesAsync(
            config.Repositories, gitProgress, ct);
        
        if (!gitSuccess) return false;
        
        // UE 打包阶段
        var buildProgress = new Progress<BuildProgressUpdate>(update =>
        {
            UpdateUI(update.GlobalProgress, update.Message);
            
            if (update.IsError)
            {
                LogError(update.Message);
            }
        });
        
        return await ExecuteUATAsync(config, buildProgress, ct);
    }
    
    private async Task<bool> ExecuteUATAsync(
        BuildConfig config,
        IProgress<BuildProgressUpdate> progress,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = config.RunUATPath,
            Arguments = config.UATCommand,
            // ... 使用 Phase 1 的 ProcessHelper 配置
        };
        
        await foreach (string line in ProcessHelper.ExecuteStreamAsync(psi, ct))
        {
            // 解析进度
            var update = _logParser.ParseLine(line);
            if (update != null)
            {
                progress.Report(update);
            }
            
            // 同时输出到日志窗口
            AppendLog(line);
        }
        
        return true;
    }
}
```

---

## 四、Phase 7-3：多项目队列进度

### 4.1 当前状态（Phase 5）
**已实现**：
- ✅ 多项目队列处理
- ✅ 独立日志保存
- ✅ 错误处理

**需要增强**：
- 显示整体队列进度：`项目 2/5 - Cook 45%`
- 正确切换进度上下文

---

### 4.2 队列进度计算

```csharp
public class QueueProgressManager
{
    private int _totalProjects;
    private int _currentProjectIndex;
    private double _currentProjectProgress;
    
    public double CalculateOverallProgress()
    {
        // 公式：(已完成项目数 + 当前项目进度) / 总项目数
        return (_currentProjectIndex + _currentProjectProgress) / _totalProjects;
    }
    
    public void OnProjectStarted(int index, int total)
    {
        _currentProjectIndex = index;
        _totalProjects = total;
        _currentProjectProgress = 0.0;
    }
    
    public void OnProjectProgressChanged(double progress)
    {
        _currentProjectProgress = progress;
    }
    
    public string GetStatusText(string projectName, string stageDetail)
    {
        return $"[{_currentProjectIndex + 1}/{_totalProjects}] {projectName} - {stageDetail}";
    }
}
```

---

### 4.3 UI 多层进度显示

```xml
<StackPanel>
    <!-- 队列总进度 -->
    <TextBlock Text="总体进度 (2/5 个项目)" FontWeight="Bold"/>
    <ProgressBar x:Name="QueueProgressBar" Height="25" Margin="0,5"/>
    
    <Separator Margin="0,10"/>
    
    <!-- 当前项目进度 -->
    <TextBlock Text="当前项目: MyGame_Android" FontWeight="Bold"/>
    <ProgressBar x:Name="ProjectProgressBar" Height="20" Margin="0,5"/>
    
    <!-- 阶段详情 -->
    <TextBlock x:Name="StageDetailText" 
               Text="Cook 阶段 - 处理 Shader 2450/4800"
               Foreground="Gray"/>
</StackPanel>
```

---

## 五、Phase 7-4：UI 组件设计

### 5.1 分段进度条控件

**创建自定义 UserControl**：`StageProgressBar.xaml`

```xml
<UserControl x:Class="YourApp.Controls.StageProgressBar">
    <Grid>
        <Grid.ColumnDefinitions>
            <!-- 根据权重动态生成列 -->
        </Grid.ColumnDefinitions>
        
        <!-- 背景层 -->
        <Border Grid.ColumnSpan="999" Background="#E0E0E0" CornerRadius="4"/>
        
        <!-- 进度层 -->
        <ItemsControl x:Name="StageItemsControl">
            <ItemsControl.ItemsPanel>
                <ItemsPanelTemplate>
                    <Grid/>
                </ItemsPanelTemplate>
            </ItemsControl.ItemsPanel>
            
            <ItemsControl.ItemTemplate>
                <DataTemplate>
                    <Border Background="{Binding ProgressBrush}"
                            Grid.Column="{Binding ColumnIndex}">
                        <TextBlock Text="{Binding StageName}" 
                                   HorizontalAlignment="Center"
                                   VerticalAlignment="Center"
                                   Foreground="White"/>
                    </Border>
                </DataTemplate>
            </ItemsControl.ItemTemplate>
        </ItemsControl>
    </Grid>
</UserControl>
```

**ViewModel**：
```csharp
public class StageProgressViewModel : INotifyPropertyChanged
{
    public ObservableCollection<StageSegment> Stages { get; }
    
    public void UpdateProgress(double globalProgress)
    {
        foreach (var stage in Stages)
        {
            if (globalProgress >= stage.End)
            {
                stage.Status = StageStatus.Completed;
            }
            else if (globalProgress >= stage.Start)
            {
                stage.Status = StageStatus.InProgress;
                stage.InternalProgress = (globalProgress - stage.Start) / (stage.End - stage.Start);
            }
            else
            {
                stage.Status = StageStatus.Pending;
            }
        }
    }
}

public class StageSegment : INotifyPropertyChanged
{
    public string Name { get; set; }
    public double Start { get; set; }  // 0.0 - 1.0
    public double End { get; set; }
    public StageStatus Status { get; set; }
    public double InternalProgress { get; set; }
    
    public Brush ProgressBrush => Status switch
    {
        StageStatus.Completed => new SolidColorBrush(Colors.Green),
        StageStatus.InProgress => new SolidColorBrush(Colors.Blue),
        _ => new SolidColorBrush(Colors.LightGray)
    };
}

public enum StageStatus
{
    Pending,
    InProgress,
    Completed,
    Failed
}
```

---

### 5.2 实时日志与进度分离

**双区域布局**：
```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>    <!-- 进度区域 -->
        <RowDefinition Height="*"/>       <!-- 日志区域 -->
    </Grid.RowDefinitions>
    
    <!-- 进度区域 -->
    <Border Grid.Row="0" Background="#F5F5F5" Padding="10">
        <StackPanel>
            <local:StageProgressBar x:Name="ProgressBar" Height="40"/>
            <TextBlock x:Name="StatusText" Margin="0,10,0,0"/>
        </StackPanel>
    </Border>
    
    <!-- 日志区域 -->
    <ScrollViewer Grid.Row="1" VerticalScrollBarVisibility="Auto">
        <TextBox x:Name="LogTextBox" 
                 IsReadOnly="True"
                 TextWrapping="Wrap"
                 FontFamily="Consolas"
                 Background="Black"
                 Foreground="LightGray"/>
    </ScrollViewer>
</Grid>
```

---

## 六、Phase 7-5：错误处理与取消增强

### 6.1 进程取消（增强 Phase 1）

```csharp
public static class ProcessHelper
{
    public static async Task<bool> KillProcessTreeAsync(int processId)
    {
        try
        {
            // Windows: 使用 taskkill 终止进程树
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                var killProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = "taskkill",
                    Arguments = $"/T /F /PID {processId}",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                
                await killProcess.WaitForExitAsync();
                return killProcess.ExitCode == 0;
            }
            
            // Unix: 发送 SIGTERM
            Process.GetProcessById(processId)?.Kill(entireProcessTree: true);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to kill process tree: {ex.Message}");
            return false;
        }
    }
}
```

---

### 6.2 错误时的进度状态

```csharp
public void OnBuildFailed(BuildStage failedStage, string errorMessage)
{
    // 1. 停止进度推进
    _progressBar.Foreground = Brushes.Red;
    
    // 2. 标记失败阶段
    var failedSegment = _stageViewModel.Stages
        .FirstOrDefault(s => s.Name == failedStage.ToString());
    if (failedSegment != null)
    {
        failedSegment.Status = StageStatus.Failed;
    }
    
    // 3. 显示错误摘要
    ShowErrorDialog(new ErrorSummary
    {
        ProjectName = _currentProject.Name,
        FailedStage = failedStage,
        ErrorMessage = errorMessage,
        LogFilePath = _currentLogFile
    });
    
    // 4. 询问是否继续队列中的下一个项目
    if (_queueManager.HasMoreProjects())
    {
        var result = MessageBox.Show(
            "当前项目构建失败，是否继续构建队列中的其他项目？",
            "构建失败", 
            MessageBoxButton.YesNo);
        
        if (result == MessageBoxResult.Yes)
        {
            await _queueManager.ProcessNextAsync();
        }
    }
}
```

---

## 七、Phase 7-6：配置文件完整示例

### 7.1 扩展后的 config.json

```json
{
  "GlobalSettings": {
    "DefaultUEPath": "C:\\Program Files\\Epic Games\\UE_5.3",
    "LogRetentionDays": 30,
    "MaxConcurrentBuilds": 1
  },
  
  "ProgressSettings": {
    "StageWeights": {
      "Git": 0.20,
      "UEBuild": 0.80
    },
    "UEBuildSubWeights": {
      "Cook": 0.60,
      "Stage": 0.15,
      "Pak": 0.20,
      "Archive": 0.05
    },
    "RefreshIntervalMs": 100,
    "EnableSmoothAnimation": true
  },
  
  "GitSettings": {
    "EnableProgressParsing": true,
    "TimeoutSeconds": 300,
    "DefaultBranch": "main",
    "DefaultRemote": "origin"
  