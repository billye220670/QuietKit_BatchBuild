# QuietKit_BatchBuild

批量打包 Unreal Engine 项目的桌面应用 - A desktop application for batch building Unreal Engine projects

## 功能特性

- **批量打包**：支持同时配置和打包多个 UE 项目
- **Git 集成**：自动执行 Git Pull 脚本更新代码
- **多平台支持**：支持 Win64、Android、Linux 等目标平台
- **进度可视化**：实时显示 Git 和打包进度，包括 Cook/Stage/Pak/Archive 各阶段
- **灵活配置**：通过 JSON 配置文件管理所有项目设置
- **UE 版本兼容**：支持 UE 4.x / UE 5.x

## 系统要求

- Windows 10/11
- .NET 9.0 Runtime 或更高版本
- Unreal Engine 4.x / 5.x (已安装)
- Git (已安装并配置到系统 PATH)

## 下载与安装

### 直接下载便携版 (推荐)

前往 [Releases](https://github.com/billye220670/QuietKit_BatchBuild/releases) 页面下载最新版本：

- **v1.0.0**: [下载 QuietKit_BatchBuild.zip](https://github.com/billye220670/QuietKit_BatchBuild/releases/download/v1.0.0/QuietKit_BatchBuild.zip)

下载后解压到任意目录，直接运行 `BatchBuilder.exe` 即可。

### 便携版包含

解压后包含以下文件，可直接复制到其他电脑使用：

```
QuietKit_BatchBuild/
├── BatchBuilder.exe          # 主程序
├── BatchBuilder.dll
├── *.dll                     # 所有依赖库
└── ...                       # 其他资源文件
```

1. 下载 `QuietKit_BatchBuild.zip`
2. 解压到任意目录
3. 双击 `BatchBuilder.exe` 运行

### 方式二：从源码构建

```bash
# 克隆仓库
git clone https://github.com/billye220670/QuietKit_BatchBuild.git
cd QuietKit_BatchBuild

# 还原依赖并构建
dotnet restore
dotnet build -c Release

# 运行应用
dotnet run --project BatchBuilder -c Release
```

## 配置说明

首次运行会自动创建配置文件 `config.json`。配置项说明：

```json
{
  "ueEnginePath": "C:\\Program Files\\Epic Games\\UE_5.5\\Engine\\Build\\BatchFiles\\RunUAT.bat",
  "gitPath": "git",
  "projects": [
    {
      "name": "项目名称",
      "rootPath": "项目根目录路径",
      "gitPullScript": "Git Pull 脚本路径",
      "uprojectPath": ".uproject 文件路径",
      "outputPath": "打包输出目录",
      "platform": "Win64",
      "cookFlavor": "ASTC (Android)",
      "configuration": "Development",
      "enabled": true,
      "extraArgs": ""
    }
  ]
}
```

### 配置项说明

| 字段 | 说明 |
|------|------|
| `ueEnginePath` | UE 引擎的 RunUAT.bat 路径 |
| `gitPath` | Git 可执行文件路径 (默认 "git") |
| `name` | 项目显示名称 |
| `rootPath` | 项目根目录 |
| `gitPullScript` | Git Pull 脚本 (.bat) 路径 |
| `uprojectPath` | .uproject 文件完整路径 |
| `outputPath` | 打包输出目录 |
| `platform` | 目标平台 (Win64/Android/Linux) |
| `cookFlavor` | Android 平台的 Cook 格式 (ASTC/ETC2) |
| `configuration` | 构建配置 (Development/Shipping) |
| `enabled` | 是否启用该项目 |
| `extraArgs` | 额外的 UAT 参数 |

## 使用方法

1. 启动应用后，自动加载配置文件
2. 勾选需要打包的项目
3. 点击「开始执行」按钮
4. 应用会依次执行：
   - Git Pull 更新代码
   - UE 打包 (Cook → Stage → Pak → Archive)
5. 进度条实时显示整体进度和各阶段进度

## 目录结构

```
QuietKit_BatchBuild/
├── BatchBuilder/          # 主应用项目
│   ├── App.xaml          # 应用入口
│   ├── MainWindow.xaml   # 主窗口
│   ├── ConfigManager.cs  # 配置管理
│   ├── ProjectConfig.cs  # 配置模型
│   ├── GitProgressParser.cs
│   ├── LogColorScheme.cs
│   ├── QueueProgressManager.cs
│   ├── StageProgressBar.xaml
│   └── UEBuildProgress.cs
├── BatchBuilder.sln      # 解决方案文件
├── config_example.json   # 配置示例
└── README.md             # 说明文档
```

## 打包平台支持

| 平台 | 支持状态 | 说明 |
|------|----------|------|
| Win64 | ✓ | 默认平台 |
| Android | ✓ | 支持 ASTC/ETC2 |
| Linux | ✓ | 需要 Linux 交叉编译工具链 |
| Mac | 待测试 | 需要 macOS 编译工具链 |
| iOS | 不支持 | 需要 macOS 环境 |

## 常见问题

### Q: 提示 UE 编辑器正在运行？
A: 请关闭所有 Unreal Editor 窗口后重试，Live Coding 可能会导致打包失败。

### Q: Git Pull 超时？
A: 默认超时 30 分钟，可在代码中调整 `GitPullTimeoutMinutes` 值。

### Q: 打包速度慢？
A: 首次打包较慢，后续打包会快很多。建议使用 SSD 存储项目。

### Q: 如何添加多个项目？
A: 在 `config.json` 的 `projects` 数组中添加多个项目配置即可。

## 技术栈

- .NET 9.0 WPF
- C# 12
- Newtonsoft.Json 13.0.4

## 更新日志

### v1.0.0 (2026-01-31)

- 首次发布
- 批量打包 Unreal Engine 项目
- 支持 Git Pull 自动更新
- 实时进度显示 (Git/Cook/Stage/Pak/Archive)
- 多平台支持 (Win64/Android)

## License

MIT License

## 作者

[billye220670](https://github.com/billye220670)
