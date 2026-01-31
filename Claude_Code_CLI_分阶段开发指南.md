
# UE自动打包工具 - Claude Code CLI 开发指南

## 项目概述
开发一个WPF桌面工具，实现多个UE项目的自动化Git拉取和打包功能。

---

## Phase 1: 基础进程调用（第1天）

### 角色定义
你是一个 **.NET WPF 开发专家**，擅长使用 `System.Diagnostics.Process` 调用外部进程。

### Prompt
```
创建一个 WPF .NET 6 项目，实现以下功能：

1. 主窗口包含：
   - 一个按钮 "执行命令"
   - 一个多行文本框（TextBox，只读，支持滚动）

2. 点击按钮后执行 git --version 命令

3. 实时捕获命令输出并显示在文本框中

4. 使用 UTF-8 编码避免中文乱码

5. 显示命令执行成功/失败状态

请提供完整的：
- .csproj 文件
- MainWindow.xaml
- MainWindow.xaml.cs

不要使用任何第三方UI库，使用原生WPF控件。
```

### Requirements
- [x] 能运行 git 命令
- [x] 能实时显示输出
- [x] 不阻塞UI线程
- [x] 中文正常显示

### 注意事项
⚠️ **常见错误处理：**
- 如果报错 `UseShellExecute`，确保设为 `false`
- 如果UI卡死，确保使用 `async/await`
- 如果中文乱码，设置 `StandardOutputEncoding = Encoding.UTF8`

### Expected Result
```
窗口显示：
[按钮: 执行命令]
━━━━━━━━━━━━━━━━━━━━━
git version 2.43.0.windows.1
命令执行成功
```

### 测试步骤
```bash
# 1. 创建项目文件夹
mkdir UEAutoBuildTool
cd UEAutoBuildTool

# 2. 复制 Claude 生成的文件

# 3. 运行
dotnet run

# 4. 点击按钮，验证能看到 git 版本信息
```

✅ **通过标准：** 点击按钮后1秒内显示 git 版本号

---

## Phase 2: 执行批处理脚本（第1天）

### 角色定义
你是一个 **Windows 自动化专家**，熟悉批处理脚本调用和路径处理。

### Prompt
```
修改刚才的项目，改为执行批处理脚本：

1. 添加一个文本框用于输入脚本路径（带"浏览"按钮）

2. 点击"执行命令"按钮时：
   - 执行用户指定的 .bat 文件
   - 正确设置工作目录为脚本所在目录
   - 实时显示输出（包括子脚本的输出）

3. 添加错误处理：
   - 文件不存在时提示
   - 脚本执行失败时显示错误

4. 添加超时机制（30分钟超时）

请提供修改后的完整 MainWindow.xaml 和 MainWindow.xaml.cs
```

### Requirements
- [x] 支持选择 .bat 文件
- [x] 工作目录正确
- [x] 能看到 `call` 子脚本的输出
- [x] 超时自动终止

### 注意事项
⚠️ **关键点：**
```csharp
// 工作目录必须正确设置
WorkingDirectory = Path.GetDirectoryName(scriptPath)

// 超时处理
if (!process.WaitForExit(timeoutMs))
{
    process.Kill();
    // 显示超时提示
}
```

### Expected Result
选择你们现有的 `git_pull.bat`，执行后能看到：
```
正在更新EditorPlugins...
Already up to date.
正在更新CommonPlugins...
Already up to date.
...
代码更新已完成！
```

### 测试步骤
```bash
# 1. 编译运行
dotnet run

# 2. 点击"浏览"，选择你的 git_pull.bat
# 路径示例: D:\Projects\DigitalHouse\git_pull.bat

# 3. 点击"执行命令"

# 4. 验证能看到所有子模块的更新信息
```

✅ **通过标准：** 能看到完整的 git pull 输出，包括所有子模块

---

## Phase 3: JSON配置管理（第2天）

### 角色定义
你是一个 **配置管理专家**，精通 JSON 序列化和 WPF 数据绑定。

### Prompt
```
添加配置文件功能：

1. 创建配置类：
   - GlobalConfig: 全局设置（UE引擎路径、Git路径）
   - ProjectConfig: 项目配置（名称、根目录、git脚本路径）

2. 配置文件 config.json：
   - 首次运行时自动创建示例配置
   - 使用 Newtonsoft.Json 读写

3. 界面调整：
   - 左侧：项目列表（ListBox，显示项目名+CheckBox）
   - 右侧：保持原有的日志输出区域
   - 顶部：添加"设置"按钮（暂时只弹出MessageBox）

4. 点击某个项目时，在日志区显示项目详情

请提供：
- ProjectConfig.cs（配置类定义）
- ConfigManager.cs（配置读写）
- 修改后的 MainWindow.xaml 和 MainWindow.xaml.cs

需要安装 NuGet 包：Newtonsoft.Json
```

### Requirements
- [x] 首次运行创建 config.json
- [x] 能读取多个项目配置
- [x] 界面显示项目列表
- [x] CheckBox 可勾选

### 注意事项
⚠️ **配置文件位置：**
```csharp
var configPath = Path.Combine(
    AppDomain.CurrentDomain.BaseDirectory, 
    "config.json"
);
```

⚠️ **JSON示例结构：**
```json
{
  "ueEnginePath": "C:\\Program Files\\Epic Games\\UE_5.3",
  "gitPath": "C:\\Program Files\\Git\\bin\\git.exe",
  "projects": [
    {
      "name": "示例项目",
      "rootPath": "D:\\Projects\\Sample",
      "gitPullScript": "D:\\Projects\\Sample\\git_pull.bat",
      "uprojectPath": "",
      "enabled": true
    }
  ]
}
```

### Expected Result
启动后看到：
```
┌──────────────────┬──────────────────┐
│ ☑ DigitalHouse  │  日志输出区域     │
│ ☑ Project B     │                  │
│ ☐ Project C     │                  │
│                 │                  │
│ [设置]          │                  │
└──────────────────┴──────────────────┘
```

### 测试步骤
```bash
# 1. 安装 NuGet 包
dotnet add package Newtonsoft.Json

# 2. 编译运行
dotnet run

# 3. 检查生成的 config.json

# 4. 手动修改 config.json 添加你的项目信息

# 5. 重启程序，验证项目列表正确显示
```

✅ **通过标准：** 修改 config.json 后重启，能看到项目列表更新

---

## Phase 4: 单项目完整流程（第2-3天）

### 角色定义
你是一个 **异步编程专家**，精通 `async/await` 和任务调度。

### Prompt
```
实现单个项目的完整构建流程：

1. 添加"开始执行"按钮（执行所有勾选的项目）

2. 对于每个项目，依次执行：
   Step 1: 执行 git_pull.bat（如果配置了）
   Step 2: 执行 UE 打包命令

3. UE 打包命令格式：
   [UE路径]\Engine\Build\BatchFiles\RunUAT.bat BuildCookRun 
   -project="[.uproject路径]" 
   -platform=Win64 
   -clientconfig=Development 
   -build -cook -stage -pak -archive 
   -archivedirectory="[输出路径]"

4. 在项目配置中添加：
   - uprojectPath: .uproject 文件路径
   - outputPath: 打包输出路径
   - platform: 平台（默认Win64）
   - configuration: 配置（默认Development）

5. 日志改进：
   - 不同阶段用不同颜色显示（Git=蓝色，Build=绿色，Error=红色）
   - 显示当前执行进度（例如："[1/3] DigitalHouse - Git拉取中..."）

6. 添加"停止"按钮（取消正在执行的任务）

请提供完整代码，包括配置类的更新。
```

### Requirements
- [x] 能执行 Git Pull
- [x] 能执行 UE 打包
- [x] 串行执行（一个完成再执行下一个）
- [x] 可以中途停止
- [x] 彩色日志

### 注意事项
⚠️ **UE 打包路径示例：**
```
RunUAT.bat 位置:
C:\Program Files\Epic Games\UE_5.3\Engine\Build\BatchFiles\RunUAT.bat

.uproject 位置:
D:\Projects\DigitalHouse\DigitalHouse.uproject

输出位置:
D:\Builds\DigitalHouse\Win64
```

⚠️ **CancellationToken 使用：**
```csharp
private CancellationTokenSource _cts;

async Task ExecuteAsync()
{
    _cts = new CancellationTokenSource();
    try
    {
        await RunBuildAsync(_cts.Token);
    }
    catch (OperationCanceledException)
    {
        Log("用户取消操作");
    }
}

void StopButton_Click()
{
    _cts?.Cancel();
}
```

### Expected Result
点击"开始执行"后日志显示：
```
[14:30:01] ========== 开始批量构建，共 2 个项目 ==========
[14:30:01] [1/2] DigitalHouse - Git拉取中...
[14:30:05] 正在更新EditorPlugins...
[14:30:10] Git拉取完成
[14:30:10] [1/2] DigitalHouse - 打包中...
[14:30:15] Building MyGameProject...
[14:45:30] Cooking packages (1250/1250)...
[15:00:00] ✓ DigitalHouse 打包完成
[15:00:01] [2/2] ProjectB - Git拉取中...
...
```

### 测试步骤
```bash
# 1. 更新 config.json，添加你的项目完整配置：
{
  "ueEnginePath": "C:\\Program Files\\Epic Games\\UE_5.3",
  "projects": [
    {
      "name": "DigitalHouse",
      "enabled": true,
      "rootPath": "D:\\Projects\\DigitalHouse",
      "gitPullScript": "D:\\Projects\\DigitalHouse\\git_pull.bat",
      "uprojectPath": "D:\\Projects\\DigitalHouse\\DigitalHouse.uproject",
      "outputPath": "D:\\Builds\\DigitalHouse",
      "platform": "Win64",
      "configuration": "Development"
    }
  ]
}

# 2. 运行程序
dotnet run

# 3. 勾选一个项目

# 4. 点击"开始执行"

# 5. 观察日志输出，确认：
#    - Git pull 正常执行
#    - UE 打包命令正常执行
#    - 能看到编译和Cook的进度信息

# 6. 测试"停止"按钮（中途点击，确认能停止）
```

✅ **通过标准：** 
- 能完整执行 Git + UE 打包流程
- 某个步骤失败不影响下一个项目
- 停止按钮能立即终止当前任务

---

## Phase 5: 多项目队列和错误处理（第3-4天）

### 角色定义
你是一个 **可靠性工程师**，注重错误处理和日志记录。

### Prompt
```
完善多项目队列和错误处理：

1. 队列执行逻辑：
   - 串行执行所有勾选的项目
   - 某个项目失败后继续执行下一个
   - 记录每个项目的执行结果

2. 错误处理：
   - Git 拉取失败 → 跳过打包，继续下一个项目
   - UE 打包失败 → 记录错误，继续下一个项目
   - 超时 → 强制终止进程，记录超时

3. 构建结果汇总：
   - 在界面显示每个项目的状态（等待/执行中/成功/失败）
   - 全部完成后显示统计：成功X个，失败Y个

4. 日志文件：
   - 自动保存日志到 Logs\build_YYYYMMDD.log
   - 生成汇总报告 Logs\summary_YYYYMMDD_HHMMSS.txt

5. 超时设置：
   - Git 拉取：30分钟超时
   - UE 打包：从配置读取（默认120分钟）

6. 项目列表状态显示：
   - 添加状态列（等待/执行中/成功/失败）
   - 正在执行的项目高亮显示

请提供完整代码。
```

### Requirements
- [x] 队列串行执行
- [x] 错误不中断流程
- [x] 显示每个项目状态
- [x] 保存日志文件
- [x] 生成汇总报告

### 注意事项
⚠️ **状态管理：**
```csharp
public enum ProjectStatus
{
    Waiting,
    GitPulling,
    Building,
    Success,
    Failed
}

// 在配置类中添加
public ProjectStatus Status { get; set; }
```

⚠️ **日志目录：**
```csharp
var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
Directory.CreateDirectory(logDir);
```

### Expected Result
执行完成后：
```
项目列表显示：
☑ DigitalHouse    [成功] ✓
☑ ProjectB        [失败] ✗
☐ ProjectC        [等待] -

日志最后显示：
========== 全部构建完成 ==========
成功: 1 / 2
失败: 1 / 2
详细报告: Logs\summary_20231214_153000.txt
```

### 测试步骤
```bash
# 1. 添加3个测试项目到 config.json
#    - 项目1：正常项目
#    - 项目2：故意配置错误的路径（测试失败处理）
#    - 项目3：正常项目

# 2. 运行程序，勾选3个项目

# 3. 点击"开始执行"

# 4. 验证：
#    - 项目1成功
#    - 项目2失败但不影响项目3
#    - 项目3正常执行

# 5. 检查生成的日志文件：
ls Logs/
# 应该看到：
#   build_20231214.log
#   summary_20231214_HHMMSS.txt

# 6. 打开 summary 文件，确认内容完整
```

✅ **通过标准：** 
- 3个项目依次执行
- 失败的项目不影响后续
- 日志文件正确生成
- 汇总报告准确

---

## Phase 6: UI优化和配置界面（第4-5天）

### 角色定义
你是一个 **UX/UI 设计师**，注重用户体验和界面美观。

### Prompt
```
优化界面和添加配置编辑功能：

1. 主界面布局优化：
   - 顶部工具栏：[开始执行] [停止] [设置] [清空日志]
   - 左侧项目列表：
     * CheckBox + 项目名 + 状态图标 + [编辑]按钮
     * 使用 DataGrid 或 ListView
   - 右侧日志区域：
     * 使用 RichTextBox 支持彩色文本
     * 添加自动滚动到底部
   - 底部状态栏：显示当前执行进度

2. 设置窗口（新窗口）：
   - 全局设置：
     * UE 引擎路径（带"浏览"按钮）
     * Git 路径（带"浏览"按钮）
     * 默认打包超时（分钟）
   - 保存/取消按钮

3. 项目编辑窗口（新窗口）：
   - 项目名称
   - 根目录（带"浏览"按钮）
   - Git脚本路径（带"浏览"按钮）
   - .uproject路径（带"浏览"按钮）
   - 输出路径（带"浏览"按钮）
   - 平台（下拉框：Win64/Android/iOS/Linux/Mac）
   - 配置（下拉框：Development/Shipping/Debug）
   - 额外参数（文本框）
   - 是否启用（CheckBox）
   - 保存/取消/删除按钮

4. 添加项目功能（"+"按钮）

5. 界面美化：
   - 使用合理的颜色方案
   - 按钮添加图标（可以用文字代替，如 "▶" "⏸" "⚙"）
   - 项目状态用颜色区分

请提供：
- MainWindow.xaml（主窗口）
- SettingsWindow.xaml + .cs（设置窗口）
- ProjectEditWindow.xaml + .cs（项目编辑窗口）
- 更新后的 MainWindow.xaml.cs
```

### Requirements
- [x] 主界面布局清晰
- [x] 可以编辑项目配置
- [x] 可以添加/删除项目
- [x] 设置持久化保存
- [x] 彩色日志显示

### 注意事项
⚠️ **文件夹浏览对话框：**
```csharp
using Microsoft.Win32;

var dialog = new OpenFileDialog
{
    Filter = "UE Project|*.uproject",
    Title = "选择 .uproject 文件"
};

if (dialog.ShowDialog() == true)
{
    ProjectPath = dialog.FileName;
}
```

⚠️ **RichTextBox 彩色文本：**
```csharp
var paragraph = new Paragraph();
var run = new Run(message)
{
    Foreground = new SolidColorBrush(Colors.Blue)
};
paragraph.Inlines.Add(run);
LogRichTextBox.Document.Blocks.Add(paragraph);

// 自动滚动
LogRichTextBox.ScrollToEnd();
```

### Expected Result
```
┌────────────────────────────────────────────────┐
│ [▶开始] [⏸停止] [⚙设置] [清空日志]  [+添加项目] │
├─────────────────┬──────────────────────────────┤
│ ☑ Digital...    │ [14:30:01] 开始构建...       │
│   [成功✓] [编辑]│ [14:30:05] Git拉取中...     │
│                │ [14:35:10] 正在编译...        │
│ ☑ Project B    │ [14:50:00] Cook中...         │
│   [执行中⏳][编辑]│                            │
│                │                              │
│ ☐ Project C    │                              │
│   [等待-] [编辑]│                             │
├─────────────────┴──────────────────────────────┤
│ 当前进度: [1/3] DigitalHouse - 打包中 (45%)    │
└────────────────────────────────────────────────┘
```

### 测试步骤
```bash
# 1. 运行程序
dotnet run

# 2. 测试"设置"按钮：
#    - 打开设置窗口
#    - 修改 UE 引擎路径
#    - 保存
#    - 重启程序，确认设置已保存

# 3. 测试"添加项目"：
#    - 点击"+"按钮
#    - 填写新项目信息
#    - 保存
#    - 确认项目列表中出现新项目

# 4. 测试"编辑"：
#    - 点击某个项目的"编辑"按钮
#    - 修改配置
#    - 保存
#    - 重启程序，确认修改已保存

# 5. 测试"删除"：
#    - 编辑项目时点击"删除"
#    - 确认项目从列表中移除

# 6. 测试彩色日志：
#    - 执行构建
#    - 确认不同阶段显示不同颜色

# 7. 测试进度显示：
#    - 执行构建时底部状态栏正确显示进度
```

✅ **通过标准：** 
- 界面美观，布局合理
- 所有编辑功能正常
- 配置修改能持久化
- 日志有颜色区分

---

## Phase 7: 高级功能和优化（第5-7天，可选）

### 角色定义
你是一个 **性能优化专家**，注重用户体验和系统稳定性。

### Prompt
```
添加高级功能：

1. 增量检测（可选开关）：
   - 检测 Git 是否有代码变更（git diff）
   - 如果没有 C++/C# 代码变更，打包时添加 -skipbuild 参数

2. 构建历史：
   - 记录每次构建的历史（时间、项目、结果、耗时）
   - 添加"历史记录"窗口查看
   - 可以查看历史日志文件

3. 通知功能：
   - 全部构建完成后弹出 Windows 通知
   - 显示成功/失败统计

4. 性能优化：
   - 日志输出优化（避免UI卡顿）
   - 大量输出时使用虚拟化或限制显示行数

5. 错误检测增强：
   - 识别常见的 UE 打包错误（shader错误、资源缺失等）
   - 在日志中高亮显示关键错误信息

6. 配置导入导出：
   - 导出配置为 JSON 文件
   - 从 JSON 导入配置（团队共享配置）

请实现其中2-3个你认为最有价值的功能。
```

### Requirements
- [x] 至少2个高级功能
- [x] 不影响现有功能
- [x] 性能良好

### 注意事项
⚠️ **Git Diff 检测：**
```csharp
var hasCodeChanged = await RunGitCommandAsync(
    "diff --name-only HEAD@{1} HEAD -- *.cpp *.h *.cs"
);
```

⚠️ **Windows 通知：**
```csharp
// 需要 NuGet: Microsoft.Toolkit.Uwp.Notifications
new ToastContentBuilder()
    .AddText("构建完成")
    .AddText($"成功: {success}, 失败: {failed}")
    .Show();
```

### Expected Result
根据实现的功能而定。

### 测试步骤
根据实现的功能编写相应测试。

✅ **通过标准：** 高级功能正常工作，不影响核心功能

---

## 调试技巧

### 🐛 **常见问题快速修复提示词：**

#### 问题1: 中文乱码
```
日志中文显示乱码，如何修复？
请检查 Process.StandardOutputEncoding 是否设为 UTF8
```

#### 问题2: UI冻结
```
点击按钮后界面卡死，如何修复？
请确保所有耗时操作使用 async/await，
并在 UI 更新时使用 Dispatcher.Invoke
```

#### 问题3: 跨线程错误
```
报错"调用线程无法访问此对象，因为另一个线程拥有该对象"
如何修复？请在更新 UI 时使用：
Application.Current.Dispatcher.Invoke(() => { ... });
```

#### 问题4: 进程不退出
```
Process.WaitForExit() 一直不返回，如何添加超时？
请使用 WaitForExit(milliseconds) 并检查返回值
```

#### 问题5: 路径错误
```
找不到 RunUAT.bat，如何调试？
请使用 File.Exists() 检查路径，并在日志中输出完整路径
```

---

## 版本控制建议

### 每完成一个 Phase 就提交：
```bash
git add .
git commit -m "Phase 1: 基础进程调用完成"
git tag v0.1-phase1

git commit -m "Phase 2: 批处理脚本执行完成"
git tag v0.2-phase2

# 以此类推...
```

这样出问题可以快速回退到上一个稳定版本。

---

## 成功标准

### ✅ **最终验收测试：**

1. **基础功能测试（必须100%通过）：**
   - [ ] 能执行 git_pull.bat
   - [ ] 能执行 UE 打包
   - [ ] 多个项目串行执行
   - [ ] 错误不中断流程
   - [ ] 日志实时显示
   - [ ] 配置持久化保存

2. **稳定性测试：**
   - [ ] 连续执行3个项目不崩溃
   - [ ] 中途停止不报错
   - [ ] 配置文件损坏能恢复默认
   - [ ] 长时间运行（2小时+）不卡顿

3. **用户体验：**
   - [ ] 界面响应流畅（无卡顿）
   - [ ] 日志清晰易读
   - [ ] 配置修改方便
   - [ ] 错误提示明确

---

## 预计时间线

```
Phase 1: 0.5 天
Phase 2: 0.5 天
Phase 3: 1 天
Phase 4: 1-2 天
Phase 5: 1-2 天
Phase 6: 1-2 天
Phase 7: 1-2 天 (可选)

总计: 5-7 工作日（最小功能集）
     7-10 工作日（包含UI优化和高级功能）
```

---

## 遇到困难时

### 🆘 **求助提示词模板：**

```
我在实现 [功能名称] 时遇到问题：

问题描述：
[详细描述问题现象]

错误信息：
[复制完整的错误堆栈]

相关代码：
```csharp
[粘贴关键代码片段，10-30行]
```

我的环境：
- OS: Windows 11
- .NET: 6.0
- Visual Studio: 2022

我尝试过的解决方法：
1. [方法1]
2. [方法2]

请帮我分析问题原因并给出解决方案。
```

---

## 最后的建议

### 💡 **开发原则：**

1. **小步快跑**：每个 Phase 都要能运行
2. **及时测试**：不要累积问题
3. **保留备份**：每个阶段都 git commit
4. **不要贪多**：先完成核心功能，再考虑锦上添花

### 🎯 **成功的关键：**

> **不要试图一次性让 Claude 生成所有代码**
> 
> 而是：一次一个功能 → 测试通过 → 再做下一个

祝你成功！🚀
