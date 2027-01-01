using System.Text.Json;
using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>客户端偏好（用户应用数据目录 WMS/preferences.json）。字段皆可空：缺省即未设置。</summary>
public sealed record Preferences(
    string? Theme,
    double? Width,
    double? Height,
    double? X,
    double? Y,
    string? State);

/// <summary>偏好文件读写；IO 失败一律静默，不影响主流程。</summary>
public sealed class PreferencesStore
{
    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WMS");
    private static readonly string File = Path.Combine(Dir, "preferences.json");

    private readonly object _gate = new();

    public Preferences Load()
    {
        try
        {
            return System.IO.File.Exists(File)
                ? JsonSerializer.Deserialize<Preferences>(System.IO.File.ReadAllText(File), ApiJson.Options) ?? new Preferences(null, null, null, null, null, null)
                : new Preferences(null, null, null, null, null, null);
        }
        catch
        {
            return new Preferences(null, null, null, null, null, null);
        }
    }

    /// <summary>读—改—写整体串行化，主题与窗口位置两处写入互不覆盖。</summary>
    public void Update(Func<Preferences, Preferences> mutate)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                System.IO.File.WriteAllText(File, JsonSerializer.Serialize(mutate(Load()), ApiJson.Options));
            }
            catch
            {
                // 落盘失败只影响下次启动的初始状态
            }
        }
    }
}
