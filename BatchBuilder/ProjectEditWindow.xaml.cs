using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BatchBuilder;

/// <summary>
/// 项目编辑窗口
/// </summary>
public partial class ProjectEditWindow : Window
{
    private ProjectConfig _project;
    public bool IsNewProject { get; }

    /// <summary>
    /// 编辑现有项目
    /// </summary>
    public ProjectEditWindow(ProjectConfig project)
    {
        InitializeComponent();
        _project = project;
        IsNewProject = false;
        Title = $"编辑项目 - {project.Name}";

        LoadProjectData();
    }

    /// <summary>
    /// 新增项目
    /// </summary>
    public ProjectEditWindow()
    {
        InitializeComponent();
        _project = new ProjectConfig();
        IsNewProject = true;
        Title = "新增项目";
    }

    /// <summary>
    /// 加载项目数据到界面
    /// </summary>
    private void LoadProjectData()
    {
        NameTextBox.Text = _project.Name;
        RootPathTextBox.Text = _project.RootPath;
        GitPullScriptTextBox.Text = _project.GitPullScript;
        UprojectPathTextBox.Text = _project.UprojectPath;
        OutputPathTextBox.Text = _project.OutputPath;

        // 设置平台
        PlatformComboBox.SelectedIndex = _project.Platform switch
        {
            "Win64" => 0,
            "Android" => 1,
            "Linux" => 2,
            "Mac" => 3,
            "IOS" => 4,
            _ => 0
        };

        // 设置 Cook Flavor
        CookFlavorComboBox.SelectedIndex = _project.CookFlavor switch
        {
            "" => 0,
            "ASTC" => 1,
            "ETC2" => 2,
            "DXT" => 3,
            _ => 0
        };

        // 设置配置类型
        ConfigurationComboBox.SelectedIndex = _project.Configuration switch
        {
            "Development" => 0,
            "Shipping" => 1,
            "DebugGame" => 2,
            _ => 0
        };

        ExtraArgsTextBox.Text = _project.ExtraArgs;
        EnabledCheckBox.IsChecked = _project.Enabled;
    }

    private void BrowseRootPathButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "选择项目根目录"
        };

        if (dialog.ShowDialog() == true)
        {
            RootPathTextBox.Text = dialog.FolderName;
        }
    }

    private void BrowseGitScriptButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择 Git Pull 脚本",
            Filter = "批处理文件|*.bat|所有文件|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            GitPullScriptTextBox.Text = dialog.FileName;
        }
    }

    private void BrowseUprojectButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择 .uproject 文件",
            Filter = "UE项目文件|*.uproject|所有文件|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            UprojectPathTextBox.Text = dialog.FileName;
        }
    }

    private void BrowseOutputPathButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "选择打包输出目录"
        };

        if (dialog.ShowDialog() == true)
        {
            OutputPathTextBox.Text = dialog.FolderName;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // 验证必填字段
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            MessageBox.Show("请输入项目名称！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            NameTextBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(UprojectPathTextBox.Text))
        {
            MessageBox.Show("请选择 .uproject 文件！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            UprojectPathTextBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputPathTextBox.Text))
        {
            MessageBox.Show("请输入打包输出路径！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            OutputPathTextBox.Focus();
            return;
        }

        // 更新项目配置
        _project.Name = NameTextBox.Text.Trim();
        _project.RootPath = RootPathTextBox.Text.Trim();
        _project.GitPullScript = GitPullScriptTextBox.Text.Trim();
        _project.UprojectPath = UprojectPathTextBox.Text.Trim();
        _project.OutputPath = OutputPathTextBox.Text.Trim();

        // 平台
        _project.Platform = ((ComboBoxItem)PlatformComboBox.SelectedItem).Content.ToString() ?? "Win64";

        // Cook Flavor
        var cookFlavor = ((ComboBoxItem)CookFlavorComboBox.SelectedItem).Content.ToString() ?? "(无)";
        _project.CookFlavor = cookFlavor == "(无)" ? "" : cookFlavor;

        // 配置
        _project.Configuration = ((ComboBoxItem)ConfigurationComboBox.SelectedItem).Content.ToString() ?? "Development";

        _project.ExtraArgs = ExtraArgsTextBox.Text.Trim();
        _project.Enabled = EnabledCheckBox.IsChecked == true;

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public ProjectConfig GetProject()
    {
        return _project;
    }
}
