using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace BatchBuilder;

/// <summary>
/// 全局设置窗口
/// </summary>
public partial class SettingsWindow : Window
{
    private AppConfig _config;

    public SettingsWindow(AppConfig config)
    {
        InitializeComponent();
        _config = config;

        // 加载当前配置
        UeEnginePathTextBox.Text = _config.UeEnginePath;
        GitPathTextBox.Text = _config.GitPath;
    }

    /// <summary>
    /// 浏览 UE 引擎路径
    /// </summary>
    private void BrowseUeEngineButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Title = "选择 UE 引擎 RunUAT.bat 文件",
            Filter = "批处理文件|*.bat|所有文件|*.*",
            FileName = "RunUAT.bat"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            UeEnginePathTextBox.Text = openFileDialog.FileName;
        }
    }

    /// <summary>
    /// 保存按钮
    /// </summary>
    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // 验证 UE 引擎路径
        if (string.IsNullOrWhiteSpace(UeEnginePathTextBox.Text))
        {
            MessageBox.Show("请输入 UE 引擎路径！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!File.Exists(UeEnginePathTextBox.Text))
        {
            var result = MessageBox.Show(
                $"UE 引擎路径不存在：\n{UeEnginePathTextBox.Text}\n\n是否仍要保存？",
                "警告",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (result == MessageBoxResult.No)
            {
                return;
            }
        }

        // 验证 Git 路径
        if (string.IsNullOrWhiteSpace(GitPathTextBox.Text))
        {
            MessageBox.Show("请输入 Git 路径！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 更新配置
        _config.UeEnginePath = UeEnginePathTextBox.Text.Trim();
        _config.GitPath = GitPathTextBox.Text.Trim();

        // 保存配置
        try
        {
            ConfigManager.SaveConfig(_config);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存配置失败：\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 取消按钮
    /// </summary>
    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
