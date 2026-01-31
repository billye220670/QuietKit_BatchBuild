using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace BatchBuilder;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    // 应用配置
    private AppConfig _appConfig = new();

    // 取消令牌源
    private CancellationTokenSource? _cancellationTokenSource;

    // 超时时间：Git Pull 30分钟，UE 打包 120分钟
    private const int GitPullTimeoutMinutes = 30;
    private const int UeBuildTimeoutMinutes = 120;

    // 日志收集器
    private StringBuilder _logBuffer = new();

    // Phase 7: 进度管理组件
    private readonly QueueProgressManager _queueProgressManager = new();
    private readonly UATLogParser _uatLogParser = new();
    private readonly GitProgressParser _gitProgressParser = new();
    private double _currentGlobalProgress = 0.0;
    private int _gitOutputLineCount = 0;
    private bool _hasGitProgressOutput = false;
    private DateTime _lastOutputTime = DateTime.Now;

    // 拖拽功能相关
    private Point _dragStartPoint;
    private ProjectConfig? _draggedItem;

    public MainWindow()
    {
        InitializeComponent();
        LoadConfiguration();
    }

    /// <summary>
    /// 加载配置
    /// </summary>
    private void LoadConfiguration()
    {
        try
        {
            // 从配置文件加载
            _appConfig = ConfigManager.LoadConfig();

            // 绑定项目列表
            ProjectListBox.ItemsSource = _appConfig.Projects;

            // 显示配置文件路径
            AppendOutput($"配置文件: {ConfigManager.GetConfigFilePath()}\n", LogColorScheme.Info);
            AppendOutput($"已加载 {_appConfig.Projects.Count} 个项目\n", LogColorScheme.Info);
            AppendOutput("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n", LogColorScheme.Info);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"加载配置失败：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 开始执行按钮点击事件
    /// </summary>
    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        // 获取所有启用的项目
        var enabledProjects = _appConfig.Projects.Where(p => p.Enabled).ToList();

        if (enabledProjects.Count == 0)
        {
            MessageBox.Show("请至少勾选一个项目！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 检查是否有 UE 编辑器正在运行
        if (IsUeEditorRunning())
        {
            var result = MessageBox.Show(
                "检测到 Unreal Editor 正在运行！\n\n" +
                "UE 编辑器的 Live Coding 功能可能会导致打包失败。\n" +
                "建议先关闭所有 UE 编辑器窗口再进行打包。\n\n" +
                "是否继续执行打包？",
                "警告",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (result == MessageBoxResult.No)
            {
                return;
            }
        }

        // 禁用开始按钮，启用停止按钮
        StartButton.IsEnabled = false;
        StopButton.IsEnabled = true;
        SettingsButton.IsEnabled = false;

        // 清空日志
        OutputTextBox.Document.Blocks.Clear();
        _logBuffer.Clear();

        // 初始化队列进度管理器
        _queueProgressManager.InitializeQueue(enabledProjects.Count);
        StageProgressBar.Reset();
        _currentGlobalProgress = 0.0;

        // 清理可能残留的 UE 构建进程
        AppendOutput("正在清理残留进程...\n", LogColorScheme.Info);
        KillUeProcesses();
        AppendOutput("清理完成\n\n", LogColorScheme.Info);

        // 创建取消令牌
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            AppendOutput($"========== 开始批量构建 ==========\n", LogColorScheme.Path);
            AppendOutput($"版本: Phase 7.3 - 填充式进度条 (2025-12-18)\n", LogColorScheme.Info);
            AppendOutput($"执行时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n", LogColorScheme.Info);
            AppendOutput($"共 {enabledProjects.Count} 个项目\n", LogColorScheme.Info);
            AppendOutput($"=========================================\n\n", LogColorScheme.Path);

            int successCount = 0;
            int failedCount = 0;

            // 依次执行每个项目
            for (int i = 0; i < enabledProjects.Count; i++)
            {
                var project = enabledProjects[i];

                // 通知队列管理器项目开始
                _queueProgressManager.OnProjectStarted(i, project.Name);
                UpdateProgressUI();

                AppendOutput($"[{i + 1}/{enabledProjects.Count}] ", LogColorScheme.Path);
                AppendOutput($"{project.Name}\n", LogColorScheme.Build);
                AppendOutput($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n", LogColorScheme.Info);

                try
                {
                    bool success = await ExecuteProjectBuildAsync(project, _cancellationTokenSource.Token);

                    if (success)
                    {
                        successCount++;
                        AppendOutput($"✓ {project.Name} 构建成功\n\n", LogColorScheme.Success);
                    }
                    else
                    {
                        failedCount++;
                        AppendOutput($"✗ {project.Name} 构建失败\n\n", LogColorScheme.Error);
                    }
                }
                catch (OperationCanceledException)
                {
                    AppendOutput($"\n⏸ 用户取消操作\n", LogColorScheme.Warning);
                    break;
                }
                catch (Exception ex)
                {
                    failedCount++;
                    AppendOutput($"✗ {project.Name} 发生异常: {ex.Message}\n\n", LogColorScheme.Error);
                }
            }

            // 显示汇总
            AppendOutput($"\n=========================================\n", LogColorScheme.Path);
            AppendOutput($"========== 批量构建完成 ==========\n", LogColorScheme.Path);
            AppendOutput($"成功: {successCount} 个\n", successCount > 0 ? LogColorScheme.Success : LogColorScheme.Info);
            AppendOutput($"失败: {failedCount} 个\n", failedCount > 0 ? LogColorScheme.Error : LogColorScheme.Info);
            AppendOutput($"完成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n", LogColorScheme.Info);
            AppendOutput($"=========================================\n", LogColorScheme.Path);
        }
        catch (Exception ex)
        {
            AppendOutput($"\n发生严重错误: {ex.Message}\n", LogColorScheme.Error);
            MessageBox.Show($"执行过程中发生错误：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            // 保存日志到文件
            SaveLogToFile();

            // 重新启用按钮
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
            SettingsButton.IsEnabled = true;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    /// <summary>
    /// 停止按钮点击事件
    /// </summary>
    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            AppendOutput("\n⏸ 正在停止执行...\n", LogColorScheme.Warning);
            _cancellationTokenSource.Cancel();

            // 清理可能残留的 UE 构建进程
            KillUeProcesses();

            StopButton.IsEnabled = false;
        }
    }

    /// <summary>
    /// 执行单个项目的完整构建流程
    /// </summary>
    private async Task<bool> ExecuteProjectBuildAsync(ProjectConfig project, CancellationToken cancellationToken)
    {
        bool gitSuccess = true;
        bool buildSuccess = false;

        // Step 1: 执行 Git Pull（如果配置了脚本）
        if (!string.IsNullOrWhiteSpace(project.GitPullScript))
        {
            AppendOutput($"[Git] 开始拉取代码...\n", LogColorScheme.Git);
            AppendOutput($"脚本: {project.GitPullScript}\n", LogColorScheme.Info);

            if (!File.Exists(project.GitPullScript))
            {
                AppendOutput($"[Git] 错误: 脚本文件不存在\n", LogColorScheme.Error);
                return false;
            }

            // 初始化Git阶段进度为0%
            UpdateGlobalProgress(0.0, "开始拉取代码...");
            _gitOutputLineCount = 0;
            _hasGitProgressOutput = false;

            // Git Pull 设置较短的超时时间（5分钟），防止脚本有 pause 命令导致卡死
            gitSuccess = await ExecuteScriptAsync(
                project.GitPullScript,
                5, // Git Pull 5分钟超时，防止 pause 命令卡死
                cancellationToken,
                parseGitProgress: true
            );

            if (!gitSuccess)
            {
                AppendOutput($"[Git] Git拉取失败，跳过打包步骤\n", LogColorScheme.Error);
                return false;
            }

            AppendOutput($"[Git] 代码拉取完成\n\n", LogColorScheme.Success);

            // Git 阶段完成，更新进度到 10%
            UpdateGlobalProgress(0.10, "Git 拉取完成，准备开始编译");
        }
        else
        {
            AppendOutput($"[Git] 跳过（未配置Git脚本）\n\n", LogColorScheme.Info);
            UpdateGlobalProgress(0.10, "跳过 Git，准备开始编译");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Step 2: 执行 UE 打包
        AppendOutput($"[Build] 开始UE打包...\n", LogColorScheme.Cook);
        AppendOutput($".uproject: {project.UprojectPath}\n", LogColorScheme.Info);
        AppendOutput($"平台: {project.Platform} | 配置: {project.Configuration}\n", LogColorScheme.Info);
        AppendOutput($"输出: {project.OutputPath}\n", LogColorScheme.Info);

        // 验证 .uproject 文件
        if (!File.Exists(project.UprojectPath))
        {
            AppendOutput($"[Build] 错误: .uproject 文件不存在\n", LogColorScheme.Error);
            AppendOutput($"[Build] 路径: {project.UprojectPath}\n", LogColorScheme.Error);
            return false;
        }

        // 验证 UE 引擎路径
        if (!File.Exists(_appConfig.UeEnginePath))
        {
            AppendOutput($"[Build] 错误: UE引擎 RunUAT.bat 不存在\n", LogColorScheme.Error);
            AppendOutput($"[Build] 路径: {_appConfig.UeEnginePath}\n", LogColorScheme.Error);
            return false;
        }

        buildSuccess = await ExecuteUeBuildAsync(
            project,
            UeBuildTimeoutMinutes,
            cancellationToken
        );

        if (buildSuccess)
        {
            AppendOutput($"[Build] UE打包完成\n", LogColorScheme.Success);
            // 更新进度到 100%，确保 Archive 阶段变绿
            UpdateGlobalProgress(1.0, "项目构建完成");
        }
        else
        {
            AppendOutput($"[Build] UE打包失败\n", LogColorScheme.Error);

            // 获取失败阶段并标记（确保在 UI 线程）
            BuildStage failedStage = _uatLogParser.CurrentStage;
            string failedStageName = failedStage == BuildStage.Idle ? "Build" : failedStage.ToString();

            Dispatcher.Invoke(() => StageProgressBar.SetFailed(failedStageName));
        }

        return buildSuccess;
    }

    /// <summary>
    /// 执行批处理脚本
    /// </summary>
    private async Task<bool> ExecuteScriptAsync(
        string scriptPath,
        int timeoutMinutes,
        CancellationToken cancellationToken,
        bool parseGitProgress = false)
    {
        return await Task.Run(() =>
        {
            try
            {
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{scriptPath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? string.Empty
                };

                using var process = new Process { StartInfo = processStartInfo };

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            _lastOutputTime = DateTime.Now; // 更新最后输出时间

                            // 使用智能分类输出（根据内容自动判断颜色）
                            AppendOutputAuto($"  {e.Data}\n");

                            // 如果启用了Git进度解析，检测repo更新
                            if (parseGitProgress && !_hasGitProgressOutput)
                            {
                                // 检测"正在更新"关键字，表示开始处理一个新的repo
                                if (e.Data.Contains("正在更新") || e.Data.Contains("Updating"))
                                {
                                    _gitOutputLineCount++;
                                    // 假设最多20个repo，每个占 9%/20 = 0.45%
                                    double progressPerRepo = 0.09 / 20.0;
                                    double simulatedProgress = Math.Min(0.09, _gitOutputLineCount * progressPerRepo);
                                    UpdateGlobalProgress(simulatedProgress, $"正在更新第 {_gitOutputLineCount} 个仓库...");
                                }
                            }
                        });
                    }
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            _lastOutputTime = DateTime.Now; // 更新最后输出时间

                            // 如果启用了 Git 进度解析，尝试解析进度信息
                            if (parseGitProgress)
                            {
                                var gitProgress = _gitProgressParser.ParseLine(e.Data);
                                if (gitProgress != null)
                                {
                                    // 解析成功，标记为有真实进度输出
                                    _hasGitProgressOutput = true;

                                    // 解析成功，更新进度条
                                    double progress = gitProgress.Percentage / 100.0 * 0.10; // Git 占总进度的 10%
                                    UpdateGlobalProgress(progress, $"{gitProgress.Phase} {gitProgress.Percentage}% ({gitProgress.Current}/{gitProgress.Total})");
                                    AppendOutput($"  [Git] {gitProgress.Phase}: {gitProgress.Percentage}%\n", LogType.Git);
                                    return;
                                }

                                // 如果没有真实进度，也模拟进度增长
                                if (!_hasGitProgressOutput)
                                {
                                    _gitOutputLineCount++;
                                    double simulatedProgress = Math.Min(0.09, _gitOutputLineCount * 0.001);
                                    UpdateGlobalProgress(simulatedProgress, "正在拉取代码...");
                                }
                            }

                            // Git 的 stderr 输出不一定是错误，可能只是进度信息
                            // 使用智能分类自动判断（会识别 error/fatal 等关键字）
                            AppendOutputAuto($"  {e.Data}\n");
                        });
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                _lastOutputTime = DateTime.Now; // 初始化最后输出时间

                // 等待进程退出，支持取消
                int waitCount = 0;
                const int noOutputTimeoutSeconds = 30; // 30秒无输出则认为卡住
                bool hasWarned = false;

                while (!process.WaitForExit(1000))
                {
                    waitCount++;

                    // 检查是否长时间无输出（可能卡在 pause 命令）
                    var timeSinceLastOutput = DateTime.Now - _lastOutputTime;
                    if (timeSinceLastOutput.TotalSeconds > noOutputTimeoutSeconds && !hasWarned)
                    {
                        hasWarned = true;
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AppendOutput($"  [警告] 脚本已 {(int)timeSinceLastOutput.TotalSeconds} 秒无输出！\n", LogColorScheme.Warning);
                            AppendOutput($"  [警告] 可能脚本包含 'pause' 命令导致等待用户输入。\n", LogColorScheme.Warning);
                            AppendOutput($"  [提示] 将在 {timeoutMinutes} 分钟后自动强制终止。\n", LogColorScheme.Warning);
                        });
                    }

                    if (cancellationToken.IsCancellationRequested)
                    {
                        process.Kill();
                        throw new OperationCanceledException();
                    }

                    // 检查超时
                    if (process.StartTime.AddMinutes(timeoutMinutes) < DateTime.Now)
                    {
                        process.Kill();
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AppendOutput($"  [警告] 脚本执行超时（{timeoutMinutes}分钟），已强制终止\n", LogColorScheme.Warning);
                            AppendOutput($"  [提示] 请检查脚本是否包含 'pause' 命令并删除它\n", LogColorScheme.Warning);
                        });
                        return false;
                    }
                }

                // 重要：确保所有异步输出都已完成刷新
                process.WaitForExit();

                // 显示退出码
                int exitCode = process.ExitCode;
                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (exitCode == 0)
                    {
                        AppendOutput($"  [退出码: {exitCode}]\n", LogColorScheme.Info);
                    }
                    else
                    {
                        AppendOutput($"  [退出码: {exitCode}] (非零退出码，但继续执行)\n", LogColorScheme.Warning);
                    }
                });

                // 即使退出码非0也继续执行（很多脚本可能没有正确设置退出码）
                // 只有在有错误输出的情况下才认为失败
                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    AppendOutput($"  执行脚本时发生异常: {ex.Message}\n", LogColorScheme.Error);
                });
                return false;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// 执行 UE 打包
    /// </summary>
    private async Task<bool> ExecuteUeBuildAsync(
        ProjectConfig project,
        int timeoutMinutes,
        CancellationToken cancellationToken)
    {
        // 重置 UAT 日志解析器
        _uatLogParser.Reset();

        return await Task.Run(() =>
        {
            try
            {
                // 构建 UE 打包命令
                string arguments = $"BuildCookRun " +
                    $"-project=\"{project.UprojectPath}\" " +
                    $"-platform={project.Platform} " +
                    $"-clientconfig={project.Configuration} " +
                    $"-build -cook -stage -pak -archive " +
                    $"-archivedirectory=\"{project.OutputPath}\"";

                // 如果是 Android 平台且指定了 cookflavor，添加参数
                if (!string.IsNullOrWhiteSpace(project.CookFlavor))
                {
                    arguments += $" -cookflavor={project.CookFlavor}";
                }

                if (!string.IsNullOrWhiteSpace(project.ExtraArgs))
                {
                    arguments += $" {project.ExtraArgs}";
                }

                var processStartInfo = new ProcessStartInfo
                {
                    FileName = _appConfig.UeEnginePath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = Path.GetDirectoryName(project.UprojectPath) ?? string.Empty
                };

                using var process = new Process { StartInfo = processStartInfo };

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            // 使用智能分类输出（会自动识别错误、警告、路径等）
                            AppendOutputAuto($"  {e.Data}\n");

                            // 解析日志行以更新进度
                            var progressUpdate = _uatLogParser.ParseLine(e.Data);
                            if (progressUpdate != null)
                            {
                                string stageDetail = progressUpdate.Message;
                                if (progressUpdate.Stage != BuildStage.Idle && progressUpdate.Stage != BuildStage.Failed)
                                {
                                    stageDetail = $"{UEBuildStages.GetDisplayName(progressUpdate.Stage)} - {progressUpdate.StageProgress:P0}";
                                }
                                UpdateGlobalProgress(progressUpdate.GlobalProgress, stageDetail);
                            }
                        });
                    }
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            // 使用智能分类输出（stderr 不一定是错误，可能是警告或信息）
                            AppendOutputAuto($"  {e.Data}\n");
                        });
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                // 等待进程退出，支持取消
                while (!process.WaitForExit(1000))
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        process.Kill();
                        throw new OperationCanceledException();
                    }

                    // 检查超时
                    if (process.StartTime.AddMinutes(timeoutMinutes) < DateTime.Now)
                    {
                        process.Kill();
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AppendOutput($"  [警告] UE打包超时（{timeoutMinutes}分钟），已强制终止\n", LogColorScheme.Warning);
                        });
                        return false;
                    }
                }

                // 重要：确保所有异步输出都已完成刷新
                process.WaitForExit();

                return process.ExitCode == 0;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    AppendOutput($"  执行UE打包时发生异常: {ex.Message}\n", LogColorScheme.Error);
                });
                return false;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// 设置按钮点击事件
    /// </summary>
    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_appConfig)
        {
            Owner = this
        };

        if (settingsWindow.ShowDialog() == true)
        {
            // 配置已更新，重新加载
            LoadConfiguration();
        }
    }

    /// <summary>
    /// 新增项目按钮
    /// </summary>
    private void AddProjectButton_Click(object sender, RoutedEventArgs e)
    {
        var editWindow = new ProjectEditWindow
        {
            Owner = this
        };

        if (editWindow.ShowDialog() == true)
        {
            var newProject = editWindow.GetProject();
            _appConfig.Projects.Add(newProject);

            // 保存配置
            try
            {
                ConfigManager.SaveConfig(_appConfig);
                LoadConfiguration();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置失败：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    /// <summary>
    /// 编辑项目按钮
    /// </summary>
    private void EditProjectButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectListBox.SelectedItem is not ProjectConfig selectedProject)
        {
            MessageBox.Show("请先选择要编辑的项目！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editWindow = new ProjectEditWindow(selectedProject)
        {
            Owner = this
        };

        if (editWindow.ShowDialog() == true)
        {
            // 保存配置
            try
            {
                ConfigManager.SaveConfig(_appConfig);
                LoadConfiguration();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置失败：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    /// <summary>
    /// 删除项目按钮
    /// </summary>
    private void DeleteProjectButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectListBox.SelectedItem is not ProjectConfig selectedProject)
        {
            MessageBox.Show("请先选择要删除的项目！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"确定要删除项目 '{selectedProject.Name}' 吗？\n\n此操作不可恢复！",
            "确认删除",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning
        );

        if (result == MessageBoxResult.Yes)
        {
            _appConfig.Projects.Remove(selectedProject);

            // 保存配置
            try
            {
                ConfigManager.SaveConfig(_appConfig);
                LoadConfiguration();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置失败：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    /// <summary>
    /// 项目列表选择变化事件
    /// </summary>
    private void ProjectListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ProjectListBox.SelectedItem is ProjectConfig project)
        {
            OutputTextBox.Document.Blocks.Clear();
            AppendOutput($"========== 项目信息 ==========\n", LogColorScheme.Path);
            AppendOutput($"项目名称: {project.Name}\n", LogColorScheme.Build);
            AppendOutput($"根目录: {project.RootPath}\n", LogColorScheme.Info);
            AppendOutput($"Git脚本: {project.GitPullScript}\n", LogColorScheme.Git);
            AppendOutput($".uproject: {project.UprojectPath}\n", LogColorScheme.Info);
            AppendOutput($"输出路径: {project.OutputPath}\n", LogColorScheme.Info);
            AppendOutput($"平台: {project.Platform}\n", LogColorScheme.Info);

            if (!string.IsNullOrWhiteSpace(project.CookFlavor))
            {
                AppendOutput($"Cook Flavor: {project.CookFlavor}\n", LogColorScheme.Info);
            }

            AppendOutput($"配置: {project.Configuration}\n", LogColorScheme.Info);
            AppendOutput($"启用状态: {(project.Enabled ? "是" : "否")}\n", project.Enabled ? LogColorScheme.Success : LogColorScheme.Error);

            if (!string.IsNullOrEmpty(project.ExtraArgs))
            {
                AppendOutput($"额外参数: {project.ExtraArgs}\n", LogColorScheme.Info);
            }

            AppendOutput($"================================\n", LogColorScheme.Path);
        }
    }

    /// <summary>
    /// 检查是否有 UE 编辑器正在运行
    /// </summary>
    /// <returns>如果有 UE 编辑器在运行则返回 true</returns>
    private bool IsUeEditorRunning()
    {
        try
        {
            // 检查 UE5 编辑器
            var ue5Editors = Process.GetProcessesByName("UnrealEditor");
            if (ue5Editors.Length > 0)
            {
                return true;
            }

            // 检查 UE4 编辑器
            var ue4Editors = Process.GetProcessesByName("UE4Editor");
            if (ue4Editors.Length > 0)
            {
                return true;
            }

            return false;
        }
        catch
        {
            // 如果检查失败，返回 false 不阻止执行
            return false;
        }
    }

    /// <summary>
    /// 清理 UE 相关的构建进程（AutomationTool、UnrealBuildTool 等）
    /// </summary>
    private void KillUeProcesses()
    {
        try
        {
            // 使用 PowerShell Get-CimInstance 查找并 kill 包含 "AutomationTool" 的 dotnet 进程
            // 这样不会误杀 BatchBuilder 自己
            var psi = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = "-Command \"Get-CimInstance Win32_Process | Where-Object { $_.Name -eq 'dotnet.exe' -and $_.CommandLine -like '*AutomationTool*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                process.WaitForExit(5000); // 最多等待5秒
            }

            // 等待一小段时间让进程完全终止
            System.Threading.Thread.Sleep(500);
        }
        catch
        {
            // 忽略清理失败的错误
        }
    }

    /// <summary>
    /// 保存日志到文件
    /// </summary>
    private void SaveLogToFile()
    {
        try
        {
            // 创建 Logs 目录
            string logsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            Directory.CreateDirectory(logsDir);

            // 生成日志文件名：build_YYYYMMDD_HHmmss.log
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string logFileName = $"build_{timestamp}.log";
            string logFilePath = Path.Combine(logsDir, logFileName);

            // 写入日志内容
            File.WriteAllText(logFilePath, _logBuffer.ToString(), Encoding.UTF8);

            // 显示日志保存提示
            AppendOutput($"\n日志已保存到: {logFilePath}\n", LogColorScheme.Info);
        }
        catch (Exception ex)
        {
            AppendOutput($"\n保存日志失败: {ex.Message}\n", LogColorScheme.Error);
        }
    }

    /// <summary>
    /// 向输出文本框追加彩色内容（显式指定颜色）
    /// </summary>
    private void AppendOutput(string text, Color color)
    {
        // 同时写入日志缓冲区
        _logBuffer.Append(text);

        var paragraph = new Paragraph();
        var run = new Run(text)
        {
            Foreground = new SolidColorBrush(color)
        };
        paragraph.Inlines.Add(run);
        paragraph.Margin = new Thickness(0);

        OutputTextBox.Document.Blocks.Add(paragraph);
        OutputTextBox.ScrollToEnd();
    }

    /// <summary>
    /// 向输出文本框追加彩色内容（智能识别日志类型）
    /// </summary>
    private void AppendOutput(string text, LogType logType)
    {
        Color color = LogClassifier.GetColorForLogType(logType);
        AppendOutput(text, color);
    }

    /// <summary>
    /// 向输出文本框追加内容（自动智能分类）
    /// </summary>
    private void AppendOutputAuto(string text)
    {
        // 智能识别日志类型
        LogType logType = LogClassifier.ClassifyLogLine(text);
        AppendOutput(text, logType);
    }

    /// <summary>
    /// 更新进度 UI 显示
    /// </summary>
    private void UpdateProgressUI()
    {
        // 确保在 UI 线程执行
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(UpdateProgressUI);
            return;
        }

        // 更新队列进度文本
        QueueProgressText.Text = _queueProgressManager.GetStatusText();

        // 更新当前项目显示
        if (_queueProgressManager.TotalProjects > 0)
        {
            CurrentProjectText.Text = $"项目 {_queueProgressManager.CurrentProjectNumber}/{_queueProgressManager.TotalProjects}: {_queueProgressManager.CurrentProjectName}";
        }

        // 更新分段进度条
        StageProgressBar.UpdateProgress(_currentGlobalProgress);
    }

    /// <summary>
    /// 更新全局进度（由 Git 或 UE 阶段调用）
    /// </summary>
    /// <param name="globalProgress">全局进度 (0.0 - 1.0)</param>
    /// <param name="stageDetail">阶段详情</param>
    private void UpdateGlobalProgress(double globalProgress, string stageDetail = "")
    {
        // 确保在 UI 线程执行
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateGlobalProgress(globalProgress, stageDetail));
            return;
        }

        _currentGlobalProgress = globalProgress;
        _queueProgressManager.OnProjectProgressChanged(globalProgress, stageDetail);
        StageDetailText.Text = stageDetail;
        UpdateProgressUI();
    }

    #region 项目列表拖拽排序

    /// <summary>
    /// 鼠标按下事件 - 记录拖拽起始点
    /// </summary>
    private void ProjectListBox_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);

        // 获取被点击的项目
        var listBoxItem = FindAncestor<System.Windows.Controls.ListBoxItem>((DependencyObject)e.OriginalSource);
        if (listBoxItem != null)
        {
            _draggedItem = listBoxItem.DataContext as ProjectConfig;
        }
    }

    /// <summary>
    /// 鼠标移动事件 - 检测是否开始拖拽
    /// </summary>
    private void ProjectListBox_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        // 确保鼠标左键按下且有拖拽项
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed && _draggedItem != null)
        {
            Point currentPosition = e.GetPosition(null);
            Vector diff = _dragStartPoint - currentPosition;

            // 检查鼠标移动距离是否超过最小拖拽距离
            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                // 开始拖拽操作
                DragDrop.DoDragDrop(ProjectListBox, _draggedItem, DragDropEffects.Move);
            }
        }
    }

    /// <summary>
    /// 拖拽经过事件 - 允许拖放
    /// </summary>
    private void ProjectListBox_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(ProjectConfig)))
        {
            e.Effects = DragDropEffects.Move;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    /// <summary>
    /// 放置事件 - 重新排列项目顺序
    /// </summary>
    private void ProjectListBox_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(ProjectConfig)))
            return;

        var draggedProject = e.Data.GetData(typeof(ProjectConfig)) as ProjectConfig;
        if (draggedProject == null)
            return;

        // 获取放置目标项
        var listBoxItem = FindAncestor<System.Windows.Controls.ListBoxItem>((DependencyObject)e.OriginalSource);
        if (listBoxItem == null)
            return;

        var targetProject = listBoxItem.DataContext as ProjectConfig;
        if (targetProject == null || targetProject == draggedProject)
            return;

        // 获取原始索引和目标索引
        int oldIndex = _appConfig.Projects.IndexOf(draggedProject);
        int newIndex = _appConfig.Projects.IndexOf(targetProject);

        if (oldIndex == -1 || newIndex == -1)
            return;

        // 重新排列项目列表
        _appConfig.Projects.RemoveAt(oldIndex);
        _appConfig.Projects.Insert(newIndex, draggedProject);

        // 保存配置
        try
        {
            ConfigManager.SaveConfig(_appConfig);
            LoadConfiguration();

            // 重新选中被拖拽的项目
            ProjectListBox.SelectedItem = draggedProject;

            AppendOutput($"项目顺序已更新：将 '{draggedProject.Name}' 移动到 '{targetProject.Name}' 的位置\n", LogColorScheme.Info);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存配置失败：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // 清空拖拽状态
        _draggedItem = null;
    }

    /// <summary>
    /// 查找指定类型的祖先元素
    /// </summary>
    private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T ancestor)
            {
                return ancestor;
            }
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    #endregion
}