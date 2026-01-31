using System.IO;
using Newtonsoft.Json;

namespace BatchBuilder;

/// <summary>
/// 配置管理器
/// </summary>
public static class ConfigManager
{
    private static readonly string ConfigFilePath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "config.json"
    );

    /// <summary>
    /// 加载配置文件
    /// </summary>
    /// <returns>应用配置</returns>
    public static AppConfig LoadConfig()
    {
        try
        {
            // 如果配置文件不存在，创建默认配置
            if (!File.Exists(ConfigFilePath))
            {
                var defaultConfig = CreateDefaultConfig();
                SaveConfig(defaultConfig);
                return defaultConfig;
            }

            // 读取配置文件
            string json = File.ReadAllText(ConfigFilePath);
            var config = JsonConvert.DeserializeObject<AppConfig>(json);

            // 如果反序列化失败，返回默认配置
            if (config == null)
            {
                return CreateDefaultConfig();
            }

            return config;
        }
        catch (Exception ex)
        {
            // 配置文件损坏，返回默认配置
            Console.WriteLine($"加载配置文件失败: {ex.Message}");
            return CreateDefaultConfig();
        }
    }

    /// <summary>
    /// 保存配置文件
    /// </summary>
    /// <param name="config">应用配置</param>
    public static void SaveConfig(AppConfig config)
    {
        try
        {
            // 序列化为格式化的 JSON
            string json = JsonConvert.SerializeObject(config, Formatting.Indented);

            // 写入文件
            File.WriteAllText(ConfigFilePath, json);
        }
        catch (Exception ex)
        {
            throw new Exception($"保存配置文件失败: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 获取配置文件路径
    /// </summary>
    public static string GetConfigFilePath()
    {
        return ConfigFilePath;
    }

    /// <summary>
    /// 创建默认配置
    /// </summary>
    private static AppConfig CreateDefaultConfig()
    {
        return new AppConfig
        {
            UeEnginePath = @"C:\Program Files\Epic Games\UE_5.3\Engine\Build\BatchFiles\RunUAT.bat",
            GitPath = "git",
            Projects = new List<ProjectConfig>
            {
                new ProjectConfig
                {
                    Name = "示例项目",
                    RootPath = @"D:\Projects\SampleProject",
                    GitPullScript = @"D:\Projects\SampleProject\git_pull.bat",
                    UprojectPath = @"D:\Projects\SampleProject\SampleProject.uproject",
                    OutputPath = @"D:\Builds\SampleProject",
                    Platform = "Win64",
                    Configuration = "Development",
                    Enabled = true,
                    ExtraArgs = ""
                }
            }
        };
    }
}
