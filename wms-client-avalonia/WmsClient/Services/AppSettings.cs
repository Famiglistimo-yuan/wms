using System.Text.Json;
using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>
/// 客户端配置：appsettings.json 为基线，环境变量 WMS_SERVER_URL、命令行 --server 依次覆盖
/// （对应 JavaFX 版的 -Dwms.server.url）。
/// </summary>
public sealed class AppSettings
{
    public string ServerUrl { get; set; } = "http://localhost:8080";
    public string GitHubUrl { get; set; } = "";

    private static readonly string FilePath =
        Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    public static AppSettings Load(string[] args)
    {
        var settings = new AppSettings();
        if (File.Exists(FilePath))
        {
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), ApiJson.Options);
            if (loaded is not null) settings = loaded;
        }

        var server = Environment.GetEnvironmentVariable("WMS_SERVER_URL");
        var i = Array.IndexOf(args, "--server");
        if (i >= 0 && i + 1 < args.Length) server = args[i + 1];

        if (!string.IsNullOrWhiteSpace(server)) settings.ServerUrl = server.Trim().TrimEnd('/');
        return settings;
    }
}
